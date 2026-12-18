using System.Text.Json;
using KayitHaftasi.Core.DosyaIslemleri;
using KayitHaftasi.Core.Modeller;
using KayitHaftasi.Core.Rezervasyon;
using KayitHaftasi.Core.Simulasyon;
using Xunit;

namespace KayitHaftasi.Tests
{
    public class GunAltiRezervasyonTestleri
    {
        [Fact]
        public void KotaDoluncaRet_IptalEdinceTekrarKabul()
        {
            RezervasyonDefteri defter = new RezervasyonDefteri(Baslangic());
            Assert.Null(defter.Uygula(Istek(1, "u1", TalepTuru.REZERVASYON, 1)));
            Assert.Null(defter.Uygula(Istek(2, "u1", TalepTuru.REZERVASYON, 2)));
            Assert.Equal(HataKodu.KOTA_DOLU, defter.Uygula(Istek(3, "u1", TalepTuru.REZERVASYON, 3)));
            Assert.Null(defter.Uygula(Istek(4, "u1", TalepTuru.IPTAL, 1)));
            Assert.Null(defter.Uygula(Istek(5, "u1", TalepTuru.REZERVASYON, 3)));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(5)]
        public void SlotSiniri_Bulunamadi(int slot)
        {
            RezervasyonDefteri defter = new RezervasyonDefteri(Baslangic());
            Assert.Equal(HataKodu.BULUNAMADI, defter.Uygula(Istek(1, "u1", TalepTuru.REZERVASYON, slot)));
        }

        [Theory]
        [InlineData("u1")]
        [InlineData("u2")]
        public void DoluSlot_KendiSahibiDahilReddedilir(string kullanici)
        {
            RezervasyonDefteri defter = new RezervasyonDefteri(Baslangic());
            Assert.Null(defter.Uygula(Istek(1, "u1", TalepTuru.REZERVASYON, 1)));
            Assert.Equal(HataKodu.SLOT_DOLU, defter.Uygula(Istek(2, kullanici, TalepTuru.REZERVASYON, 1)));
        }

        [Fact]
        public void Iptal_BosVeyaBaskasininSlotunuDegistirmez()
        {
            RezervasyonDefteri defter = new RezervasyonDefteri(Baslangic());
            Assert.Equal(HataKodu.SAHIP_DEGIL, defter.Uygula(Istek(1, "u1", TalepTuru.IPTAL, 1)));
            Assert.Null(defter.Uygula(Istek(2, "u1", TalepTuru.REZERVASYON, 1)));
            Assert.Equal(HataKodu.SAHIP_DEGIL, defter.Uygula(Istek(3, "u2", TalepTuru.IPTAL, 1)));
            Assert.Null(defter.Uygula(Istek(4, "u1", TalepTuru.IPTAL, 1)));
            Assert.Equal(HataKodu.SAHIP_DEGIL, defter.Uygula(Istek(5, "u1", TalepTuru.IPTAL, 1)));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(4)]
        public void PaketBoyutu_KullaniciAramasindanOnce(int adet)
        {
            RezervasyonDefteri defter = new RezervasyonDefteri(Baslangic());
            Assert.Equal(HataKodu.GECERSIZ_PAKET, defter.Uygula(Istek(1, "yok", TalepTuru.PAKET,
                Enumerable.Range(1, adet).ToArray())));
        }

        [Fact]
        public void TekrarliPaket_KullaniciAramasindanOnceReddedilir()
        {
            RezervasyonDefteri defter = new RezervasyonDefteri(Baslangic());
            Assert.Equal(HataKodu.GECERSIZ_PAKET, defter.Uygula(Istek(1, "yok", TalepTuru.PAKET, 1, 1)));
        }

        [Theory]
        [InlineData(2)]
        [InlineData(3)]
        public void GecerliPaket_TumSlotlarAlinir(int adet)
        {
            RezervasyonDefteri defter = new RezervasyonDefteri(Baslangic());
            Assert.Null(defter.Uygula(Istek(1, "u3", TalepTuru.PAKET, Enumerable.Range(1, adet).ToArray())));
            for (int slot = 1; slot <= adet; slot++)
            {
                Assert.Null(defter.Uygula(Istek(slot + 1, "u3", TalepTuru.IPTAL, slot)));
            }
        }

        [Fact]
        public void AyniSlotNumarasi_FarkliKaynaklardaGecerliPaket()
        {
            RezervasyonDefteri defter = new RezervasyonDefteri(Baslangic());
            Assert.Null(defter.Uygula(TalepOlustur(1, 0, 1, "u1", TalepTuru.PAKET,
                Slot("LAB-1", 1), Slot("ODA-1", 1))));
        }

