using KayitHaftasi.Core.DosyaIslemleri;
using KayitHaftasi.Core.Modeller;
using KayitHaftasi.Core.Simulasyon;
using KayitHaftasi.Web.Models;

namespace KayitHaftasi.Web.Services;

public sealed record WebTalepSonucu(int Numara, string Kullanici, string Tur, string Hedef,
    long VarisMs, int IslemMs, int Isci, long BaslamaMs, long BitisMs, long BeklemeMs, string Durum, string? Kod);
public sealed record WebCalismaParcasi(int TalepNumarasi, int IsciNumarasi,
    long AtamaMs, long BaslamaMs, long BitisMs, bool ReddedilenSonParca);
public sealed record WebSimulasyonSonucu(string Politika, CalismaParametreleri Parametreler,
    IReadOnlyList<WebTalepSonucu> Talepler, IReadOnlyList<WebCalismaParcasi> Parcalar,
    SimulasyonOzeti Ozet, string Jsonl);

public sealed class WebSimulasyonServisi
{
    public WebSimulasyonSonucu Calistir(string baslangicMetni, string talepMetni, SimulasyonFormu form, CancellationToken iptal = default)
    {
        (BaslangicVerisi baslangic, IReadOnlyList<Talep> talepler) = Hazirla(baslangicMetni, talepMetni, form);
        return SonucuHazirla(baslangic, talepler, iptal);
    }

    public (BaslangicVerisi Baslangic, IReadOnlyList<Talep> Talepler) Hazirla(string baslangicMetni, string talepMetni, SimulasyonFormu form)
    {
        BaslangicVerisi baslangic = BaslangicDosyasiOkuyucu.MetindenOku(baslangicMetni);
        IReadOnlyList<Talep> talepler = TalepDosyasiOkuyucu.MetindenOku(talepMetni);
        if (form.AyarlariDegistir)
        {
            if (!Enum.TryParse(form.Politika, out ZamanlamaPolitikasi politika) || !Enum.IsDefined(politika) ||
                !StringComparer.Ordinal.Equals(politika.ToString(), form.Politika) ||
                !form.IsciSayisi.HasValue || !form.KuantumMs.HasValue || !form.BaglamMs.HasValue || !form.YaslanmaMs.HasValue)
            {
                throw new ArgumentException("Tüm çalışma ayarlarını eksiksiz seçin.");
            }
            baslangic = new BaslangicVerisi
            {
                Roller = baslangic.Roller, Kaynaklar = baslangic.Kaynaklar, Kullanicilar = baslangic.Kullanicilar,
                Parametreler = new CalismaParametreleri { Politika = politika, IsciSayisi = form.IsciSayisi.Value,
                    KuantumMs = form.KuantumMs.Value, BaglamMs = form.BaglamMs.Value, YaslanmaMs = form.YaslanmaMs.Value }
            };
        }
        CalismaParametreleri ayarlar = baslangic.Parametreler;
        if (ayarlar.IsciSayisi < 1 || ayarlar.KuantumMs < 1 || ayarlar.BaglamMs < 0 || ayarlar.YaslanmaMs < 1)
        {
            throw new ArgumentException("İşçi, kuantum ve yaşlanma en az 1; bağlam süresi en az 0 olmalıdır.");
        }
        // Yönergede olmayan işçi/talep/parça sınırları kaldırıldı.
        return (baslangic, talepler);
    }

    public WebKarsilastirma Karsilastir(string baslangicMetni, string talepMetni, SimulasyonFormu form, CancellationToken iptal = default)
    {
        (BaslangicVerisi baslangic, IReadOnlyList<Talep> talepler) = Hazirla(baslangicMetni, talepMetni, form);
        List<WebSimulasyonSonucu> sonuclar = new();
        foreach (ZamanlamaPolitikasi politika in Enum.GetValues<ZamanlamaPolitikasi>())
        {
            CalismaParametreleri ayarlar = baslangic.Parametreler;
            BaslangicVerisi kopya = new()
            {
                Roller = baslangic.Roller, Kullanicilar = baslangic.Kullanicilar, Kaynaklar = baslangic.Kaynaklar,
                Parametreler = new() { Politika = politika, IsciSayisi = ayarlar.IsciSayisi,
                    KuantumMs = ayarlar.KuantumMs, BaglamMs = ayarlar.BaglamMs, YaslanmaMs = ayarlar.YaslanmaMs }
            };
            sonuclar.Add(SonucuHazirla(kopya, talepler, iptal));
        }
        int[] degisenler = sonuclar.SelectMany(sonuc => sonuc.Talepler).GroupBy(talep => talep.Numara)
            .Where(grup => grup.Select(talep => (talep.Durum, talep.Kod)).Distinct().Count() > 1)
            .Select(grup => grup.Key).OrderBy(numara => numara).ToArray();
        return new(sonuclar, degisenler);
    }

    private static WebSimulasyonSonucu SonucuHazirla(BaslangicVerisi baslangic, IReadOnlyList<Talep> talepler, CancellationToken iptal)
    {
        CalismaParametreleri ayarlar = baslangic.Parametreler;
        SimulasyonSonucu sonuc = RezervasyonSimulasyonu.Calistir(baslangic, talepler, iptal: iptal);
        Dictionary<int, Talep> girdiler = talepler.ToDictionary(talep => talep.Numara);
        Dictionary<int, TalepSonucu> kararlar = sonuc.TalepSonuclari.ToDictionary(talep => talep.Numara);
        List<WebTalepSonucu> satirlar = new List<WebTalepSonucu>();
        foreach (TalepSonucu karar in sonuc.TalepSonuclari)
        {
            Talep talep = girdiler[karar.Numara];
            satirlar.Add(new WebTalepSonucu(talep.Numara, talep.KullaniciId, talep.Tur.ToString(),
                string.Join(", ", talep.SlotIstekleri.Select(slot => $"{slot.KaynakId} / {slot.SlotNumarasi}")),
                talep.VarisMs, talep.IslemMs, karar.Isci, karar.BaslamaMs, karar.BitisMs,
                karar.BeklemeMs, karar.Durum.ToString(), karar.Kod?.ToString()));
        }
        WebCalismaParcasi[] parcalar = sonuc.Parcalar.Select(parca => new WebCalismaParcasi(
            parca.TalepNumarasi, parca.IsciNumarasi, parca.AtamaMs, parca.BaslamaMs, parca.BitisMs,
            kararlar[parca.TalepNumarasi].Durum == TalepSonucDurumu.RED &&
            kararlar[parca.TalepNumarasi].BitisMs == parca.BitisMs)).ToArray();
        using StringWriter yazici = new StringWriter();
        SimulasyonSonucuYazici.Yaz(yazici, sonuc);
        return new WebSimulasyonSonucu(ayarlar.Politika.ToString(), ayarlar, satirlar.AsReadOnly(), parcalar, sonuc.Ozet, yazici.ToString());
    }
}

public sealed record WebKarsilastirma(IReadOnlyList<WebSimulasyonSonucu> Sonuclar, IReadOnlyList<int> DegisenTalepler);
