using System;
using System.Collections.Generic;
using System.Linq;
using KayitHaftasi.Core.Modeller;

namespace KayitHaftasi.Core.Simulasyon
{
    // Bir simülasyon çalıştırmasının saatini, işçilerini ve kuyruklarını tutar.
    public class SimulasyonDurumu
    {
        // Simülasyon zamanı milisaniye cinsindendir ve sıfırdan başlar.
        public long SaatMs { get; set; }

        public IReadOnlyList<IsciDurumu> Isciler { get; }

        // Talepler geliş sırasına göre tutulur, dosyadan gelen numaraları korunur.
        public IReadOnlyList<TalepCalismaDurumu> GelisSirasindakiTalepler { get; }

        // Gelişi henüz işlenmemiş ilk talebin listedeki konumudur.
        public int SonrakiGelisIndeksi { get; set; }

        // Gelmiş ve bitmemiş olan, şu anda hiçbir işçide çalışmayan taleplerdir.
        public List<TalepCalismaDurumu> HazirKuyruk { get; }

        // Atama kayıtları K4 doğrulaması ve zaman çizelgesi için tutulur.
        public List<CalismaParcasi> CalismaParcalari { get; } = new List<CalismaParcasi>();

        public SimulasyonDurumu(
            IReadOnlyList<Talep> talepler,
            int isciSayisi)
        {
            ArgumentNullException.ThrowIfNull(talepler);

            if (isciSayisi < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(isciSayisi),
                    "İşçi sayısı en az 1 olmalıdır.");
            }

            SaatMs = 0;
            SonrakiGelisIndeksi = 0;
            HazirKuyruk = new List<TalepCalismaDurumu>();

            List<IsciDurumu> isciler = new List<IsciDurumu>();

            for (int isciIndeksi = 0; isciIndeksi < isciSayisi; isciIndeksi++)
            {
                isciler.Add(new IsciDurumu(isciIndeksi + 1));
            }

            Isciler = isciler.AsReadOnly();

            // Aynı anda gelen taleplerde küçük talep numarası önce gelir.
            GelisSirasindakiTalepler = talepler
                .OrderBy(talep => talep.VarisMs)
                .ThenBy(talep => talep.Numara)
                .Select(talep => new TalepCalismaDurumu(talep))
                .ToList()
                .AsReadOnly();
        }

        // Simülasyon saatine kadar ulaşmış talepleri bir kez hazır kuyruğa ekler.
        public void GelenTalepleriKuyrugaEkle()
        {
            while (SonrakiGelisIndeksi < GelisSirasindakiTalepler.Count)
            {
                TalepCalismaDurumu siradakiTalep =
                    GelisSirasindakiTalepler[SonrakiGelisIndeksi];

                // Gelecekte ulaşacak talepler sonraki olay anını bekler.
                if (siradakiTalep.Talep.VarisMs > SaatMs)
                {
                    break;
                }

                HazirKuyruk.Add(siradakiTalep);
                SonrakiGelisIndeksi++;
            }
        }

        // Sıradaki talep gelişi ve çalışma parçası bitişleri arasındaki en erken anı bulur.
        public long? SonrakiOlayZamaniniBul()
        {
            long? sonrakiOlayMs = null;

            // Henüz kuyruğa alınmamış ilk talebin geliş zamanını aday olarak alır.
            if (SonrakiGelisIndeksi < GelisSirasindakiTalepler.Count)
            {
                sonrakiOlayMs =
                    GelisSirasindakiTalepler[SonrakiGelisIndeksi].Talep.VarisMs;
            }

            foreach (IsciDurumu isci in Isciler)
            {
                // Boştaki işçilerin planlanmış bir çalışma bitişi yoktur.
                if (isci.AktifTalep == null)
                {
                    continue;
                }

                long bitisMs = isci.ParcaBitisMs
                    ?? throw new InvalidOperationException(
                        "Aktif işçinin çalışma parçası bitiş zamanı tanımlı olmalıdır.");

                if (sonrakiOlayMs == null || bitisMs < sonrakiOlayMs.Value)
                {
                    sonrakiOlayMs = bitisMs;
                }
            }

            return sonrakiOlayMs;
        }

        // Hazır kuyruğun başındaki talepleri boş işçilere numara sırasıyla atar.
        public void BosIscilereFcfsAtamasiYap()
        {
            TalepSecici secici = new TalepSecici(ZamanlamaPolitikasi.FCFS, 1,
                Array.Empty<Kullanici>(), new Dictionary<string, Rol>());
            BosIscilereAtamaYap(secici);
        }