        [Theory]
        [InlineData(0, HataKodu.BULUNAMADI)]
        [InlineData(2, HataKodu.SLOT_DOLU)]
        [InlineData(3, HataKodu.KOTA_DOLU)]
        public void BasarisizPaket_HicbirSlotuVeyaKotayiDegistirmez(int ikinciSlot, HataKodu beklenen)
        {
            RezervasyonDefteri defter = new RezervasyonDefteri(Baslangic());
            Assert.Null(defter.Uygula(Istek(1, "u1", TalepTuru.REZERVASYON, 2)));
            Assert.Equal(beklenen, defter.Uygula(Istek(2, "u1", TalepTuru.PAKET, 1, ikinciSlot)));
            // İlk hedef boş kalmalı ve kota tüketilmemeli.
            Assert.Null(defter.Uygula(Istek(3, "u1", TalepTuru.REZERVASYON, 1)));
        }

        [Fact]
        public void HataOnceligi_BulunamadiDoluluktan_DolulukKotadanOnce()
        {
            RezervasyonDefteri defter = new RezervasyonDefteri(Baslangic());
            Assert.Null(defter.Uygula(Istek(1, "u1", TalepTuru.PAKET, 1, 2)));
            Assert.Equal(HataKodu.BULUNAMADI, defter.Uygula(Istek(2, "u1", TalepTuru.PAKET, 1, 9)));
            Assert.Equal(HataKodu.SLOT_DOLU, defter.Uygula(Istek(3, "u1", TalepTuru.PAKET, 1, 3)));
            Assert.Equal(HataKodu.SLOT_DOLU, defter.Uygula(Istek(4, "u1", TalepTuru.REZERVASYON, 1)));
            Assert.Equal(HataKodu.BULUNAMADI, defter.Uygula(Istek(5, "yok", TalepTuru.REZERVASYON, 1)));
            Assert.Equal(HataKodu.BULUNAMADI, defter.Uygula(Istek(6, "yok", TalepTuru.IPTAL, 1)));
            Assert.Equal(HataKodu.BULUNAMADI, defter.Uygula(TalepOlustur(7, 0, 1, "u1",
                TalepTuru.REZERVASYON, Slot("YOK", 1))));
        }

        [Theory]
        [InlineData(ZamanlamaPolitikasi.FCFS)]
        [InlineData(ZamanlamaPolitikasi.RR)]
        public void EtkiBaslangictaDegilBitiste_UzunIsSlotuOncedenTutmaz(ZamanlamaPolitikasi politika)
        {
            SimulasyonSonucu sonuc = RezervasyonSimulasyonu.Calistir(Baslangic(politika), new Talep[]
            {
                TalepOlustur(1, 0, 50, "u1", TalepTuru.REZERVASYON, Slot("LAB-1", 1)),
                TalepOlustur(2, 1, 1, "u2", TalepTuru.REZERVASYON, Slot("LAB-1", 1))
            });
            Assert.Equal(HataKodu.SLOT_DOLU, sonuc.TalepSonuclari[0].Kod);
            Assert.Equal(TalepSonucDurumu.TAMAM, sonuc.TalepSonuclari[1].Durum);
            Assert.Equal(1, sonuc.Ozet.KabulSayisi);
            Assert.Equal(1, sonuc.Ozet.RetSayisi);
        }

        [Fact]
        public void EsitBitis_IsciSirasindanBagimsizTalepNumarasinaGore()
        {
            // Talep 2 işçi 1'de önce başlar; ikisi de 10'da biter, talep 1 kazanır.
            SimulasyonSonucu sonuc = RezervasyonSimulasyonu.Calistir(Baslangic(), new Talep[]
            {
                TalepOlustur(2, 0, 10, "u2", TalepTuru.REZERVASYON, Slot("LAB-1", 1)),
                TalepOlustur(1, 5, 5, "u1", TalepTuru.REZERVASYON, Slot("LAB-1", 1))
            });
            Assert.Equal(2, sonuc.TalepSonuclari[0].Isci);
            Assert.Equal(TalepSonucDurumu.TAMAM, sonuc.TalepSonuclari[0].Durum);
            Assert.Equal(HataKodu.SLOT_DOLU, sonuc.TalepSonuclari[1].Kod);
        }

