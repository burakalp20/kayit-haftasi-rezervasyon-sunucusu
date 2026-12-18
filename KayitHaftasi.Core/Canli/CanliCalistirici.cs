using System.Collections.Concurrent;
using System.Diagnostics;
using KayitHaftasi.Core.Modeller;
using KayitHaftasi.Core.Rezervasyon;

namespace KayitHaftasi.Core.Canli
{
    public static class CanliCalistirici
    {
        // K9: Politika ve varış zamanından bağımsız FIFO; isci_sayisi kadar gerçek Thread.
        public static CanliSonuc Calistir(BaslangicVerisi baslangic, IReadOnlyList<Talep> talepler,
            Action<int>? ilerleme = null, CancellationToken iptal = default)
        {
            ArgumentNullException.ThrowIfNull(baslangic);
            ArgumentNullException.ThrowIfNull(talepler);
            int isciSayisi = baslangic.Parametreler.IsciSayisi;
            if (isciSayisi < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(baslangic), "En az bir işçi gerekir.");
            }
            HashSet<int> numaralar = new HashSet<int>();
            foreach (Talep talep in talepler)
            {
                if (talep.Numara < 1 || !numaralar.Add(talep.Numara) || talep.IslemMs < 1 || talep.VarisMs < 0)
                {
                    throw new ArgumentException("Talep numaraları pozitif ve tekil, süre pozitif, varış negatif olmayan değer olmalıdır.", nameof(talepler));
                }
            }
            RezervasyonDefteri defter = new RezervasyonDefteri(baslangic);
            ConcurrentQueue<Talep> kuyruk = new ConcurrentQueue<Talep>(talepler.OrderBy(talep => talep.Numara));
            ConcurrentQueue<IslemGunluguKaydi> gunluk = new ConcurrentQueue<IslemGunluguKaydi>();
            ConcurrentQueue<Exception> hatalar = new ConcurrentQueue<Exception>();
            List<Thread> isciler = new List<Thread>();
            int uygulamaSirasi = 0;
            int tamamlananSayisi = 0;
            Stopwatch saat = Stopwatch.StartNew();
            try
            {
                for (int isciIndeksi = 1; isciIndeksi <= isciSayisi; isciIndeksi++)
                {
                    iptal.ThrowIfCancellationRequested();
                    int isciNumarasi = isciIndeksi;
                    Thread isci = new Thread(() =>
                    {
                        try
                        {
                            while (kuyruk.TryDequeue(out Talep? talep))
                            {
                                iptal.ThrowIfCancellationRequested();
                                // Bekleme boyunca kullanıcı, slot veya günlük kilidi tutulmaz.
                                if (iptal.CanBeCanceled)
                                {
                                    if (iptal.WaitHandle.WaitOne(talep.IslemMs)) iptal.ThrowIfCancellationRequested();
                                }
                                else Thread.Sleep(talep.IslemMs);
                                defter.UygulaVeKaydet(talep, hata =>
                                {
                                    // Paylaşılan kısa sayaç işlemi iş kurallarını genel kilitle serileştirmez.
                                    int sira = Interlocked.Increment(ref uygulamaSirasi);
                                    gunluk.Enqueue(new IslemGunluguKaydi(sira, talep.Numara, isciNumarasi,
                                        hata.HasValue ? TalepSonucDurumu.RED : TalepSonucDurumu.TAMAM, hata));
                                });
                                // Arayüz bildirimi kullanıcı/slot kilitlerinin dışındadır.
                                ilerleme?.Invoke(Interlocked.Increment(ref tamamlananSayisi));
                            }
                        }
                        catch (Exception hata)
                        {
                            // Thread istisnası süreci düşürmez; çağıran bütün işçiler toplandıktan sonra öğrenir.
                            hatalar.Enqueue(hata);
                        }
                    }) { IsBackground = true, Name = $"Rezervasyon işçisi {isciNumarasi}" };
                    isci.Start();
                    isciler.Add(isci);
                }
            }
            finally
            {
                // Başlatma hatasında bile daha önce başlatılan işçiler geride bırakılmaz.
                foreach (Thread isci in isciler)
                {
                    isci.Join();
                }
                saat.Stop();
            }
            iptal.ThrowIfCancellationRequested();
            if (!hatalar.IsEmpty)
            {
                throw new AggregateException("Canlı çalışma tamamlanamadı.", hatalar);
            }
            // Bağımsız işlemler sıra aldıktan sonra farklı hızda kuyruğa yazabilir.
            IReadOnlyList<IslemGunluguKaydi> siraliGunluk = gunluk.OrderBy(kayit => kayit.Sira).ToList().AsReadOnly();
            return new CanliSonuc
            {
                Gunluk = siraliGunluk, GecenSureMs = saat.ElapsedMilliseconds,
                Dogrulama = GunlukDogrulayici.Dogrula(baslangic, talepler, siraliGunluk)
            };
        }
    }
}
