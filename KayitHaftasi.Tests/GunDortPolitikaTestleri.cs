using KayitHaftasi.Core.Modeller;
using KayitHaftasi.Core.Simulasyon;
using Xunit;

namespace KayitHaftasi.Tests
{
    // K3 politikalarının seçim, yaşlanma ve kesintisizlik davranışlarını sınar.
    public class GunDortPolitikaTestleri
    {
        [Theory]
        [InlineData(ZamanlamaPolitikasi.FCFS, 1)]
        [InlineData(ZamanlamaPolitikasi.SJF, 2)]
        [InlineData(ZamanlamaPolitikasi.ONCELIK, 3)]
        public void AyniGirdi_PolitikayaGoreIlkTalepDegismeli(ZamanlamaPolitikasi politika, int ilkNumara)
        {
            Talep[] talepler = { TalepOlustur(1, 0, 20), TalepOlustur(2, 0, 2),
                TalepOlustur(3, 0, 10, "teknisyen") };
            IReadOnlyList<TalepCalismaDurumu> sonuc = KesintisizSimulasyon.Calistir(talepler, 1, Secici(politika));
            Assert.Equal(ilkNumara, Assert.Single(sonuc.Where(durum => durum.BaslamaMs == 0)).Talep.Numara);
            Assert.All(sonuc, durum => Assert.Equal<long?>(durum.Talep.IslemMs, durum.BitisMs - durum.BaslamaMs));
        }

        [Theory]
        [InlineData(ZamanlamaPolitikasi.FCFS)]
        [InlineData(ZamanlamaPolitikasi.SJF)]
        [InlineData(ZamanlamaPolitikasi.ONCELIK)]
        public void Esitlikte_VarisSonraNumaraKullanilmali(ZamanlamaPolitikasi politika)
        {
            TalepCalismaDurumu[] kuyruk =
            {
                new TalepCalismaDurumu(TalepOlustur(1, 10, 5)),
                new TalepCalismaDurumu(TalepOlustur(3, 0, 5)),
                new TalepCalismaDurumu(TalepOlustur(2, 0, 5))
            };
            Assert.Equal(2, Secici(politika).Sec(kuyruk, 10).Talep.Numara);
        }

        [Theory]
        [InlineData(49, 1)]
        [InlineData(50, 2)]
        [InlineData(99, 2)]
        [InlineData(100, 3)]
        [InlineData(120, 3)]
        public void Yaslanma_TamSinirdaArtmali(long saatMs, long beklenen)
        {
            Assert.Equal(beklenen, Secici(ZamanlamaPolitikasi.ONCELIK)
                .EtkinOnceligiHesapla(TalepOlustur(1, 0, 5), saatMs));
        }

        [Fact]
        public void Yaslanma_SecimAnindaYenidenHesaplanmali()
        {
            // İlk iş 120 ms sürerken öğrenci bekler, teknisyen tam bitiş anında gelir.
            Talep[] talepler = { TalepOlustur(1, 0, 120, "teknisyen"),
                TalepOlustur(2, 0, 5), TalepOlustur(3, 120, 1, "teknisyen") };
            IReadOnlyList<TalepCalismaDurumu> sonuc = KesintisizSimulasyon.Calistir(
                talepler, 1, Secici(ZamanlamaPolitikasi.ONCELIK));
            Assert.Equal<long?>(120L, sonuc[1].BaslamaMs);
            Assert.Equal<long?>(125L, sonuc[2].BaslamaMs);
        }

        [Fact]
        public void TanimsizKullanici_SifirRolOnceligiyleYaslanmali()
        {
            TalepSecici secici = Secici(ZamanlamaPolitikasi.ONCELIK);
            Talep talep = TalepOlustur(1, 0, 5, "bilinmeyen");
            Assert.Equal(0L, secici.EtkinOnceligiHesapla(talep, 0));
            Assert.Equal(2L, secici.EtkinOnceligiHesapla(talep, 100));
        }