        [Fact]
        public void RrAraParca_IptaliErkenUygulamaz()
        {
            SimulasyonSonucu sonuc = RezervasyonSimulasyonu.Calistir(Baslangic(ZamanlamaPolitikasi.RR), new Talep[]
            {
                TalepOlustur(1, 0, 1, "u1", TalepTuru.REZERVASYON, Slot("LAB-1", 1)),
                TalepOlustur(2, 2, 50, "u1", TalepTuru.IPTAL, Slot("LAB-1", 1)),
                TalepOlustur(3, 30, 1, "u2", TalepTuru.REZERVASYON, Slot("LAB-1", 1))
            });
            Assert.Equal(TalepSonucDurumu.TAMAM, sonuc.TalepSonuclari[1].Durum);
            Assert.Equal(HataKodu.SLOT_DOLU, sonuc.TalepSonuclari[2].Kod);
        }

        [Theory]
        [InlineData(ZamanlamaPolitikasi.FCFS, 195L, HataKodu.SLOT_DOLU, null, HataKodu.SLOT_DOLU, null)]
        [InlineData(ZamanlamaPolitikasi.SJF, 140L, HataKodu.SLOT_DOLU, HataKodu.SLOT_DOLU, null, HataKodu.KOTA_DOLU)]
        [InlineData(ZamanlamaPolitikasi.ONCELIK, 210L, HataKodu.SLOT_DOLU, null, HataKodu.SLOT_DOLU, null)]
        [InlineData(ZamanlamaPolitikasi.RR, 225L, null, HataKodu.SLOT_DOLU, null, HataKodu.KOTA_DOLU)]
        public void YonergeOrnegi_DortPolitikaKararlari(ZamanlamaPolitikasi politika, long bekleme,
            HataKodu? birinci, HataKodu? ucuncu, HataKodu? dorduncu, HataKodu? besinci)
        {
            SimulasyonSonucu sonuc = RezervasyonSimulasyonu.Calistir(Baslangic(politika, 2), YonergeTalepleri());
            Assert.Equal(bekleme, sonuc.Ozet.ToplamBeklemeMs);
            Assert.Equal(birinci, sonuc.TalepSonuclari[0].Kod);
            Assert.Equal(ucuncu, sonuc.TalepSonuclari[2].Kod);
            Assert.Equal(dorduncu, sonuc.TalepSonuclari[3].Kod);
            Assert.Equal(besinci, sonuc.TalepSonuclari[4].Kod);
            Assert.Equal(8, sonuc.Ozet.KabulSayisi + sonuc.Ozet.RetSayisi);
            if (politika == ZamanlamaPolitikasi.RR)
            {
                Assert.Equal(5, sonuc.Ozet.KabulSayisi);
                Assert.Equal(3, sonuc.Ozet.RetSayisi);
                Assert.Equal(105L, sonuc.Ozet.ToplamSureMs);
                Assert.Equal(55L, sonuc.Ozet.EnUzunBeklemeMs);
                Assert.Equal(9, sonuc.Ozet.BaglamDegisimiSayisi);
                Assert.Equal(new HataKodu?[] { null, null, HataKodu.SLOT_DOLU, null,
                    HataKodu.KOTA_DOLU, HataKodu.KOTA_DOLU, null, null }, sonuc.TalepSonuclari.Select(talep => talep.Kod));
            }
        }

        [Fact]
        public void TekrarCalistirma_DurumSizdirmaz_JsonlSozlesmesineUyar()
        {
            BaslangicVerisi baslangic = Baslangic(ZamanlamaPolitikasi.RR);
            Talep[] talepler = YonergeTalepleri();
            string[] ciktilar = new string[2];
            for (int tekrar = 0; tekrar < 2; tekrar++)
            {
                using StringWriter yazici = new StringWriter();
                SimulasyonSonucuYazici.Yaz(yazici, RezervasyonSimulasyonu.Calistir(baslangic, talepler));
                ciktilar[tekrar] = yazici.ToString();
            }
            Assert.Equal(ciktilar[0], ciktilar[1]);
            string[] satirlar = ciktilar[0].Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
            Assert.Equal(9, satirlar.Length);
            for (int indeks = 0; indeks < 8; indeks++)
            {
                using JsonDocument belge = JsonDocument.Parse(satirlar[indeks]);
                JsonElement kok = belge.RootElement;
                Assert.Equal(indeks + 1, kok.GetProperty("no").GetInt32());
                Assert.True(kok.GetProperty("isci").GetInt32() > 0);
                Assert.True(kok.GetProperty("baslama_ms").GetInt64() >= 0);
                Assert.True(kok.GetProperty("bitis_ms").GetInt64() >= 0);
                Assert.True(kok.GetProperty("bekleme_ms").GetInt64() >= 0);
                Assert.Equal(kok.GetProperty("durum").GetString() == "RED", kok.TryGetProperty("kod", out _));
            }
            using JsonDocument ozet = JsonDocument.Parse(satirlar[8]);
            Assert.Equal(225L, ozet.RootElement.GetProperty("ozet").GetProperty("toplam_bekleme_ms").GetInt64());
        }

