using KayitHaftasi.Core.Modeller;
using KayitHaftasi.Core.Simulasyon;
using Xunit;

namespace KayitHaftasi.Tests
{
    // Yönerge örneği ile RR, olay sırası ve bağlam değişimi sınırlarını doğrular.
    public class GunBesZamanlamaTestleri
    {
        [Fact]
        public void YonergeOrnegi_TumZamanlarVeParcalarEslesmeli()
        {
            int[] varislar = { 0, 0, 10, 15, 30, 35, 40, 45 };
            int[] sureler = { 50, 20, 30, 10, 10, 10, 10, 20 };
            Talep[] talepler = Enumerable.Range(0, 8)
                .Select(indeks => TalepOlustur(indeks + 1, varislar[indeks], sureler[indeks])).ToArray();
            ZamanlamaSonucu sonuc = ZamanlamaSimulasyonu.Calistir(Baslangic(ZamanlamaPolitikasi.RR, 2, 20, 5), talepler);
            long?[] baslamalar = { 0, 0, 25, 25, 50, 65, 65, 80 };
            long?[] bitisler = { 105, 20, 90, 35, 60, 75, 75, 100 };
            int?[] isciler = { 2, 2, 2, 2, 1, 1, 2, 1 };
            Assert.Equal(baslamalar, sonuc.Talepler.Select(talep => talep.BaslamaMs));
            Assert.Equal(bitisler, sonuc.Talepler.Select(talep => talep.BitisMs));
            Assert.Equal(isciler, sonuc.Talepler.Select(talep => talep.SonIsciNumarasi));
            Assert.Equal(new int[] { 2, 4, 5, 6, 7, 3, 8, 1 }, sonuc.TamamlanmaSirasi);
            Assert.Equal(105L, sonuc.ToplamSureMs);
            Assert.Equal(225L, sonuc.ToplamBeklemeMs);
            Assert.Equal(55L, sonuc.EnUzunBeklemeMs);
            Assert.Equal(9, sonuc.BaglamDegisimiSayisi);
            Assert.Equal(11, sonuc.Parcalar.Count);
            // PDF'deki işçi çizelgesinin tüm çalışma parçalarını karşılaştırır.
            Assert.Equal(new int[] { 1, 2, 3, 4, 1, 5, 6, 7, 8, 3, 1 },
                sonuc.Parcalar.Select(parca => parca.TalepNumarasi));
            Assert.Equal(new long[] { 0, 0, 25, 25, 40, 50, 65, 65, 80, 80, 95 },
                sonuc.Parcalar.Select(parca => parca.BaslamaMs));
            Assert.Equal(new long[] { 20, 20, 45, 35, 60, 60, 75, 75, 100, 90, 105 },
                sonuc.Parcalar.Select(parca => parca.BitisMs));
            Assert.All(sonuc.Talepler, talep => Assert.Equal(0L, talep.KalanIslemMs));
            foreach (Talep talep in talepler)
            {
                Assert.Equal((long)talep.IslemMs, sonuc.Parcalar.Where(parca => parca.TalepNumarasi == talep.Numara)
                    .Sum(parca => parca.BitisMs - parca.BaslamaMs));
            }
        }

        [Fact]
        public void KuantumAnindakiGelis_DonenTaleptenOnceAlinmali()
        {
            ZamanlamaSonucu sonuc = ZamanlamaSimulasyonu.Calistir(Baslangic(ZamanlamaPolitikasi.RR, 1, 10, 0),
                new Talep[] { TalepOlustur(1, 0, 20), TalepOlustur(2, 10, 1) });
            Assert.Equal(new int[] { 1, 2, 1 }, sonuc.Parcalar.Select(parca => parca.TalepNumarasi));
            Assert.Equal<long?>(10, sonuc.Talepler[1].BaslamaMs);
            Assert.Equal<long?>(21, sonuc.Talepler[0].BitisMs);
            Assert.Equal(2, sonuc.BaglamDegisimiSayisi);
        }

        [Theory]
        [InlineData(5, 1)]
        [InlineData(10, 1)]
        [InlineData(25, 3)]
        public void TekTalep_AyniIscideDonunceBaglamOlmamali(int sure, int parcaSayisi)
        {
            ZamanlamaSonucu sonuc = ZamanlamaSimulasyonu.Calistir(Baslangic(ZamanlamaPolitikasi.RR, 1, 10, 7),
                new Talep[] { TalepOlustur(1, 0, sure) });
            Assert.Equal(parcaSayisi, sonuc.Parcalar.Count);
            Assert.Equal(0, sonuc.BaglamDegisimiSayisi);
            Assert.Equal((long)sure, sonuc.ToplamSureMs);
            Assert.Equal(0L, sonuc.ToplamBeklemeMs);
        }

