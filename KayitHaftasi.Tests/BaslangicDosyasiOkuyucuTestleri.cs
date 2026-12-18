using System.IO;
using System.Text.Json;
using KayitHaftasi.Core.DosyaIslemleri;
using Xunit;
using KayitHaftasi.Core.Modeller;

namespace KayitHaftasi.Tests
{
    public class BaslangicDosyasiOkuyucuTestleri
    {
        // Her senaryoda yalnızca bir çalışma parametresini geçersiz yapar.
        [Theory]
        [InlineData(0, 20, 5, 50)]
        [InlineData(2, 0, 5, 50)]
        [InlineData(2, 20, -1, 50)]
        [InlineData(2, 20, 5, 0)]
        public void GecersizCalismaParametreleri_HataVermeli(
            int isciSayisi,
            int kuantumMs,
            int baglamMs,
            int yaslanmaMs)
        {
            string dosyaYolu = Path.GetTempFileName();

            try
            {
                // Boş diziler ve sözlük, zamanlama ayarlarını tek başına sınamayı sağlar.
                string jsonMetni = JsonSerializer.Serialize(new
                {
                    politika = "RR",
                    isci_sayisi = isciSayisi,
                    kuantum_ms = kuantumMs,
                    baglam_ms = baglamMs,
                    yaslanma_ms = yaslanmaMs,
                    roller = new { },
                    kaynaklar = new object[0],
                    kullanicilar = new object[0]
                });

                File.WriteAllText(dosyaYolu, jsonMetni);

                Assert.Throws<JsonException>(() =>
                {
                    BaslangicDosyasiOkuyucu.Oku(dosyaYolu);
                });
            }
            finally
            {
                // Test tamamlandığında geçici dosyayı temizler.
                File.Delete(dosyaYolu);
            }
        }

        // K1'in izin verdiği en küçük çalışma ayarlarının doğru okunduğunu kontrol eder.
        [Fact]
        public void GecerliSinirDegerleri_AyarlarDogruOkunmali()
        {
            string dosyaYolu = Path.GetTempFileName();

            try
            {
                string jsonMetni = JsonSerializer.Serialize(new
                {
                    politika = "RR",
                    isci_sayisi = 1,
                    kuantum_ms = 1,
                    baglam_ms = 0,
                    yaslanma_ms = 1,
                    roller = new { },
                    kaynaklar = new object[0],
                    kullanicilar = new object[0]
                });

                File.WriteAllText(dosyaYolu, jsonMetni);

                BaslangicVerisi baslangicVerisi =
                    BaslangicDosyasiOkuyucu.Oku(dosyaYolu);

                CalismaParametreleri parametreler = baslangicVerisi.Parametreler;

                Assert.Equal(ZamanlamaPolitikasi.RR, parametreler.Politika);
                Assert.Equal(1, parametreler.IsciSayisi);
                Assert.Equal(1, parametreler.KuantumMs);
                Assert.Equal(0, parametreler.BaglamMs);
                Assert.Equal(1, parametreler.YaslanmaMs);
            }
            finally
            {
                // Testin sonucundan bağımsız olarak geçici dosyayı temizler.
                File.Delete(dosyaYolu);
            }
        }
    }
}