        [Fact]
        public void BosGirdi_YalnizcaSifirOzetUretir()
        {
            SimulasyonSonucu sonuc = RezervasyonSimulasyonu.Calistir(Baslangic(), Array.Empty<Talep>());
            Assert.Empty(sonuc.TalepSonuclari);
            Assert.Equal(0, sonuc.Ozet.KabulSayisi);
            Assert.Equal(0, sonuc.Ozet.RetSayisi);
            using StringWriter yazici = new StringWriter();
            SimulasyonSonucuYazici.Yaz(yazici, sonuc);
            using JsonDocument belge = JsonDocument.Parse(yazici.ToString());
            Assert.All(belge.RootElement.GetProperty("ozet").EnumerateObject(), alan => Assert.Equal(0L, alan.Value.GetInt64()));
        }

        private static SlotIstegi Slot(string kaynak, int numara) => new SlotIstegi { KaynakId = kaynak, SlotNumarasi = numara };

        private static Talep Istek(int numara, string kullanici, TalepTuru tur, params int[] slotlar) =>
            TalepOlustur(numara, 0, 1, kullanici, tur, slotlar.Select(slot => Slot("LAB-1", slot)).ToArray());

        private static Talep TalepOlustur(int numara, long varis, int sure, string kullanici, TalepTuru tur, params SlotIstegi[] slotlar) =>
            new Talep { Numara = numara, VarisMs = varis, IslemMs = sure, KullaniciId = kullanici, Tur = tur, SlotIstekleri = slotlar };

        private static Talep[] YonergeTalepleri() => new Talep[]
        {
            TalepOlustur(1, 0, 50, "u1", TalepTuru.REZERVASYON, Slot("ODA-1", 1)),
            TalepOlustur(2, 0, 20, "u2", TalepTuru.REZERVASYON, Slot("ODA-1", 1)),
            TalepOlustur(3, 10, 30, "u3", TalepTuru.PAKET, Slot("ODA-1", 2), Slot("LAB-1", 1)),
            TalepOlustur(4, 15, 10, "u2", TalepTuru.REZERVASYON, Slot("LAB-1", 1)),
            TalepOlustur(5, 30, 10, "u2", TalepTuru.REZERVASYON, Slot("GPU-1", 1)),
            TalepOlustur(6, 35, 10, "u2", TalepTuru.REZERVASYON, Slot("GPU-1", 2)),
            TalepOlustur(7, 40, 10, "u2", TalepTuru.IPTAL, Slot("ODA-1", 1)),
            TalepOlustur(8, 45, 20, "u4", TalepTuru.REZERVASYON, Slot("LAB-1", 2))
        };

        private static BaslangicVerisi Baslangic(ZamanlamaPolitikasi politika = ZamanlamaPolitikasi.FCFS, int labSlotSayisi = 4) => new BaslangicVerisi
        {
            Parametreler = new CalismaParametreleri { Politika = politika, IsciSayisi = 2, KuantumMs = 20, BaglamMs = 5, YaslanmaMs = 50 },
            Roller = new Dictionary<string, Rol>
            {
                ["OGRENCI"] = new Rol { Ad = "OGRENCI", Oncelik = 1, Kota = 2 },
                ["ARASTIRMACI"] = new Rol { Ad = "ARASTIRMACI", Oncelik = 2, Kota = 4 },
                ["TEKNISYEN"] = new Rol { Ad = "TEKNISYEN", Oncelik = 3, Kota = 6 }
            },
            Kullanicilar = new Kullanici[] { new Kullanici { Id = "u1", RolAdi = "OGRENCI" },
                new Kullanici { Id = "u2", RolAdi = "OGRENCI" }, new Kullanici { Id = "u3", RolAdi = "ARASTIRMACI" },
                new Kullanici { Id = "u4", RolAdi = "TEKNISYEN" } },
            Kaynaklar = new Kaynak[] { new Kaynak { Id = "LAB-1", SlotSayisi = labSlotSayisi },
                new Kaynak { Id = "ODA-1", SlotSayisi = 4 }, new Kaynak { Id = "GPU-1", SlotSayisi = 3 } }
        };
    }
}
