using System.Collections.Concurrent;
using KayitHaftasi.Core.Canli;
using KayitHaftasi.Core.DosyaIslemleri;
using KayitHaftasi.Core.Modeller;
using KayitHaftasi.Core.Simulasyon;
using KayitHaftasi.Web.Models;
using KayitHaftasi.Web.Services;

namespace KayitHaftasi.Tests;

public sealed class EksikTamamlamaTestleri
{
    private static string Ornek(string ad) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Ornekler", ad));
    private static BaslangicVerisi Baslangic() => BaslangicDosyasiOkuyucu.MetindenOku(Ornek("gun6-baslangic.json"));
    private static IReadOnlyList<Talep> Talepler() => TalepDosyasiOkuyucu.MetindenOku(Ornek("gun6-talepler.jsonl"));

    [Fact]
    public void DortPolitika_AyniGirdideBeklenenOlculeriVeKararFarklariniVerir()
    {
        WebKarsilastirma sonuc = new WebSimulasyonServisi().Karsilastir(Ornek("gun6-baslangic.json"), Ornek("gun6-talepler.jsonl"), new());
        Assert.Equal(4, sonuc.Sonuclar.Count);
        Dictionary<string, long> beklenen = new() { ["FCFS"] = 195, ["SJF"] = 140, ["ONCELIK"] = 210, ["RR"] = 225 };
        foreach (WebSimulasyonSonucu politika in sonuc.Sonuclar)
            Assert.Equal(beklenen[politika.Politika], politika.Ozet.ToplamBeklemeMs);
        Assert.Equal(new[] { 1, 3, 4, 5 }, sonuc.DegisenTalepler);
        // Ayrı çalıştırmaların rezervasyon defteri birbirine sızmamalıdır.
        WebKarsilastirma tekrar = new WebSimulasyonServisi().Karsilastir(Ornek("gun6-baslangic.json"), Ornek("gun6-talepler.jsonl"), new());
        Assert.Equal(sonuc.Sonuclar.Select(kayit => kayit.Jsonl), tekrar.Sonuclar.Select(kayit => kayit.Jsonl));
    }

    [Theory]
    [InlineData(20, "BAĞLAM")]
    [InlineData(22, "BAĞLAM")]
    [InlineData(25, "ÇALIŞIYOR")]
    public void AnGoruntusu_BaglamVeIslemAraliginiAyirir(long an, string durum)
    {
        ZamanGoruntusu goruntu = ZamanGezgini.Incele(Baslangic(), Talepler(), an);
        Assert.All(goruntu.Isciler, isci => Assert.Equal(durum, isci.Durum));
        Assert.Equal(new[] { 1 }, goruntu.HazirKuyruk);
        Assert.Equal("u2", goruntu.Slotlar.Single(slot => slot.Kaynak == "ODA-1" && slot.Slot == 1).Sahip);
        Assert.Null(goruntu.Slotlar.Single(slot => slot.Kaynak == "LAB-1" && slot.Slot == 1).Sahip);
    }

    [Fact]
    public void AyniAndaIptal_EtkiSonrasiGoruntudeSlotuBosaltir()
    {
        ZamanGoruntusu once = ZamanGezgini.Incele(Baslangic(), Talepler(), 74);
        ZamanGoruntusu sonra = ZamanGezgini.Incele(Baslangic(), Talepler(), 75);
        Assert.Equal("u2", once.Slotlar.Single(slot => slot.Kaynak == "ODA-1" && slot.Slot == 1).Sahip);
        Assert.Null(sonra.Slotlar.Single(slot => slot.Kaynak == "ODA-1" && slot.Slot == 1).Sahip);
        // Daha sonraki olaylar önceki görüntünün kopyasını değiştiremez.
        Assert.Equal("u2", once.Slotlar.Single(slot => slot.Kaynak == "ODA-1" && slot.Slot == 1).Sahip);
    }

