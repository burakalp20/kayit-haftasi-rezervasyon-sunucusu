using KayitHaftasi.Core.Modeller;
using KayitHaftasi.Core.Rezervasyon;

namespace KayitHaftasi.Core.Simulasyon
{
    // Zamanlayıcı ve rezervasyon kurallarını arayüzden bağımsız birleştirir.
    public static class RezervasyonSimulasyonu
    {
        public static SimulasyonSonucu Calistir(BaslangicVerisi baslangic, IReadOnlyList<Talep> talepler,
            Action<SimulasyonDurumu, RezervasyonDefteri>? gozlemle = null, CancellationToken iptal = default)
        {
            ArgumentNullException.ThrowIfNull(baslangic);
            ArgumentNullException.ThrowIfNull(talepler);
            RezervasyonDefteri defter = new RezervasyonDefteri(baslangic);
            List<TalepSonucu> sonuclar = new List<TalepSonucu>();
            ZamanlamaSonucu zamanlama = ZamanlamaSimulasyonu.Calistir(baslangic, talepler, tamamlanan =>
            {
                HataKodu? hata = defter.Uygula(tamamlanan.Talep);
                long bitisMs = tamamlanan.BitisMs ?? throw new InvalidOperationException("Bitiş zamanı eksik.");
                sonuclar.Add(new TalepSonucu
                {
                    Numara = tamamlanan.Talep.Numara,
                    Isci = tamamlanan.SonIsciNumarasi ?? throw new InvalidOperationException("Son işçi eksik."),
                    BaslamaMs = tamamlanan.BaslamaMs ?? throw new InvalidOperationException("Başlama zamanı eksik."),
                    BitisMs = bitisMs,
                    BeklemeMs = checked(bitisMs - tamamlanan.Talep.VarisMs - tamamlanan.Talep.IslemMs),
                    Durum = hata.HasValue ? TalepSonucDurumu.RED : TalepSonucDurumu.TAMAM,
                    Kod = hata
                });
            }, durum => gozlemle?.Invoke(durum, defter), iptal);
            int kabulSayisi = sonuclar.Count(sonuc => sonuc.Durum == TalepSonucDurumu.TAMAM);
            return new SimulasyonSonucu
            {
                TalepSonuclari = sonuclar.OrderBy(sonuc => sonuc.Numara).ToList().AsReadOnly(),
                Parcalar = zamanlama.Parcalar,
                Ozet = new SimulasyonOzeti
                {
                    ToplamSureMs = zamanlama.ToplamSureMs,
                    ToplamBeklemeMs = zamanlama.ToplamBeklemeMs,
                    EnUzunBeklemeMs = zamanlama.EnUzunBeklemeMs,
                    BaglamDegisimiSayisi = zamanlama.BaglamDegisimiSayisi,
                    KabulSayisi = kabulSayisi,
                    RetSayisi = checked(sonuclar.Count - kabulSayisi)
                }
            };
        }
    }
}
