using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using KayitHaftasi.Core.DosyaIslemleri;
using KayitHaftasi.Core.Modeller;
using Xunit;

namespace KayitHaftasi.Tests
{
    public class TalepDosyasiOkuyucuTestleri
    {
        // K1'e aykýrý zaman deðerlerinin reddedildiðini kontrol eder.
        [Theory]
        [InlineData(-1, 10)]
        [InlineData(0, 0)]
        [InlineData(0, -1)]
        public void GecersizZamanDegerleri_HataVermeli(
            long varisMs,
            int islemMs)
        {
            string dosyaYolu = Path.GetTempFileName();

            try
            {
                // Her test için verilen zamanlarla bir talep hazýrlar.
                string talepSatiri = JsonSerializer.Serialize(new
                {
                    varis_ms = varisMs,
                    islem_ms = islemMs,
                    tur = "rezervasyon",
                    kullanici = "u1",
                    kaynak = "LAB-1",
                    slot = 1
                });

                File.WriteAllText(dosyaYolu, talepSatiri);

                // Geçersiz zaman deðerlerinde JSON hatasý beklenir.
                Assert.Throws<JsonException>(() =>
                {
                    TalepDosyasiOkuyucu.Oku(dosyaYolu);
                });
            }
            finally
            {
                // Testin sonucundan baðýmsýz olarak geçici dosyayý temizler.
                File.Delete(dosyaYolu);
            }
        }

        // K1'in izin verdiði en küçük zaman deðerlerinin doðru okunduðunu kontrol eder.
        [Fact]
        public void GecerliSinirDegerleri_TalepDogruOkunmali()
        {
            string dosyaYolu = Path.GetTempFileName();

            try
            {
                string talepSatiri = JsonSerializer.Serialize(new
                {
                    varis_ms = 0,
                    islem_ms = 1,
                    tur = "rezervasyon",
                    kullanici = "u1",
                    kaynak = "LAB-1",
                    slot = 1
                });

                File.WriteAllText(dosyaYolu, talepSatiri);

                IReadOnlyList<Talep> talepler =
                    TalepDosyasiOkuyucu.Oku(dosyaYolu);

                // Tek satýrdan oluþan dosyada tam bir talep bulunmalýdýr.
                Talep talep = Assert.Single(talepler);

                Assert.Equal(1, talep.Numara);
                Assert.Equal(0L, talep.VarisMs);
                Assert.Equal(1, talep.IslemMs);
                Assert.Equal(TalepTuru.REZERVASYON, talep.Tur);
                Assert.Equal("u1", talep.KullaniciId);

                // Hedef kaynaðýn ve slotun doðru okunduðunu kontrol eder.
                SlotIstegi slotIstegi = Assert.Single(talep.SlotIstekleri);

                Assert.Equal("LAB-1", slotIstegi.KaynakId);
                Assert.Equal(1, slotIstegi.SlotNumarasi);
            }
            finally
            {
                File.Delete(dosyaYolu);
            }
        }

        // Üç talep türünü, paket kalemlerini ve dosya sýrasýnýn korunmasýný doðrular.
        [Fact]
        public void KarisikVarisliTalepler_DosyaSirasiylaOkunmali()
        {
            string dosyaYolu = Path.GetTempFileName();

            try
            {
                string[] satirlar =
                {
            """
            {"varis_ms":20,"islem_ms":10,"tur":"rezervasyon","kullanici":"u1","kaynak":"LAB-1","slot":1}
            """,
            """
            {"varis_ms":0,"islem_ms":20,"tur":"paket","kullanici":"u2","kalemler":[{"kaynak":"LAB-1","slot":2},{"kaynak":"ODA-1","slot":1}]}
            """,
            """
            {"varis_ms":10,"islem_ms":5,"tur":"iptal","kullanici":"u1","kaynak":"LAB-1","slot":1}
            """
        };

                File.WriteAllLines(dosyaYolu, satirlar);

                IReadOnlyList<Talep> talepler =
                    TalepDosyasiOkuyucu.Oku(dosyaYolu);

                Assert.Equal(3, talepler.Count);

                // Numaralandýrma, varýþ zamanýndan baðýmsýz olarak satýr sýrasýný izler.
                Assert.Equal(1, talepler[0].Numara);
                Assert.Equal(20L, talepler[0].VarisMs);
                Assert.Equal(TalepTuru.REZERVASYON, talepler[0].Tur);

                Talep paket = talepler[1];

                Assert.Equal(2, paket.Numara);
                Assert.Equal(0L, paket.VarisMs);
                Assert.Equal(20, paket.IslemMs);
                Assert.Equal(TalepTuru.PAKET, paket.Tur);
                Assert.Equal("u2", paket.KullaniciId);

                // Paketin iki ayrý kaynak için istediði slotlarý doðrular.
                Assert.Equal(2, paket.SlotIstekleri.Count);
                Assert.Equal("LAB-1", paket.SlotIstekleri[0].KaynakId);
                Assert.Equal(2, paket.SlotIstekleri[0].SlotNumarasi);
                Assert.Equal("ODA-1", paket.SlotIstekleri[1].KaynakId);
                Assert.Equal(1, paket.SlotIstekleri[1].SlotNumarasi);

                Talep iptal = talepler[2];

                Assert.Equal(3, iptal.Numara);
                Assert.Equal(10L, iptal.VarisMs);
                Assert.Equal(5, iptal.IslemMs);
                Assert.Equal(TalepTuru.IPTAL, iptal.Tur);
                Assert.Equal("u1", iptal.KullaniciId);

                SlotIstegi iptalSlotu = Assert.Single(iptal.SlotIstekleri);

                Assert.Equal("LAB-1", iptalSlotu.KaynakId);
                Assert.Equal(1, iptalSlotu.SlotNumarasi);
            }
            finally
            {
                File.Delete(dosyaYolu);
            }
        }
    }
}