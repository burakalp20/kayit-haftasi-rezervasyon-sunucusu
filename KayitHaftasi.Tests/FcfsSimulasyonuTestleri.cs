using System.Collections.Generic;
using KayitHaftasi.Core.Modeller;
using KayitHaftasi.Core.Simulasyon;
using Xunit;

namespace KayitHaftasi.Tests
{
    public class FcfsSimulasyonuTestleri
    {
        // Tek işçide taleplerin sırayla çalışmasını ve boşta geçen zamanı doğrular.
        [Fact]
        public void TekIsci_TalepleriGelisSirasiylaCalistirmali()
        {
            Talep[] talepler =
            {
                TalepOlustur(1, 5, 10),
                TalepOlustur(2, 5, 4),
                TalepOlustur(3, 30, 2)
            };

            IReadOnlyList<TalepCalismaDurumu> sonuclar =
                FcfsSimulasyonu.Calistir(talepler, 1);

            Assert.Equal(3, sonuclar.Count);

            Assert.Equal(1, sonuclar[0].Talep.Numara);
            Assert.Equal<long?>(5L, sonuclar[0].BaslamaMs);
            Assert.Equal<long?>(15L, sonuclar[0].BitisMs);

            Assert.Equal(2, sonuclar[1].Talep.Numara);
            Assert.Equal<long?>(15L, sonuclar[1].BaslamaMs);
            Assert.Equal<long?>(19L, sonuclar[1].BitisMs);

            Assert.Equal(3, sonuclar[2].Talep.Numara);
            Assert.Equal<long?>(30L, sonuclar[2].BaslamaMs);
            Assert.Equal<long?>(32L, sonuclar[2].BitisMs);

            foreach (TalepCalismaDurumu sonuc in sonuclar)
            {
                Assert.Equal(0L, sonuc.KalanIslemMs);
                Assert.Equal<int?>(1, sonuc.SonIsciNumarasi);
            }
        }

        // Talep bulunmayan dosyanın boş sonuçla tamamlanmasını doğrular.
        [Fact]
        public void BosTalepListesi_BosSonucVermeli()
        {
            Talep[] talepler = new Talep[0];

            IReadOnlyList<TalepCalismaDurumu> sonuclar =
                FcfsSimulasyonu.Calistir(talepler, 1);

            Assert.Empty(sonuclar);
        }

        // Test senaryoları için farklı zamanlarda gelen talepler oluşturur.
        private static Talep TalepOlustur(
            int numara,
            long varisMs,
            int islemMs)
        {
            return new Talep
            {
                Numara = numara,
                VarisMs = varisMs,
                IslemMs = islemMs,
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
    }
}
