using System.Text.Json;
using KayitHaftasi.Core.Modeller;

namespace KayitHaftasi.Core.DosyaIslemleri
{
    public static class IslemGunluguYazici
    {
        // Canlı günlükte simülasyon zaman alanları veya özet satırı bulunmaz.
        public static void Yaz(TextWriter hedef, IReadOnlyList<IslemGunluguKaydi> gunluk)
        {
            ArgumentNullException.ThrowIfNull(hedef);
            ArgumentNullException.ThrowIfNull(gunluk);
            foreach (IslemGunluguKaydi kayit in gunluk)
            {
                Dictionary<string, object> alanlar = new Dictionary<string, object>
                {
                    ["sira"] = kayit.Sira, ["no"] = kayit.Numara,
                    ["isci"] = kayit.Isci, ["durum"] = kayit.Durum.ToString()
                };
                if (kayit.Kod.HasValue)
                {
                    alanlar.Add("kod", kayit.Kod.Value.ToString());
                }
                hedef.WriteLine(JsonSerializer.Serialize(alanlar));
            }
        }
    }
}
