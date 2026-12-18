using KayitHaftasi.Core.Modeller;

namespace KayitHaftasi.Core.Simulasyon;

public sealed record IsciAnlikDurumu(int Isci, int? Talep, string Durum);
public sealed record SlotSahipligi(string Kaynak, int Slot, string? Sahip);
public sealed record ZamanGoruntusu(long AnMs, IReadOnlyList<int> HazirKuyruk,
    IReadOnlyList<IsciAnlikDurumu> Isciler, IReadOnlyList<SlotSahipligi> Slotlar);

public static class ZamanGezgini
{
    // An, o milisaniyedeki K2 adımlarının tamamı uygulandıktan sonraki durumu gösterir.
    // Bütün anların büyük kopyalarını tutmak yerine istenen tek görüntüyü çıkarır.
    public static ZamanGoruntusu Incele(BaslangicVerisi baslangic, IReadOnlyList<Talep> talepler,
        long anMs, CancellationToken iptal = default)
    {
        if (anMs < 0) throw new ArgumentOutOfRangeException(nameof(anMs));
        ZamanGoruntusu? goruntu = null;
        RezervasyonSimulasyonu.Calistir(baslangic, talepler, (durum, defter) =>
        {
            long? sonraki = durum.SonrakiOlayZamaniniBul();
            if (durum.SaatMs > anMs || (sonraki.HasValue && sonraki.Value <= anMs)) return;
            IEnumerable<TalepCalismaDurumu> kuyruk = durum.HazirKuyruk;
            if (baslangic.Parametreler.Politika != ZamanlamaPolitikasi.RR)
            {
                TalepSecici secici = new(baslangic.Parametreler.Politika,
                    baslangic.Parametreler.YaslanmaMs, baslangic.Kullanicilar, baslangic.Roller);
                kuyruk = secici.Sirala(kuyruk, anMs);
            }
            IsciAnlikDurumu[] isciler = durum.Isciler.Select(isci => new IsciAnlikDurumu(
                isci.IsciNumarasi, isci.AktifTalep?.Talep.Numara,
                isci.AktifTalep == null ? "BOŞTA" : anMs < isci.ParcaBaslamaMs ? "BAĞLAM" : "ÇALIŞIYOR")).ToArray();
            IReadOnlyDictionary<(string KaynakId, int SlotNumarasi), string> sahipler = defter.SahiplikleriKopyala();
            List<SlotSahipligi> slotlar = new();
            foreach (Kaynak kaynak in baslangic.Kaynaklar)
            {
                for (long slot = 1; slot <= kaynak.SlotSayisi; slot++)
                {
                    int numara = checked((int)slot);
                    sahipler.TryGetValue((kaynak.Id, numara), out string? sahip);
                    slotlar.Add(new SlotSahipligi(kaynak.Id, numara, sahip));
                }
            }
            goruntu = new(anMs, kuyruk.Select(talep => talep.Talep.Numara).ToArray(), isciler, slotlar);
        }, iptal);
        return goruntu ?? throw new InvalidOperationException("Zaman görüntüsü oluşturulamadı.");
    }
}
