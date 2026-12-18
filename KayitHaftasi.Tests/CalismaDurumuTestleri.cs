using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System;
using KayitHaftasi.Core.Modeller;
using Xunit;

namespace KayitHaftasi.Tests
{
    public class CalismaDurumuTestleri
    {
        // Yeni çalışma durumunda kalan süre, talebin işlem süresine eşit olmalıdır.
        [Fact]
        public void YeniTalepDurumu_BaslangicDegerleriDogruOlmali()
        {
            Talep talep = new Talep
            {
                Numara = 1,
                VarisMs = 0,
                IslemMs = 50,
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

            TalepCalismaDurumu durum = new TalepCalismaDurumu(talep);

            Assert.Same(talep, durum.Talep);
            Assert.Equal(50L, durum.KalanIslemMs);
            Assert.Null(durum.BaslamaMs);
            Assert.Null(durum.BitisMs);
            Assert.Null(durum.SonIsciNumarasi);
        }

        // Yeni oluşturulan işçi boşta olmalıdır.
        [Fact]
        public void YeniIsci_BostaOlmali()
        {
            IsciDurumu isci = new IsciDurumu(1);

            Assert.Equal(1, isci.IsciNumarasi);
            Assert.Null(isci.AktifTalep);
            Assert.Null(isci.SonTalepNumarasi);
            Assert.Null(isci.ParcaBaslamaMs);
            Assert.Null(isci.ParcaBitisMs);
            Assert.Equal(0L, isci.ParcaIslemMs);
        }

        // İşçi numarasının 1'den küçük olmasını engeller.
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void GecersizIsciNumarasi_HataVermeli(int isciNumarasi)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                new IsciDurumu(isciNumarasi);
            });
        }

        // Talep nesnesi verilmeden çalışma durumu oluşturulmasını engeller.
        [Fact]
        public void NullTalep_HataVermeli()
        {
            Assert.Throws<ArgumentNullException>(() =>
            {
                new TalepCalismaDurumu(null!);
            });
        }
    }
}
