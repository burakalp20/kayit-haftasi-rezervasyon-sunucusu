using System.Text;
using KayitHaftasi.Core.DosyaIslemleri;
using KayitHaftasi.Core.Modeller;
using KayitHaftasi.Core.Simulasyon;
using KayitHaftasi.Web.Controllers;
using KayitHaftasi.Web.Models;
using KayitHaftasi.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace KayitHaftasi.Tests;

public sealed class GunSekizWebTestleri
{
    private const string Baslangic = """
        {"politika":"RR","isci_sayisi":2,"kuantum_ms":20,"baglam_ms":5,"yaslanma_ms":50,
        "roller":{"OGRENCI":{"oncelik":1,"kota":2}},
        "kaynaklar":[{"id":"LAB-1","slot_sayisi":2}],
        "kullanicilar":[{"id":"u1","rol":"OGRENCI"}]}
        """;
    private const string Talepler = """
        {"varis_ms":0,"islem_ms":10,"tur":"rezervasyon","kullanici":"u1","kaynak":"LAB-1","slot":1}
        {"varis_ms":5,"islem_ms":20,"tur":"paket","kullanici":"u1","kalemler":[{"kaynak":"LAB-1","slot":1},{"kaynak":"LAB-1","slot":2}]}
        {"varis_ms":10,"islem_ms":5,"tur":"iptal","kullanici":"u1","kaynak":"LAB-1","slot":1}
        """;

    [Fact]
    public void WebVeCli_AyniSonuclariVeParcalariUretir()
    {
        WebSimulasyonSonucu web = new WebSimulasyonServisi().Calistir(Baslangic, Talepler, new SimulasyonFormu());
        SimulasyonSonucu cekirdek = RezervasyonSimulasyonu.Calistir(
            BaslangicDosyasiOkuyucu.MetindenOku(Baslangic), TalepDosyasiOkuyucu.MetindenOku(Talepler));
        using StringWriter yazici = new StringWriter();
        SimulasyonSonucuYazici.Yaz(yazici, cekirdek);
        Assert.Equal(yazici.ToString(), web.Jsonl);
        Assert.Equal(25L, web.Ozet.ToplamSureMs);
        Assert.Equal(3, web.Talepler.Count);
        Assert.Equal(cekirdek.Parcalar.Count, web.Parcalar.Count);
        Assert.Equal(new long[] { 0, 5, 15 }, web.Talepler.Select(talep => talep.BaslamaMs));
    }

    [Theory]
    [InlineData("FCFS")]
    [InlineData("SJF")]
    [InlineData("ONCELIK")]
    [InlineData("RR")]
    public void EkranAyarlari_CoreCalistirmasinaUygulanir(string politika)
    {
        SimulasyonFormu form = Ayarlar(politika);
        WebSimulasyonSonucu sonuc = new WebSimulasyonServisi().Calistir(Baslangic, Talepler, form);
        Assert.Equal(politika, sonuc.Politika);
        Assert.Equal(1, sonuc.Parametreler.IsciSayisi);
        Assert.Equal(3, sonuc.Parametreler.KuantumMs);
        Assert.Equal(0, sonuc.Parametreler.BaglamMs);
        Assert.Equal(10, sonuc.Parametreler.YaslanmaMs);
        Assert.All(sonuc.Talepler, talep => Assert.Equal(1, talep.Isci));
        Assert.Equal(35L, sonuc.Ozet.ToplamSureMs);
    }

    [Fact]
    public void EkranAyarlariSeciliDegilse_DosyaAyarlariKorunur()
    {
        SimulasyonFormu form = Ayarlar("FCFS");
        form.AyarlariDegistir = false;
        WebSimulasyonSonucu sonuc = new WebSimulasyonServisi().Calistir(Baslangic, Talepler, form);
        Assert.Equal("RR", sonuc.Politika);
        Assert.Equal(2, sonuc.Parametreler.IsciSayisi);
        Assert.Equal(5, sonuc.Parametreler.BaglamMs);
    }

    [Fact]
    public void ReddedilenTalebin_YalnizcaSonParcasiIsaretlenir()
    {
        string ikiTalep = """
            {"varis_ms":0,"islem_ms":50,"tur":"rezervasyon","kullanici":"u1","kaynak":"LAB-1","slot":1}
            {"varis_ms":0,"islem_ms":1,"tur":"rezervasyon","kullanici":"u1","kaynak":"LAB-1","slot":1}
            """;
        WebSimulasyonSonucu sonuc = new WebSimulasyonServisi().Calistir(Baslangic, ikiTalep, new());
        Assert.Equal("RED", sonuc.Talepler[0].Durum);
        Assert.Equal(3, sonuc.Parcalar.Count(parca => parca.TalepNumarasi == 1));
        WebCalismaParcasi isaretli = Assert.Single(sonuc.Parcalar.Where(parca => parca.ReddedilenSonParca));
        Assert.Equal(sonuc.Talepler[0].BitisMs, isaretli.BitisMs);
    }

