using KayitHaftasi.Core.Modeller;
using KayitHaftasi.Core.Simulasyon;
using Xunit;

namespace KayitHaftasi.Tests
{
    public class SimulasyonDurumuTestleri
    {
        // Geliş sırasını, gelecek taleplerin beklemesini ve tekrar eklenmemesini doğrular.
        [Fact]
        public void GelenTalepler_ZamaniGeldigindeBirKezEklenmeli()
        {
            // Dosya sırası ile geliş sırası özellikle farklı hazırlanır.
            Talep[] talepler =
            {
                TalepOlustur(1, 10),
                TalepOlustur(3, 0),
                TalepOlustur(2, 0)
            };

            SimulasyonDurumu durum = new SimulasyonDurumu(talepler, 2);

            Assert.Equal(0L, durum.SaatMs);
            Assert.Empty(durum.HazirKuyruk);
            Assert.Equal(2, durum.Isciler.Count);

            // Sıfırıncı milisaniyede gelenler, talep numarası sırasıyla eklenir.
            durum.GelenTalepleriKuyrugaEkle();

            Assert.Equal(2, durum.HazirKuyruk.Count);
            Assert.Equal(2, durum.HazirKuyruk[0].Talep.Numara);
            Assert.Equal(3, durum.HazirKuyruk[1].Talep.Numara);

            // Aynı saatte tekrar çağırmak kuyruğa yeni eleman eklememelidir.
            durum.GelenTalepleriKuyrugaEkle();

            Assert.Equal(2, durum.HazirKuyruk.Count);

            // Üçüncü talebin varış zamanı henüz gelmemiştir.
            durum.SaatMs = 9;
            durum.GelenTalepleriKuyrugaEkle();

            Assert.Equal(2, durum.HazirKuyruk.Count);

            // Tam varış anında üçüncü talep de kuyruğa alınır.
            durum.SaatMs = 10;
            durum.GelenTalepleriKuyrugaEkle();

            Assert.Equal(3, durum.HazirKuyruk.Count);
            Assert.Equal(1, durum.HazirKuyruk[2].Talep.Numara);
            Assert.Equal(3, durum.SonrakiGelisIndeksi);

            // Bütün gelişler işlendiğinde tekrar çağırmak güvenlidir.
            durum.GelenTalepleriKuyrugaEkle();

            Assert.Equal(3, durum.HazirKuyruk.Count);
        }

        // Testte yalnızca numarası ve varış zamanı değişen talepler oluşturur.
        private static Talep TalepOlustur(int numara, long varisMs)
        {
            return new Talep
            {
                Numara = numara,
                VarisMs = varisMs,
                IslemMs = 10,
                Tur = TalepTuru.REZERVASYON,
                KullaniciId = "u1",
                SlotIstekleri = new SlotIstegi[]
                {
                    new SlotIstegi
                    {
                        KaynakId = "LAB-1",
                        SlotNumarasi = 1
                    }
                }
            };
        }

        // Geliş ve çalışma bitişi arasından en erken olay zamanını seçer.
        [Theory]
        [InlineData(30, 20, 20)]
        [InlineData(10, 20, 10)]
        [InlineData(20, 20, 20)]
        public void SonrakiOlay_EnErkenZamaniVermeli(
            long gelisMs,
            long bitisMs,
            long beklenenMs)
        {
            Talep[] talepler =
            {
        TalepOlustur(1, 0),
        TalepOlustur(2, gelisMs)
    };

            SimulasyonDurumu durum = new SimulasyonDurumu(talepler, 1);
            durum.GelenTalepleriKuyrugaEkle();

            // İlk talebin işçiye atanmış olduğu durumu hazırlar.
            TalepCalismaDurumu calisanTalep = Assert.Single(durum.HazirKuyruk);
            durum.HazirKuyruk.RemoveAt(0);

            IsciDurumu isci = durum.Isciler[0];
            isci.AktifTalep = calisanTalep;
            isci.ParcaBaslamaMs = bitisMs - calisanTalep.KalanIslemMs;
            isci.ParcaIslemMs = calisanTalep.KalanIslemMs;
            isci.ParcaBitisMs = bitisMs;

            long? sonuc = durum.SonrakiOlayZamaniniBul();

            Assert.True(sonuc.HasValue);
            Assert.Equal(beklenenMs, sonuc.GetValueOrDefault());
        }

        // Hiç talep ve çalışan işçi yoksa sıradaki olay bulunmamalıdır.
        [Fact]
        public void SonrakiOlay_IsYokkenNullOlmali()
        {
            Talep[] talepler = new Talep[0];
            SimulasyonDurumu durum = new SimulasyonDurumu(talepler, 1);

            long? sonuc = durum.SonrakiOlayZamaniniBul();

            Assert.Null(sonuc);
        }

