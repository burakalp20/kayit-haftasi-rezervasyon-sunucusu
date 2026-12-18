using KayitHaftasi.Core.Modeller;

namespace KayitHaftasi.Core.Simulasyon
{
    // K2-K4: Dört politikayı başlangıç dosyasındaki parametrelerle çalıştırır.
    public static class ZamanlamaSimulasyonu
    {
        public static ZamanlamaSonucu Calistir(BaslangicVerisi baslangic, IReadOnlyList<Talep> talepler,
            Action<TalepCalismaDurumu>? tamamlaninca = null,
            Action<SimulasyonDurumu>? gozlemle = null, CancellationToken iptal = default)
        {
            ArgumentNullException.ThrowIfNull(baslangic);
            ArgumentNullException.ThrowIfNull(talepler);
            CalismaParametreleri parametreler = baslangic.Parametreler;
            if (parametreler.KuantumMs < 1 || parametreler.BaglamMs < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(baslangic), "Kuantum pozitif, bağlam süresi sıfır veya pozitif olmalıdır.");
            }
            foreach (Talep talep in talepler)
            {
                if (talep.VarisMs < 0 || talep.IslemMs < 1)
                {
                    throw new ArgumentOutOfRangeException(nameof(talepler), "Geçersiz talep zamanı.");
                }
            }
            bool roundRobin = parametreler.Politika == ZamanlamaPolitikasi.RR;
            // RR seçimi hazır kuyruğun başından yapılır; diğerleri seçiciyi kullanır.
            TalepSecici secici = new TalepSecici(roundRobin ? ZamanlamaPolitikasi.FCFS : parametreler.Politika,
                parametreler.YaslanmaMs, baslangic.Kullanicilar, baslangic.Roller);
            SimulasyonDurumu durum = new SimulasyonDurumu(talepler, parametreler.IsciSayisi);
            List<TalepCalismaDurumu> tamamlananlar = new List<TalepCalismaDurumu>();
            while (true)
            {
                iptal.ThrowIfCancellationRequested();
                // K2'nin dört adımı: bitiş, geliş, RR dönüşü, işçilere atama.
                IReadOnlyList<TalepCalismaDurumu> bitenler = durum.BitenParcalariIsle(
                    out IReadOnlyList<TalepCalismaDurumu> donenler);
                foreach (TalepCalismaDurumu biten in bitenler)
                {
                    // K5: Etki yalnızca son parçada, eşit bitişlerde numara sırasıyla uygulanır.
                    tamamlaninca?.Invoke(biten);
                    tamamlananlar.Add(biten);
                }
                durum.GelenTalepleriKuyrugaEkle();
                durum.HazirKuyruk.AddRange(donenler);
                durum.BosIscilereAtamaYap(secici, parametreler.KuantumMs, parametreler.BaglamMs, roundRobin);
                gozlemle?.Invoke(durum);
                long? sonraki = durum.SonrakiOlayZamaniniBul();
                if (!sonraki.HasValue)
                {
                    break;
                }
                if (sonraki.Value <= durum.SaatMs)
                {
                    throw new InvalidOperationException("Olay saati ilerlemelidir.");
                }
                durum.SaatMs = sonraki.Value;
            }

            long toplamBeklemeMs = 0;
            long enUzunBeklemeMs = 0;
            foreach (TalepCalismaDurumu sonuc in tamamlananlar)
            {
                long bitisMs = sonuc.BitisMs ?? throw new InvalidOperationException("Tamamlanan talebin bitişi eksik.");
                long beklemeMs = checked(bitisMs - sonuc.Talep.VarisMs - sonuc.Talep.IslemMs);
                toplamBeklemeMs = checked(toplamBeklemeMs + beklemeMs);
                enUzunBeklemeMs = Math.Max(enUzunBeklemeMs, beklemeMs);
            }
            return new ZamanlamaSonucu
            {
                Talepler = tamamlananlar.OrderBy(sonuc => sonuc.Talep.Numara).ToList().AsReadOnly(),
                TamamlanmaSirasi = tamamlananlar.Select(sonuc => sonuc.Talep.Numara).ToList().AsReadOnly(),
                Parcalar = durum.CalismaParcalari.AsReadOnly(),
                ToplamSureMs = durum.SaatMs,
                ToplamBeklemeMs = toplamBeklemeMs,
                EnUzunBeklemeMs = enUzunBeklemeMs,
                BaglamDegisimiSayisi = durum.CalismaParcalari.Count(parca => parca.BaglamDegisti)
            };
        }
    }
}
