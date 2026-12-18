using KayitHaftasi.Core.Modeller;

namespace KayitHaftasi.Core.Simulasyon
{
    // K3: Hazır talepleri seçim anındaki politika ve yaşlanmaya göre sıralar.
    public sealed class TalepSecici
    {
        private readonly ZamanlamaPolitikasi politika;
        private readonly int yaslanmaMs;
        private readonly Dictionary<string, int> kullaniciOncelikleri;

        public TalepSecici(ZamanlamaPolitikasi politika, int yaslanmaMs,
            IReadOnlyList<Kullanici> kullanicilar, IReadOnlyDictionary<string, Rol> roller)
        {
            ArgumentNullException.ThrowIfNull(kullanicilar);
            ArgumentNullException.ThrowIfNull(roller);
            if (politika != ZamanlamaPolitikasi.FCFS && politika != ZamanlamaPolitikasi.SJF &&
                politika != ZamanlamaPolitikasi.ONCELIK)
            {
                throw new NotSupportedException("Bu çalıştırıcı FCFS, SJF ve ONCELIK destekler.");
            }
            if (yaslanmaMs < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(yaslanmaMs));
            }
            this.politika = politika;
            this.yaslanmaMs = yaslanmaMs;
            kullaniciOncelikleri = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (Kullanici kullanici in kullanicilar)
            {
                kullaniciOncelikleri.Add(kullanici.Id, roller[kullanici.RolAdi].Oncelik);
            }
        }

        // Tanımsız kullanıcının rol önceliği sıfırdır, yaşlanması yine hesaplanır.
        public long EtkinOnceligiHesapla(Talep talep, long saatMs)
        {
            ArgumentNullException.ThrowIfNull(talep);
            if (saatMs < talep.VarisMs)
            {
                throw new ArgumentOutOfRangeException(nameof(saatMs));
            }
            kullaniciOncelikleri.TryGetValue(talep.KullaniciId, out int rolOnceligi);
            long beklemeMs = checked(saatMs - talep.VarisMs);
            return checked(rolOnceligi + beklemeMs / yaslanmaMs);
        }

        // Eşitlikte önce varış zamanı, ardından talep numarası kullanılır.
        public TalepCalismaDurumu Sec(IReadOnlyList<TalepCalismaDurumu> hazirKuyruk, long saatMs)
        {
            ArgumentNullException.ThrowIfNull(hazirKuyruk);
            if (hazirKuyruk.Count == 0)
            {
                throw new InvalidOperationException("Boş hazır kuyruktan talep seçilemez.");
            }
            return Sirala(hazirKuyruk, saatMs).First();
        }

        // Zaman gezgininde de aynı seçim sırası kullanılır; kurallar arayüzde kopyalanmaz.
        public IEnumerable<TalepCalismaDurumu> Sirala(IEnumerable<TalepCalismaDurumu> hazirKuyruk, long saatMs)
        {
            IOrderedEnumerable<TalepCalismaDurumu> sirali = politika switch
            {
                ZamanlamaPolitikasi.FCFS => hazirKuyruk.OrderBy(durum => durum.Talep.VarisMs),
                ZamanlamaPolitikasi.SJF => hazirKuyruk.OrderBy(durum => durum.Talep.IslemMs)
                    .ThenBy(durum => durum.Talep.VarisMs),
                ZamanlamaPolitikasi.ONCELIK => hazirKuyruk
                    .OrderByDescending(durum => EtkinOnceligiHesapla(durum.Talep, saatMs))
                    .ThenBy(durum => durum.Talep.VarisMs),
                _ => throw new NotSupportedException("Desteklenmeyen politika.")
            };
            return sirali.ThenBy(durum => durum.Talep.Numara);
        }
    }
}