        // Boş işçilere sırayla atama yapılmasını ve kalan talebin beklemesini doğrular.
        [Fact]
        public void FcfsAtamasi_BosIscileriDoldurupKalanTalebiBekletmeli()
        {
            Talep[] talepler =
            {
        TalepOlustur(1, 0),
        TalepOlustur(2, 0),
        TalepOlustur(3, 0)
    };

            SimulasyonDurumu durum = new SimulasyonDurumu(talepler, 2);

            durum.GelenTalepleriKuyrugaEkle();
            durum.BosIscilereFcfsAtamasiYap();

            IsciDurumu birinciIsci = durum.Isciler[0];
            IsciDurumu ikinciIsci = durum.Isciler[1];

            // İlk iki talep, işçi numarası sırasıyla atanmalıdır.
            TalepCalismaDurumu birinciTalep =
                Assert.IsType<TalepCalismaDurumu>(birinciIsci.AktifTalep);

            TalepCalismaDurumu ikinciTalep =
                Assert.IsType<TalepCalismaDurumu>(ikinciIsci.AktifTalep);

            Assert.Equal(1, birinciTalep.Talep.Numara);
            Assert.Equal(2, ikinciTalep.Talep.Numara);
            Assert.Equal<int?>(1, birinciTalep.SonIsciNumarasi);
            Assert.Equal<int?>(2, ikinciTalep.SonIsciNumarasi);

            // Yardımcı metodun oluşturduğu taleplerin işlem süresi 10 ms'dir.
            Assert.Equal<long?>(0L, birinciTalep.BaslamaMs);
            Assert.Equal<long?>(0L, ikinciTalep.BaslamaMs);
            Assert.Equal<long?>(0L, birinciIsci.ParcaBaslamaMs);
            Assert.Equal<long?>(0L, ikinciIsci.ParcaBaslamaMs);
            Assert.Equal<long?>(10L, birinciIsci.ParcaBitisMs);
            Assert.Equal<long?>(10L, ikinciIsci.ParcaBitisMs);

            // Atama sırasında henüz çalışma süresi tüketilmemiştir.
            Assert.Equal(10L, birinciTalep.KalanIslemMs);
            Assert.Equal(10L, ikinciTalep.KalanIslemMs);

            TalepCalismaDurumu bekleyenTalep = Assert.Single(durum.HazirKuyruk);

            Assert.Equal(3, bekleyenTalep.Talep.Numara);
            Assert.Null(bekleyenTalep.BaslamaMs);

            // İşçiler doluyken yeniden atama çağrısı mevcut işleri değiştirmemelidir.
            durum.BosIscilereFcfsAtamasiYap();

            Assert.Same(birinciTalep, birinciIsci.AktifTalep);
            Assert.Same(ikinciTalep, ikinciIsci.AktifTalep);
            Assert.Same(bekleyenTalep, Assert.Single(durum.HazirKuyruk));
        }

        // Tamamlanma anını ve boşalan işçiye sıradaki talebin atanmasını doğrular.
        [Fact]
        public void BitenTalep_IsciyiBosaltipSiradakiTalebeYerAcmali()
        {
            Talep[] talepler =
            {
        TalepOlustur(1, 0),
        TalepOlustur(2, 0)
    };

            SimulasyonDurumu durum = new SimulasyonDurumu(talepler, 1);

            durum.GelenTalepleriKuyrugaEkle();
            durum.BosIscilereFcfsAtamasiYap();

            IsciDurumu isci = durum.Isciler[0];

            TalepCalismaDurumu ilkTalep =
                Assert.IsType<TalepCalismaDurumu>(isci.AktifTalep);

            // İş 10 ms süreceği için 9 ms anında tamamlanmamalıdır.
            durum.SaatMs = 9;

            Assert.Empty(durum.BitenFcfsTalepleriniIsle());
            Assert.Same(ilkTalep, isci.AktifTalep);
            Assert.Null(ilkTalep.BitisMs);

            // Tam bitiş anında talep tamamlanır ve işçi boşalır.
            durum.SaatMs = 10;

            TalepCalismaDurumu tamamlananTalep =
                Assert.Single(durum.BitenFcfsTalepleriniIsle());

            Assert.Same(ilkTalep, tamamlananTalep);
            Assert.Equal(0L, tamamlananTalep.KalanIslemMs);
            Assert.Equal<long?>(10L, tamamlananTalep.BitisMs);

            Assert.Null(isci.AktifTalep);
            Assert.Null(isci.ParcaBaslamaMs);
            Assert.Null(isci.ParcaBitisMs);
            Assert.Equal(0L, isci.ParcaIslemMs);
            Assert.Equal<int?>(1, isci.SonTalepNumarasi);

            // Tamamlanan talep ikinci kez döndürülmemelidir.
            Assert.Empty(durum.BitenFcfsTalepleriniIsle());

            // Bekleyen ikinci talep, boşalan işçiye atanır.
            durum.BosIscilereFcfsAtamasiYap();

            TalepCalismaDurumu ikinciTalep =
                Assert.IsType<TalepCalismaDurumu>(isci.AktifTalep);

            Assert.Equal(2, ikinciTalep.Talep.Numara);
            Assert.Equal<long?>(10L, ikinciTalep.BaslamaMs);
            Assert.Equal<long?>(20L, isci.ParcaBitisMs);
            Assert.Empty(durum.HazirKuyruk);
        }
    }
}