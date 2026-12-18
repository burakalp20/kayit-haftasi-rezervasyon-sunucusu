using System.Text;
using System.Text.Json;
using KayitHaftasi.Core.DosyaIslemleri;
using KayitHaftasi.Core.Modeller;
using KayitHaftasi.Web.Controllers;
using KayitHaftasi.Web.Models;
using KayitHaftasi.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace KayitHaftasi.Tests;

public sealed class PolitikaDogrulamaTestleri
{
    [Theory]
    [InlineData("FCFS", ZamanlamaPolitikasi.FCFS)]
    [InlineData("SJF", ZamanlamaPolitikasi.SJF)]
    [InlineData("ONCELIK", ZamanlamaPolitikasi.ONCELIK)]
    [InlineData("RR", ZamanlamaPolitikasi.RR)]
    public void YonergedekiPolitikaAdlari_DogruEnumDegerineDonusur(
        string politikaMetni, ZamanlamaPolitikasi beklenen)
    {
        BaslangicVerisi baslangic = BaslangicDosyasiOkuyucu.MetindenOku(BaslangicMetni(politikaMetni));

        Assert.Equal(beklenen, baslangic.Parametreler.Politika);
    }

    [Theory]
    [InlineData("999")]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("3")]
    [InlineData("fcfs")]
    [InlineData("rr")]
    [InlineData(" RR ")]
    [InlineData("FCFS,SJF")]
    [InlineData("")]
    [InlineData(null)]
    public void SayisalVeyaTanimsizPolitikaMetni_JsonHatasiVerir(string? politikaMetni)
    {
        // Tanımlı enum değerinin sayısal karşılığı da dosya biçiminde politika adı değildir.
        Assert.Throws<JsonException>(() => BaslangicDosyasiOkuyucu.MetindenOku(BaslangicMetni(politikaMetni)));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("3")]
    [InlineData("999")]
    [InlineData("rr")]
    [InlineData(" RR ")]
    [InlineData("FCFS,SJF")]
    public void EllePolitikaAyarinda_SayisalVeyaTanimsizMetinReddedilir(string politikaMetni)
    {
        SimulasyonFormu form = new SimulasyonFormu
        {
            AyarlariDegistir = true,
            Politika = politikaMetni,
            IsciSayisi = 1,
            KuantumMs = 1,
            BaglamMs = 0,
            YaslanmaMs = 1
        };
        WebSimulasyonServisi servis = new WebSimulasyonServisi();

        Assert.Throws<ArgumentException>(() => servis.Hazirla(BaslangicMetni("RR"), "", form));
    }

    [Theory]
    [InlineData("simulasyon")]
    [InlineData("canli")]
    [InlineData("karsilastirma")]
    [InlineData("an")]
    public async Task TumWebModlari_TanimsizDosyaPolitikasiniIstemciHatasiOlarakReddeder(string mod)
    {
        byte[] baslangicBaytlari = Encoding.UTF8.GetBytes(BaslangicMetni("999"));
        using MemoryStream baslangicAkisi = new MemoryStream(baslangicBaytlari);
        using MemoryStream talepAkisi = new MemoryStream();
        SimulasyonFormu form = new SimulasyonFormu
        {
            Mod = mod,
            BaslangicDosyasi = new FormFile(baslangicAkisi, 0, baslangicBaytlari.Length,
                "BaslangicDosyasi", "baslangic.json"),
            TalepDosyasi = new FormFile(talepAkisi, 0, 0, "TalepDosyasi", "talepler.jsonl")
        };
        SimulasyonController denetleyici = new SimulasyonController(
            new WebSimulasyonServisi(), NullLogger<SimulasyonController>.Instance);

        IActionResult cevap = await denetleyici.Calistir(form, CancellationToken.None);

        // Canlı yol da işçileri başlatmadan ve yanıt akışını açmadan ortak okuyucudan geçmelidir.
        BadRequestObjectResult hata = Assert.IsType<BadRequestObjectResult>(cevap);
        Assert.Equal(StatusCodes.Status400BadRequest, hata.StatusCode);
    }

    private static string BaslangicMetni(string? politikaMetni)
    {
        return JsonSerializer.Serialize(new
        {
            politika = politikaMetni,
            isci_sayisi = 1,
            kuantum_ms = 1,
            baglam_ms = 0,
            yaslanma_ms = 1,
            roller = new Dictionary<string, object>(),
            kaynaklar = Array.Empty<object>(),
            kullanicilar = Array.Empty<object>()
        });
    }
}
