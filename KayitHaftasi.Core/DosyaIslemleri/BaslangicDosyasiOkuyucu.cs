using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Text.Json;
using KayitHaftasi.Core.Modeller;

namespace KayitHaftasi.Core.DosyaIslemleri
{
    // Başlangıç JSON dosyasındaki çalışma ayarlarını okur.
    public static class BaslangicDosyasiOkuyucu
    {
        // Başlangıç dosyasındaki işçi sayısını okur.
        public static int IsciSayisiniOku(string dosyaYolu)
        {
            string jsonMetni = File.ReadAllText(dosyaYolu);
            using JsonDocument belge = JsonDocument.Parse(jsonMetni);

            int isciSayisi = belge.RootElement.GetProperty("isci_sayisi").GetInt32();

            return isciSayisi;
        }

        // Başlangıç dosyasındaki zamanlama politikasını ve çalışma ayarlarını okur.
        private static CalismaParametreleri CalismaParametreleriniOku(JsonElement kok)
        {

            string politikaMetni = kok.GetProperty("politika").GetString()
                ?? throw new JsonException("Politika alanı boş olamaz.");
            // Enum.Parse sayısal metinleri de kabul eder; dosyada yalnız yönergedeki adlar geçerlidir.
            ZamanlamaPolitikasi politika = politikaMetni switch
            {
                "FCFS" => ZamanlamaPolitikasi.FCFS,
                "SJF" => ZamanlamaPolitikasi.SJF,
                "ONCELIK" => ZamanlamaPolitikasi.ONCELIK,
                "RR" => ZamanlamaPolitikasi.RR,
                _ => throw new JsonException("politika alanı FCFS, SJF, ONCELIK veya RR olmalıdır.")
            };

            int isciSayisi = kok.GetProperty("isci_sayisi").GetInt32();
            int kuantumMs = kok.GetProperty("kuantum_ms").GetInt32();
            int baglamMs = kok.GetProperty("baglam_ms").GetInt32();
            int yaslanmaMs = kok.GetProperty("yaslanma_ms").GetInt32();

            // K1: İşçi sayısı, kuantum ve yaşlanma süresi en az 1 olmalıdır.
            if (isciSayisi < 1)
            {
                throw new JsonException("isci_sayisi en az 1 olmalıdır.");
            }

            if (kuantumMs < 1)
            {
                throw new JsonException("kuantum_ms en az 1 olmalıdır.");
            }

            if (yaslanmaMs < 1)
            {
                throw new JsonException("yaslanma_ms en az 1 olmalıdır.");
            }

            // K1: Bağlam değişimi süresi sıfır olabilir.
            if (baglamMs < 0)
            {
                throw new JsonException("baglam_ms en az 0 olmalıdır.");
            }


            return new CalismaParametreleri
            {
                Politika = politika,
                IsciSayisi = isciSayisi,
                KuantumMs = kuantumMs,
                BaglamMs = baglamMs,
                YaslanmaMs = yaslanmaMs
            };

        }

        // Başlangıç dosyasını okuyup tüm çalışma verilerini tek bir modelde toplar.
        public static BaslangicVerisi Oku(string dosyaYolu)
        {
            string jsonMetni = File.ReadAllText(dosyaYolu);
            return MetindenOku(jsonMetni);
        }

        // Web yüklemeleri geçici dosyaya yazılmadan aynı okuyucudan geçer.
        public static BaslangicVerisi MetindenOku(string jsonMetni)
        {
            ArgumentNullException.ThrowIfNull(jsonMetni);
            using JsonDocument belge = JsonDocument.Parse(jsonMetni);
            JsonElement kok = belge.RootElement;

            return new BaslangicVerisi
            {
                Parametreler = CalismaParametreleriniOku(kok),
                Roller = RolleriOku(kok.GetProperty("roller")),
                Kaynaklar = KaynaklariOku(kok.GetProperty("kaynaklar")),
                Kullanicilar = KullanicilariOku(kok.GetProperty("kullanicilar"))
            };
        }

        // JSON'daki rolleri adlarına göre erişilebilen bir sözlüğe dönüştürür.
        private static IReadOnlyDictionary<string, Rol> RolleriOku(JsonElement roller)
        {
            Dictionary<string, Rol> rolSozlugu = new Dictionary<string, Rol>();
            foreach (JsonProperty rolAlani in roller.EnumerateObject())
            {
                string rolAdi = rolAlani.Name;
                JsonElement rolVerisi = rolAlani.Value;
                int oncelik = rolVerisi.GetProperty("oncelik").GetInt32();
                int kota = rolVerisi.GetProperty("kota").GetInt32();
                Rol rol = new Rol
                {
                    Ad = rolAdi,
                    Oncelik = oncelik,
                    Kota = kota
                };

                rolSozlugu.Add(rolAlani.Name, rol);
                
            }
            return rolSozlugu;
        }

        // JSON dizisindeki kaynakları kimlikleri ve slot sayılarıyla okur.
        private static IReadOnlyList<Kaynak> KaynaklariOku(JsonElement kaynaklar)
        {
            List<Kaynak> kaynakListesi = new List<Kaynak>();
            foreach (JsonElement kaynakVerisi in kaynaklar.EnumerateArray())
            {
                string id = kaynakVerisi.GetProperty("id").GetString() ?? throw new JsonException("Kaynak id alanı boş olamaz.");
                int slotSayisi = kaynakVerisi.GetProperty("slot_sayisi").GetInt32();
                Kaynak kaynak = new Kaynak
                {
                    Id = id,
                    SlotSayisi = slotSayisi
                };
                kaynakListesi.Add(kaynak);
            }

            return kaynakListesi;
        }

        // JSON dizisindeki kullanıcıları kimlikleri ve rol adlarıyla okur.
        private static IReadOnlyList<Kullanici> KullanicilariOku(JsonElement kullanicilar)
        {
            List<Kullanici> kullaniciListesi = new List<Kullanici>();
            foreach (JsonElement kullaniciVerisi in kullanicilar.EnumerateArray())
            {
                string id = kullaniciVerisi.GetProperty("id").GetString() ?? throw new JsonException("Kullanıcı id alanı boş olamaz.");
                string rolAdi = kullaniciVerisi.GetProperty("rol").GetString() ?? throw new JsonException("Kullanıcı rol alanı boş olamaz.");
                Kullanici kullanici = new Kullanici
                {
                    Id = id,
                    RolAdi = rolAdi
                };
                kullaniciListesi.Add(kullanici);
            }
            return kullaniciListesi;
        }


    }
}
