using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using KayitHaftasi.Core.Modeller;


namespace KayitHaftasi.Core.DosyaIslemleri
{
    // JSONL dosyasındaki talepleri satır sırasına göre okur ve numaralandırır.
    public static class TalepDosyasiOkuyucu
    {
        // Her satırı ayrı bir JSON belgesi olarak ayrıştırır.
        public static void SatirlariKontrolEt(string dosyaYolu)
        {
            int talepNumarasi = 0;
            foreach(string satir in File.ReadLines(dosyaYolu))
            {
                talepNumarasi++;
                using JsonDocument belge = JsonDocument.Parse(satir);
                string? talepTuru = belge.RootElement.GetProperty("tur").GetString();
                Console.WriteLine($"{talepNumarasi}: {talepTuru}");
            }
        }

        // JSONL dosyasındaki talepleri okur ve dosya sırasına göre numaralandırır.
        public static IReadOnlyList<Talep> Oku(string dosyaYolu)
        {
            return SatirlardanOku(File.ReadLines(dosyaYolu));
        }

        // StringReader satır sonlarını File.ReadLines gibi işler; son newline ek talep değildir.
        public static IReadOnlyList<Talep> MetindenOku(string jsonlMetni)
        {
            ArgumentNullException.ThrowIfNull(jsonlMetni);
            using StringReader okuyucu = new StringReader(jsonlMetni);
            List<string> satirlar = new List<string>();
            string? satir;
            while ((satir = okuyucu.ReadLine()) != null)
            {
                satirlar.Add(satir);
            }
            return SatirlardanOku(satirlar);
        }

        private static IReadOnlyList<Talep> SatirlardanOku(IEnumerable<string> satirlar)
        {
            List<Talep> talepListesi = new List<Talep>();
            int talepNumarasi = 0;

            foreach (string satir in satirlar)
            {
                talepNumarasi++;

                // Her satır bağımsız bir JSON nesnesi içerir.
                using JsonDocument belge = JsonDocument.Parse(satir);
                JsonElement kok = belge.RootElement;

                long varisMs = kok.GetProperty("varis_ms").GetInt64();
                int islemMs = kok.GetProperty("islem_ms").GetInt32();

                // K1: Varış zamanı sıfır veya pozitif olmalıdır.
                if (varisMs < 0)
                {
                    throw new JsonException(
                        $"Satır {talepNumarasi}: varis_ms en az 0 olmalıdır.");
                }

                // K1: İşlem süresi en az bir milisaniye olmalıdır.
                if (islemMs < 1)
                {
                    throw new JsonException(
                        $"Satır {talepNumarasi}: islem_ms en az 1 olmalıdır.");
                }

                // Dosyadaki metni modelde kullanılan talep türüne dönüştürür.
                string? turMetni = kok.GetProperty("tur").GetString();

                TalepTuru tur = turMetni switch
                {
                    "rezervasyon" => TalepTuru.REZERVASYON,
                    "iptal" => TalepTuru.IPTAL,
                    "paket" => TalepTuru.PAKET,
                    _ => throw new JsonException(
                        $"Satır {talepNumarasi}: Geçersiz talep türü.")
                };

                string kullaniciId = kok.GetProperty("kullanici").GetString()
                    ?? throw new JsonException(
                        $"Satır {talepNumarasi}: Kullanıcı kimliği null olamaz.");

                // Bu talebin hedeflediği slotları bir arada tutar.
                List<SlotIstegi> slotIstekleri = new List<SlotIstegi>();

                if (tur == TalepTuru.PAKET)
                {
                    // Paket taleplerindeki slotlar kalemler dizisinden okunur.
                    foreach (JsonElement kalem in kok.GetProperty("kalemler").EnumerateArray())
                    {
                        string kaynakId = kalem.GetProperty("kaynak").GetString()
                            ?? throw new JsonException(
                                $"Satır {talepNumarasi}: Kaynak kimliği null olamaz.");

                        int slotNumarasi = kalem.GetProperty("slot").GetInt32();

                        SlotIstegi slotIstegi = new SlotIstegi
                        {
                            KaynakId = kaynakId,
                            SlotNumarasi = slotNumarasi
                        };

                        slotIstekleri.Add(slotIstegi);
                    }
                }
                else
                {
                    // Rezervasyon ve iptal taleplerinde tek slot doğrudan satırdan okunur.
                    string kaynakId = kok.GetProperty("kaynak").GetString()
                        ?? throw new JsonException(
                            $"Satır {talepNumarasi}: Kaynak kimliği null olamaz.");

                    int slotNumarasi = kok.GetProperty("slot").GetInt32();

                    SlotIstegi slotIstegi = new SlotIstegi
                    {
                        KaynakId = kaynakId,
                        SlotNumarasi = slotNumarasi
                    };

                    slotIstekleri.Add(slotIstegi);
                }

                // Okunan alanları tek bir Talep nesnesinde toplar.
                Talep talep = new Talep
                {
                    Numara = talepNumarasi,
                    VarisMs = varisMs,
                    IslemMs = islemMs,
                    Tur = tur,
                    KullaniciId = kullaniciId,
                    SlotIstekleri = slotIstekleri
                };

                talepListesi.Add(talep);
            }

            // Bütün satırlar okunduktan sonra oluşturulan talepleri döndürür.
            return talepListesi;
        }
    }
}
