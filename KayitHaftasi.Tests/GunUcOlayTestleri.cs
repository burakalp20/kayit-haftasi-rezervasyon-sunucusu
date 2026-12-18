using KayitHaftasi.Core.Modeller;
using KayitHaftasi.Core.Simulasyon;
using Xunit;

namespace KayitHaftasi.Tests
{
    // Olay döngüsünün çok işçili ve eşzamanlı durumlarını sınar.
    public class GunUcOlayTestleri
    {
        [Fact]
        public void EszamanliBitisVeGelis_BekleyenTalepOnceAtanmali()
        {
            Talep[] talepler = { TalepOlustur(1, 0, 10), TalepOlustur(2, 0, 10),
                TalepOlustur(3, 5, 4), TalepOlustur(4, 10, 2) };
            IReadOnlyList<TalepCalismaDurumu> sonuclar = FcfsSimulasyonu.Calistir(talepler, 2);

            Assert.Equal(4, sonuclar.Count);
            Assert.Equal<long?>(10, sonuclar[0].BitisMs);
            Assert.Equal<long?>(10, sonuclar[1].BitisMs);
            Assert.Equal<long?>(10, sonuclar[2].BaslamaMs);
            Assert.Equal<long?>(14, sonuclar[2].BitisMs);
            Assert.Equal<int?>(1, sonuclar[2].SonIsciNumarasi);
            Assert.Equal<long?>(10, sonuclar[3].BaslamaMs);
            Assert.Equal<long?>(12, sonuclar[3].BitisMs);
            Assert.Equal<int?>(2, sonuclar[3].SonIsciNumarasi);
        }

        [Fact]
        public void AyniAndaBitenler_IsciSirasindanBagimsizNumaraylaDonmeli()
        {
            Talep[] talepler = { TalepOlustur(1, 5, 5), TalepOlustur(2, 0, 10) };
            SimulasyonDurumu durum = new SimulasyonDurumu(talepler, 2);
            durum.GelenTalepleriKuyrugaEkle();
            durum.BosIscilereFcfsAtamasiYap();
            durum.SaatMs = 5;
            durum.GelenTalepleriKuyrugaEkle();
            durum.BosIscilereFcfsAtamasiYap();
            durum.SaatMs = 10;

            IReadOnlyList<TalepCalismaDurumu> bitenler = durum.BitenFcfsTalepleriniIsle();
            Assert.Equal(new int[] { 1, 2 }, bitenler.Select(durum => durum.Talep.Numara));
            Assert.All(durum.Isciler, isci => Assert.Null(isci.AktifTalep));
        }

        [Fact]
        public void TekrarCalistirma_AyniSonucuUretmeli()
        {
            Talep[] talepler = { TalepOlustur(1, 20, 3), TalepOlustur(2, 0, 8),
                TalepOlustur(3, 0, 2) };
            IReadOnlyList<TalepCalismaDurumu> ilk = FcfsSimulasyonu.Calistir(talepler, 2);
            IReadOnlyList<TalepCalismaDurumu> ikinci = FcfsSimulasyonu.Calistir(talepler, 2);
            Assert.Equal(new int[] { 1, 2, 3 }, ilk.Select(durum => durum.Talep.Numara));
            for (int indeks = 0; indeks < ilk.Count; indeks++)
            {
                Assert.Equal(ilk[indeks].BaslamaMs, ikinci[indeks].BaslamaMs);
                Assert.Equal(ilk[indeks].BitisMs, ikinci[indeks].BitisMs);
                Assert.Equal(ilk[indeks].SonIsciNumarasi, ikinci[indeks].SonIsciNumarasi);
                Assert.NotSame(ilk[indeks], ikinci[indeks]);
            }
        }

        [Fact]
        public void UzunBosluk_SaatDogrudanGelisAninaAtlamali()
        {
            Talep[] talepler = { TalepOlustur(1, 5000000000L, 1) };
            TalepCalismaDurumu sonuc = Assert.Single(FcfsSimulasyonu.Calistir(talepler, 2));
            Assert.Equal<long?>(5000000000L, sonuc.BaslamaMs);
            Assert.Equal<long?>(5000000001L, sonuc.BitisMs);
        }

        [Fact]
        public void BitisTasmasi_KuyruktakiTalebiKaybetmemeli()
        {
            SimulasyonDurumu durum = new SimulasyonDurumu(
                new Talep[] { TalepOlustur(1, long.MaxValue, 1) }, 1);
            durum.SaatMs = long.MaxValue;
            durum.GelenTalepleriKuyrugaEkle();
            Assert.Throws<OverflowException>(() => durum.BosIscilereFcfsAtamasiYap());
            Assert.Single(durum.HazirKuyruk);
            Assert.Null(durum.Isciler[0].AktifTalep);
        }

        // Yalnızca zamanlama için gerekli örnek talebi oluşturur.
        private static Talep TalepOlustur(int numara, long varisMs, int islemMs)
        {
            return new Talep { Numara = numara, VarisMs = varisMs, IslemMs = islemMs,
                Tur = TalepTuru.REZERVASYON, KullaniciId = "u1",
                SlotIstekleri = new SlotIstegi[] { new SlotIstegi { KaynakId = "LAB-1", SlotNumarasi = 1 } } };
        }
    }
}