    [Theory]
    [InlineData("isci")]
    [InlineData("kuantum")]
    [InlineData("baglam")]
    [InlineData("yaslanma")]
    [InlineData("politika")]
    public void GecersizEkranAyari_Reddedilir(string alan)
    {
        SimulasyonFormu form = Ayarlar("RR");
        switch (alan)
        {
            case "isci": form.IsciSayisi = 0; break;
            case "kuantum": form.KuantumMs = 0; break;
            case "baglam": form.BaglamMs = -1; break;
            case "yaslanma": form.YaslanmaMs = 0; break;
            case "politika": form.Politika = "YOK"; break;
        }
        Assert.Throws<ArgumentException>(() => new WebSimulasyonServisi().Calistir(Baslangic, Talepler, form));
    }

    [Fact]
    public void BuyukParcaSayisi_KeyfiSinirlaReddedilmez()
    {
        SimulasyonFormu form = Ayarlar("RR");
        form.KuantumMs = 1;
        string uzunTalep = Talepler.Split('\n')[0].Replace("\"islem_ms\":10", "\"islem_ms\":20001");
        Assert.Equal(20001, new WebSimulasyonServisi().Calistir(Baslangic, uzunTalep, form).Parcalar.Count);
    }

    [Fact]
    public void BosTalepDosyasi_SifirOlculerUretir()
    {
        WebSimulasyonSonucu sonuc = new WebSimulasyonServisi().Calistir(Baslangic, "", new());
        Assert.Empty(sonuc.Talepler);
        Assert.Empty(sonuc.Parcalar);
        Assert.Equal(0L, sonuc.Ozet.ToplamSureMs);
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void MetinOkuyucu_SonSatirSonunuEkTalepSaymaz(string satirSonu)
    {
        string metin = string.Join(satirSonu, Talepler.Split('\n').Select(satir => satir.TrimEnd('\r'))) + satirSonu;
        Assert.Equal(3, TalepDosyasiOkuyucu.MetindenOku(metin).Count);
    }

    [Fact]
    public async Task YuklenenDosyalar_ControllerUzerindenCalisir()
    {
        SimulasyonFormu form = new() { BaslangicDosyasi = Dosya(Baslangic, "ayar.json"), TalepDosyasi = Dosya(Talepler, "talep.jsonl") };
        OkObjectResult cevap = Assert.IsType<OkObjectResult>(await Denetleyici().Calistir(form, CancellationToken.None));
        Assert.Equal(3, Assert.IsType<WebSimulasyonSonucu>(cevap.Value).Talepler.Count);
    }

    [Theory]
    [InlineData("{")]
    [InlineData("{}")]
    [InlineData("[]")]
    public async Task BozukDosya_KullaniciHatasiDoner(string metin)
    {
        SimulasyonFormu form = new() { BaslangicDosyasi = Dosya(metin, "ayar.json"), TalepDosyasi = Dosya(Talepler, "talep.jsonl") };
        Assert.IsType<BadRequestObjectResult>(await Denetleyici().Calistir(form, CancellationToken.None));
    }

    [Fact]
    public async Task EksikDosya_Reddedilir()
    {
        Assert.IsType<BadRequestObjectResult>(await Denetleyici().Calistir(new(), CancellationToken.None));
    }

    [Fact]
    public async Task BuyukGecerliDosya_KabulEdilir()
    {
        SimulasyonFormu form = new() { BaslangicDosyasi = Dosya(new string(' ', 2 * 1024 * 1024 + 1) + Baslangic, "ayar.json"), TalepDosyasi = Dosya(Talepler, "talep.jsonl") };
        Assert.IsType<OkObjectResult>(await Denetleyici().Calistir(form, CancellationToken.None));
    }

    private static SimulasyonController Denetleyici() => new(new WebSimulasyonServisi(), NullLogger<SimulasyonController>.Instance);
    private static IFormFile Dosya(string metin, string ad)
    {
        byte[] baytlar = Encoding.UTF8.GetBytes(metin);
        return new FormFile(new MemoryStream(baytlar), 0, baytlar.Length, "dosya", ad);
    }
    private static SimulasyonFormu Ayarlar(string politika) => new()
    {
        AyarlariDegistir = true, Politika = politika, IsciSayisi = 1, KuantumMs = 3, BaglamMs = 0, YaslanmaMs = 10
    };
}