        [Theory]
        [InlineData(ZamanlamaPolitikasi.SJF)]
        [InlineData(ZamanlamaPolitikasi.ONCELIK)]
        public void YeniTalep_CalisanIsiKesmemeli(ZamanlamaPolitikasi politika)
        {
            Talep[] talepler = { TalepOlustur(1, 0, 20), TalepOlustur(2, 1, 1, "teknisyen") };
            IReadOnlyList<TalepCalismaDurumu> sonuc = KesintisizSimulasyon.Calistir(talepler, 1, Secici(politika));
            Assert.Equal<long?>(20L, sonuc[0].BitisMs);
            Assert.Equal<long?>(20L, sonuc[1].BaslamaMs);
        }

        [Theory]
        [InlineData(ZamanlamaPolitikasi.SJF, 2, 3)]
        [InlineData(ZamanlamaPolitikasi.ONCELIK, 3, 1)]
        public void CokIsci_SecilenTalepleriIsciSirasiylaAlmali(
            ZamanlamaPolitikasi politika, int birinciNumara, int ikinciNumara)
        {
            Talep[] talepler = { TalepOlustur(1, 0, 20), TalepOlustur(2, 0, 2),
                TalepOlustur(3, 0, 10, "teknisyen") };
            IReadOnlyList<TalepCalismaDurumu> sonuc = KesintisizSimulasyon.Calistir(talepler, 2, Secici(politika));
            Assert.Equal<long?>(0L, sonuc[birinciNumara - 1].BaslamaMs);
            Assert.Equal<int?>(1, sonuc[birinciNumara - 1].SonIsciNumarasi);
            Assert.Equal<long?>(0L, sonuc[ikinciNumara - 1].BaslamaMs);
            Assert.Equal<int?>(2, sonuc[ikinciNumara - 1].SonIsciNumarasi);
        }

        [Fact]
        public void Oncelik_DosyadanGelenRolDegeriniKullanmali()
        {
            TalepSecici secici = Secici(ZamanlamaPolitikasi.ONCELIK, 9);
            Assert.Equal(9L, secici.EtkinOnceligiHesapla(TalepOlustur(1, 0, 1), 0));
        }

        [Fact]
        public void Rr_BuAsamadaAcikHataVermeli()
        {
            Assert.Throws<NotSupportedException>(() => Secici(ZamanlamaPolitikasi.RR));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void GecersizYaslanma_Reddedilmeli(int yaslanmaMs)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TalepSecici(
                ZamanlamaPolitikasi.ONCELIK, yaslanmaMs, Array.Empty<Kullanici>(), new Dictionary<string, Rol>()));
        }

        // Rol değerleri üretim koduna sabitlenmeden test girdisinden sağlanır.
        private static TalepSecici Secici(ZamanlamaPolitikasi politika, int ogrenciOnceligi = 1)
        {
            Kullanici[] kullanicilar =
            {
                new Kullanici { Id = "ogrenci", RolAdi = "OGRENCI" },
                new Kullanici { Id = "teknisyen", RolAdi = "TEKNISYEN" }
            };
            Dictionary<string, Rol> roller = new Dictionary<string, Rol>
            {
                ["OGRENCI"] = new Rol { Ad = "OGRENCI", Oncelik = ogrenciOnceligi, Kota = 2 },
                ["TEKNISYEN"] = new Rol { Ad = "TEKNISYEN", Oncelik = 3, Kota = 6 }
            };
            return new TalepSecici(politika, 50, kullanicilar, roller);
        }

        private static Talep TalepOlustur(int numara, long varisMs, int islemMs, string kullanici = "ogrenci")
        {
            return new Talep
            {
                Numara = numara,
                VarisMs = varisMs,
                IslemMs = islemMs,
                Tur = TalepTuru.REZERVASYON,
                KullaniciId = kullanici,
                SlotIstekleri = new SlotIstegi[] { new SlotIstegi { KaynakId = "LAB-1", SlotNumarasi = 1 } }
            };
        }
    }
}