        // Seçilen kesintisiz politikaya göre boş işçilere iş verir.
        public void BosIscilereAtamaYap(TalepSecici secici,
            int kuantumMs = int.MaxValue, int baglamMs = 0, bool roundRobin = false)
        {
            ArgumentNullException.ThrowIfNull(secici);
            if (kuantumMs < 1 || baglamMs < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(kuantumMs), "Geçersiz kuantum veya bağlam süresi.");
            }
            foreach (IsciDurumu isci in Isciler)
            {
                // Çalışmakta olan işçi mevcut talebine devam eder.
                if (isci.AktifTalep != null)
                {
                    continue;
                }

                // Bekleyen talep kalmadığında atama tamamlanır.
                if (HazirKuyruk.Count == 0)
                {
                    break;
                }

                TalepCalismaDurumu talepDurumu = roundRobin
                    ? HazirKuyruk[0] : secici.Sec(HazirKuyruk, SaatMs);

                // K4: İlk atamada ve aynı talebe dönüşte bağlam değişimi yapılmaz.
                bool baglamDegisti = isci.SonTalepNumarasi.HasValue &&
                    isci.SonTalepNumarasi.Value != talepDurumu.Talep.Numara;
                long baslamaMs = checked(SaatMs + (baglamDegisti ? baglamMs : 0));
                long parcaMs = roundRobin
                    ? Math.Min(talepDurumu.KalanIslemMs, kuantumMs)
                    : talepDurumu.KalanIslemMs;

                // Bitiş hesabında sayısal taşma olursa açıkça hata verir.
                long bitisMs = checked(baslamaMs + parcaMs);

                HazirKuyruk.Remove(talepDurumu);

                isci.AktifTalep = talepDurumu;
                isci.ParcaBaslamaMs = baslamaMs;
                isci.ParcaIslemMs = parcaMs;
                isci.ParcaBitisMs = bitisMs;
                isci.SonTalepNumarasi = talepDurumu.Talep.Numara;

                // Talebin ilk başlama zamanı yalnızca bir kez kaydedilir.
                if (talepDurumu.BaslamaMs == null)
                {
                    talepDurumu.BaslamaMs = baslamaMs;
                }

                talepDurumu.SonIsciNumarasi = isci.IsciNumarasi;
                CalismaParcalari.Add(new CalismaParcasi(talepDurumu.Talep.Numara,
                    isci.IsciNumarasi, SaatMs, baslamaMs, bitisMs, baglamDegisti));
            }
        }

        // FCFS'de bu olay anında tamamlanan talepleri döndürür ve işçilerini boşaltır.
        public IReadOnlyList<TalepCalismaDurumu> BitenFcfsTalepleriniIsle()
        {
            return BitenKesintisizTalepleriIsle();
        }

        // FCFS, SJF ve ONCELIK işleri başladıkları işçide bitene kadar çalışır.
        public IReadOnlyList<TalepCalismaDurumu> BitenKesintisizTalepleriIsle()
        {
            return BitenParcalariIsle(out _);
        }

        // K2: Bitmeyen RR talepleri yeni gelişlerden sonra eklenecek ayrı listede tutulur.
        public IReadOnlyList<TalepCalismaDurumu> BitenParcalariIsle(
            out IReadOnlyList<TalepCalismaDurumu> kuyrugaDonecekler)
        {
            List<TalepCalismaDurumu> bekleyenler = new List<TalepCalismaDurumu>();
            List<TalepCalismaDurumu> tamamlananTalepler =
                new List<TalepCalismaDurumu>();

            foreach (IsciDurumu isci in Isciler)
            {
                if (isci.AktifTalep == null)
                {
                    continue;
                }

                // Yalnızca mevcut simülasyon anında biten işler ele alınır.
                if (isci.ParcaBitisMs != SaatMs)
                {
                    continue;
                }

                TalepCalismaDurumu talepDurumu = isci.AktifTalep;

                // Bağlam süresi çalışma süresinden düşülmez.
                talepDurumu.KalanIslemMs = checked(talepDurumu.KalanIslemMs - isci.ParcaIslemMs);
                if (talepDurumu.KalanIslemMs == 0)
                {
                    talepDurumu.BitisMs = SaatMs;
                    tamamlananTalepler.Add(talepDurumu);
                }
                else
                {
                    bekleyenler.Add(talepDurumu);
                }

                // İşçi yeni bir talep alabilecek duruma getirilir.
                isci.AktifTalep = null;
                isci.ParcaBaslamaMs = null;
                isci.ParcaBitisMs = null;
                isci.ParcaIslemMs = 0;
            }

            kuyrugaDonecekler = bekleyenler.OrderBy(durum => durum.Talep.Numara).ToList().AsReadOnly();
            // K5: Aynı anda biten talepler talep numarasına göre sonuçlandırılır.
            return tamamlananTalepler
                .OrderBy(talepDurumu => talepDurumu.Talep.Numara)
                .ToList()
                .AsReadOnly();
        }
    }
}