        [Theory]
        [InlineData(ZamanlamaPolitikasi.FCFS)]
        [InlineData(ZamanlamaPolitikasi.SJF)]
        [InlineData(ZamanlamaPolitikasi.ONCELIK)]
        [InlineData(ZamanlamaPolitikasi.RR)]
        public void BostaKaldiktanSonraFarkliTalep_BaglamOdemeli(ZamanlamaPolitikasi politika)
        {
            ZamanlamaSonucu sonuc = ZamanlamaSimulasyonu.Calistir(Baslangic(politika, 1, 10, 5),
                new Talep[] { TalepOlustur(1, 0, 1), TalepOlustur(2, 20, 1) });
            Assert.Equal<long?>(25, sonuc.Talepler[1].BaslamaMs);
            Assert.Equal<long?>(26, sonuc.Talepler[1].BitisMs);
            Assert.Equal(1, sonuc.BaglamDegisimiSayisi);
            Assert.Equal(5L, sonuc.ToplamBeklemeMs);
        }

        [Fact]
        public void BaglamSirasindaYeniKisaIs_AtanmisIsiDegistirmemeli()
        {
            ZamanlamaSonucu sonuc = ZamanlamaSimulasyonu.Calistir(Baslangic(ZamanlamaPolitikasi.SJF, 1, 10, 5),
                new Talep[] { TalepOlustur(1, 0, 1), TalepOlustur(2, 1, 10), TalepOlustur(3, 2, 1) });
            Assert.Equal<long?>(6, sonuc.Talepler[1].BaslamaMs);
            Assert.Equal<long?>(16, sonuc.Talepler[1].BitisMs);
            Assert.Equal<long?>(21, sonuc.Talepler[2].BaslamaMs);
        }

        [Fact]
        public void EszamanliRrDonusu_TalepNumarasiylaOlmali()
        {
            // RR'nin önceki turlarından oluşabilecek ters kuyruk sırasını kurar.
            SimulasyonDurumu durum = new SimulasyonDurumu(
                new Talep[] { TalepOlustur(1, 0, 20), TalepOlustur(2, 0, 20) }, 2);
            durum.GelenTalepleriKuyrugaEkle();
            durum.HazirKuyruk.Reverse();
            TalepSecici secici = new TalepSecici(ZamanlamaPolitikasi.FCFS, 50,
                Array.Empty<Kullanici>(), new Dictionary<string, Rol>());
            durum.BosIscilereAtamaYap(secici, 10, 0, true);
            Assert.Equal(2, durum.Isciler[0].AktifTalep!.Talep.Numara);
            durum.SaatMs = 10;
            Assert.Empty(durum.BitenParcalariIsle(out IReadOnlyList<TalepCalismaDurumu> donenler));
            Assert.Equal(new int[] { 1, 2 }, donenler.Select(talep => talep.Talep.Numara));
            Assert.All(donenler, talep => Assert.Equal(10L, talep.KalanIslemMs));
        }

        [Fact]
        public void BosGirdi_OlculerSifirOlmali()
        {
            ZamanlamaSonucu sonuc = ZamanlamaSimulasyonu.Calistir(Baslangic(ZamanlamaPolitikasi.RR, 2, 10, 5), Array.Empty<Talep>());
            Assert.Empty(sonuc.Talepler);
            Assert.Empty(sonuc.Parcalar);
            Assert.Equal(0L, sonuc.ToplamSureMs);
            Assert.Equal(0L, sonuc.ToplamBeklemeMs);
        }

        private static BaslangicVerisi Baslangic(ZamanlamaPolitikasi politika, int isciler, int kuantum, int baglam)
        {
            return new BaslangicVerisi
            {
                Parametreler = new CalismaParametreleri { Politika = politika, IsciSayisi = isciler,
                    KuantumMs = kuantum, BaglamMs = baglam, YaslanmaMs = 50 },
                Roller = new Dictionary<string, Rol>(), Kullanicilar = Array.Empty<Kullanici>(),
                Kaynaklar = Array.Empty<Kaynak>()
            };
        }

        private static Talep TalepOlustur(int numara, long varis, int sure)
        {
            return new Talep { Numara = numara, VarisMs = varis, IslemMs = sure,
                KullaniciId = "u1", Tur = TalepTuru.REZERVASYON,
                SlotIstekleri = new SlotIstegi[] { new SlotIstegi { KaynakId = "LAB-1", SlotNumarasi = 1 } } };
        }
    }
}