    [Theory]
    [InlineData(105)]
    [InlineData(200)]
    public void BitistenSonra_KuyrukVeIscilerBostur(long an)
    {
        ZamanGoruntusu goruntu = ZamanGezgini.Incele(Baslangic(), Talepler(), an);
        Assert.Empty(goruntu.HazirKuyruk);
        Assert.All(goruntu.Isciler, isci => { Assert.Null(isci.Talep); Assert.Equal("BOŞTA", isci.Durum); });
        Assert.Equal("u1", goruntu.Slotlar.Single(slot => slot.Kaynak == "ODA-1" && slot.Slot == 1).Sahip);
    }

    [Fact]
    public void BosGirdideAnGoruntusu_Olusturulur()
    {
        ZamanGoruntusu goruntu = ZamanGezgini.Incele(Baslangic(), Array.Empty<Talep>(), 0);
        Assert.Empty(goruntu.HazirKuyruk);
        Assert.All(goruntu.Slotlar, slot => Assert.Null(slot.Sahip));
    }

    [Fact]
    public void NegatifAn_Reddedilir() => Assert.Throws<ArgumentOutOfRangeException>(() => ZamanGezgini.Incele(Baslangic(), Talepler(), -1));

    [Fact]
    public void BuyukGirdi_2000TalepVe64IsciSinirinaTakilmaz()
    {
        string tekSatir = Ornek("gun6-talepler.jsonl").Split('\n')[0];
        string talepler = string.Join("\n", Enumerable.Repeat(tekSatir, 2100));
        SimulasyonFormu form = new() { AyarlariDegistir = true, Politika = "FCFS", IsciSayisi = 65, KuantumMs = 20, BaglamMs = 0, YaslanmaMs = 50 };
        WebSimulasyonSonucu sonuc = new WebSimulasyonServisi().Calistir(Ornek("gun6-baslangic.json"), talepler, form);
        Assert.Equal(2100, sonuc.Talepler.Count);
        Assert.Equal(65, sonuc.Talepler.Max(talep => talep.Isci));
        Assert.Equal(1, sonuc.Ozet.KabulSayisi);
        Assert.Equal(2099, sonuc.Ozet.RetSayisi);
    }

    [Fact]
    public void CanliIlerleme_HerTalebiBirKezBildirir()
    {
        ConcurrentBag<int> bildirimler = new();
        CanliSonuc sonuc = CanliCalistirici.Calistir(Baslangic(), Talepler(), bildirimler.Add);
        Assert.True(sonuc.Dogrulama.Gecerli);
        Assert.Equal(Enumerable.Range(1, 8), bildirimler.OrderBy(sayi => sayi));
    }

    [Fact]
    public async Task CanliDurdurma_UzunIslemBitisiniBeklemez()
    {
        Talep talep = new() { Numara = 1, VarisMs = 0, IslemMs = 60000, Tur = TalepTuru.REZERVASYON, KullaniciId = "u1", SlotIstekleri = new[] { new SlotIstegi { KaynakId = "LAB-1", SlotNumarasi = 1 } } };
        using CancellationTokenSource durdur = new();
        Task<CanliSonuc> calisma = Task.Run(() => CanliCalistirici.Calistir(Baslangic(), new[] { talep }, iptal: durdur.Token));
        durdur.CancelAfter(50);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await calisma.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Theory]
    [InlineData("kota-iptal")]
    [InlineData("paket-atomiklik")]
    [InlineData("esit-bitis")]
    public void BagimsizTeslimDosyalari_ElleHesaplananSonuclariUretir(string senaryo)
    {
        // Beklenen JSONL uygulamadan üretilmez; küçük senaryolar elle hesaplanmıştır.
        string temel = "ozel/" + senaryo;
        BaslangicVerisi baslangic = BaslangicDosyasiOkuyucu.MetindenOku(Ornek(temel + "-baslangic.json"));
        IReadOnlyList<Talep> talepler = TalepDosyasiOkuyucu.MetindenOku(Ornek(temel + "-talepler.jsonl"));
        using StringWriter yazici = new();
        SimulasyonSonucuYazici.Yaz(yazici, RezervasyonSimulasyonu.Calistir(baslangic, talepler));
        Assert.Equal(Ornek(temel + "-beklenen.jsonl").Replace("\r\n", "\n"), yazici.ToString().Replace("\r\n", "\n"));
    }
}
