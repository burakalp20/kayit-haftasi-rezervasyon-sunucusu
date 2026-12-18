using System.Text.Json;
using System.Diagnostics;
using KayitHaftasi.Core.Canli;
using KayitHaftasi.Core.DosyaIslemleri;
using KayitHaftasi.Core.Modeller;
using KayitHaftasi.Core.Simulasyon;
using KayitHaftasi.Web.Models;
using KayitHaftasi.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace KayitHaftasi.Web.Controllers;

[Route("api/simulasyon")]
public sealed class SimulasyonController : Controller
{
    private readonly WebSimulasyonServisi servis;
    private readonly ILogger<SimulasyonController> kayit;
    public SimulasyonController(WebSimulasyonServisi servis, ILogger<SimulasyonController> kayit)
    {
        this.servis = servis;
        this.kayit = kayit;
    }

    [HttpGet("ornek")]
    public async Task<IActionResult> Ornek(CancellationToken iptal)
    {
        string klasor = Path.Combine(AppContext.BaseDirectory, "Ornekler");
        return Ok(new
        {
            baslangicMetni = await System.IO.File.ReadAllTextAsync(Path.Combine(klasor, "gun6-baslangic.json"), iptal),
            talepMetni = await System.IO.File.ReadAllTextAsync(Path.Combine(klasor, "gun6-talepler.jsonl"), iptal)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [DisableRequestSizeLimit]
    [RequestFormLimits(MultipartBodyLengthLimit = long.MaxValue)]
    public async Task<IActionResult> Calistir([FromForm] SimulasyonFormu form, CancellationToken iptal)
    {
        // Dosya modu seçiliyken kullanılmayan elle ayarlar bağlama hatası üretemez.
        if (!form.AyarlariDegistir)
        {
            string[] elleAlanlar = { nameof(form.Politika), nameof(form.IsciSayisi),
                nameof(form.KuantumMs), nameof(form.BaglamMs), nameof(form.YaslanmaMs) };
            foreach (string alan in elleAlanlar)
            {
                ModelState.Remove(alan);
                ModelState.Remove($"form.{alan}");
            }
        }
        if (!ModelState.IsValid)
        {
            return BadRequest(new { mesaj = "Çalışma ayarlarında geçerli tam sayılar kullanın." });
        }
        if (form.BaslangicDosyasi == null || form.BaslangicDosyasi.Length == 0 || form.TalepDosyasi == null)
        {
            return BadRequest(new { mesaj = "Başlangıç JSON dosyasını ve talep JSONL dosyasını seçin." });
        }
        try
        {
            // Kullanıcının dosya adı sunucuda yol olarak kullanılmaz; içerik yalnızca bellekte okunur.
            using StreamReader baslangic = new StreamReader(form.BaslangicDosyasi.OpenReadStream());
            using StreamReader talepler = new StreamReader(form.TalepDosyasi.OpenReadStream());
            string baslangicMetni = await baslangic.ReadToEndAsync(iptal);
            string talepMetni = await talepler.ReadToEndAsync(iptal);
            switch (form.Mod)
            {
                case "simulasyon": return Ok(servis.Calistir(baslangicMetni, talepMetni, form, iptal));
                case "karsilastirma": return Ok(servis.Karsilastir(baslangicMetni, talepMetni, form, iptal));
                case "an":
                    (BaslangicVerisi anBaslangici, IReadOnlyList<Talep> taleplerListesi) = servis.Hazirla(baslangicMetni, talepMetni, form);
                    return Ok(ZamanGezgini.Incele(anBaslangici, taleplerListesi, form.AnMs, iptal));
                case "canli":
                    return await CanliYanitla(baslangicMetni, talepMetni, form, iptal);
                default: return BadRequest(new { mesaj = "Bilinmeyen çalışma modu." });
            }
        }
        catch (Exception hata) when (hata is JsonException or KeyNotFoundException or FormatException or
            ArgumentException or InvalidOperationException or OverflowException)
        {
            kayit.LogWarning(hata, "Simülasyon girdisi işlenemedi.");
            string mesaj = hata is ArgumentException ? hata.Message :
                "Dosya içeriği işlenemedi. JSON alanlarını, veri türlerini ve zaman değerlerini kontrol edin.";
            return BadRequest(new { mesaj });
        }
    }

    private async Task<IActionResult> CanliYanitla(string baslangicMetni, string talepMetni, SimulasyonFormu form, CancellationToken iptal)
    {
        (BaslangicVerisi baslangic, IReadOnlyList<Talep> talepler) = servis.Hazirla(baslangicMetni, talepMetni, form);
        Response.ContentType = "application/x-ndjson; charset=utf-8";
        Response.Headers.CacheControl = "no-store";
        int islenen = 0;
        Stopwatch saat = Stopwatch.StartNew();
        // Bağlantı kapanırsa gerçek işçiler de beklemeden uyanıp temiz biçimde sonlanır.
        using CancellationTokenSource durdur = CancellationTokenSource.CreateLinkedTokenSource(iptal);
        Task<CanliSonuc> calisma = Task.Run(() => CanliCalistirici.Calistir(baslangic, talepler,
            _ => Interlocked.Increment(ref islenen), durdur.Token), CancellationToken.None);
        JsonSerializerOptions secenekler = new(JsonSerializerDefaults.Web);
        async Task Gonder(object veri)
        {
            await Response.WriteAsync(JsonSerializer.Serialize(veri, secenekler) + "\n", iptal);
            await Response.Body.FlushAsync(iptal);
        }
        try
        {
            do
            {
                await Gonder(new { tur = "ilerleme", islenen = Volatile.Read(ref islenen), toplam = talepler.Count, gecenMs = saat.ElapsedMilliseconds });
                await Task.WhenAny(calisma, Task.Delay(150, iptal));
                iptal.ThrowIfCancellationRequested();
            } while (!calisma.IsCompleted);
            CanliSonuc sonuc = await calisma;
            using StringWriter yazici = new();
            IslemGunluguYazici.Yaz(yazici, sonuc.Gunluk);
            await Gonder(new { tur = "sonuc", islenen = sonuc.Gunluk.Count, toplam = talepler.Count,
                gecenMs = sonuc.GecenSureMs, kabul = sonuc.Gunluk.Count(kayit => kayit.Durum == TalepSonucDurumu.TAMAM),
                red = sonuc.Gunluk.Count(kayit => kayit.Durum == TalepSonucDurumu.RED),
                dogrulama = sonuc.Dogrulama, jsonl = yazici.ToString() });
        }
        catch (Exception hata) when (!iptal.IsCancellationRequested)
        {
            kayit.LogError(hata, "Canlı web çalıştırması başarısız.");
            await Gonder(new { tur = "hata", mesaj = "Canlı çalışma tamamlanamadı; girdileri kontrol edin." });
        }
        finally
        {
            durdur.Cancel();
            try { await calisma; } catch (Exception hata) { kayit.LogDebug(hata, "Canlı işçiler sonlandırıldı."); }
        }
        return new EmptyResult();
    }
}
