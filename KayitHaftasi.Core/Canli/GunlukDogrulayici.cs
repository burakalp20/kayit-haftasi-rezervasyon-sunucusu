using KayitHaftasi.Core.Modeller;
using KayitHaftasi.Core.Rezervasyon;

namespace KayitHaftasi.Core.Canli
{
    public static class GunlukDogrulayici
    {
        // Başlangıçtan itibaren tek iş parçacığında aynı etkileri tekrar uygular.
        public static GunlukDogrulamaSonucu Dogrula(BaslangicVerisi baslangic,
            IReadOnlyList<Talep> talepler, IReadOnlyList<IslemGunluguKaydi> gunluk)
        {
            ArgumentNullException.ThrowIfNull(baslangic);
            ArgumentNullException.ThrowIfNull(talepler);
            ArgumentNullException.ThrowIfNull(gunluk);
            Dictionary<int, Talep> talepSozlugu = new Dictionary<int, Talep>();
            foreach (Talep talep in talepler)
            {
                if (talep.Numara < 1 || !talepSozlugu.TryAdd(talep.Numara, talep))
                {
                    return new(false, "Girdide geçersiz veya tekrarlı talep numarası var.");
                }
            }
            if (gunluk.Count != talepler.Count)
            {
                return new(false, "Günlük satır sayısı talep sayısıyla eşleşmiyor.");
            }
            HashSet<int> gorulenler = new HashSet<int>();
            RezervasyonDefteri defter = new RezervasyonDefteri(baslangic);
            for (int indeks = 0; indeks < gunluk.Count; indeks++)
            {
                IslemGunluguKaydi kayit = gunluk[indeks];
                if (kayit.Sira != indeks + 1 || kayit.Isci < 1 || kayit.Isci > baslangic.Parametreler.IsciSayisi)
                {
                    return new(false, $"Satır {indeks + 1}: sıra veya işçi numarası geçersiz.");
                }
                if (!talepSozlugu.TryGetValue(kayit.Numara, out Talep? talep) || !gorulenler.Add(kayit.Numara))
                {
                    return new(false, $"Satır {indeks + 1}: tanımsız veya tekrarlı talep.");
                }
                HataKodu? beklenenKod = defter.Uygula(talep);
                TalepSonucDurumu beklenenDurum = beklenenKod.HasValue ? TalepSonucDurumu.RED : TalepSonucDurumu.TAMAM;
                if (kayit.Durum != beklenenDurum || kayit.Kod != beklenenKod)
                {
                    return new(false, $"Talep {kayit.Numara}: günlük kararı yeniden oynatma sonucuyla eşleşmiyor.");
                }
            }
            return new(true, $"{gunluk.Count} talep birer kez uygulandı; bütün kararlar yeniden oynatmayla eşleşti.");
        }
    }
}
