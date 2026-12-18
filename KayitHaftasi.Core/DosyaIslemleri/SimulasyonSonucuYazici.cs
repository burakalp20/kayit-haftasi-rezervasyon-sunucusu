using System.Text.Json;
using KayitHaftasi.Core.Modeller;

namespace KayitHaftasi.Core.DosyaIslemleri
{
    // Her talebi ayrı JSON satırına, özeti son satıra yazar. Konsola bağımlı değildir.
    public static class SimulasyonSonucuYazici
    {
        public static void Yaz(TextWriter hedef, SimulasyonSonucu sonuc)
        {
            ArgumentNullException.ThrowIfNull(hedef);
            ArgumentNullException.ThrowIfNull(sonuc);
            foreach (TalepSonucu talep in sonuc.TalepSonuclari.OrderBy(talep => talep.Numara))
            {
                Dictionary<string, object> alanlar = new Dictionary<string, object>
                {
                    ["no"] = talep.Numara, ["isci"] = talep.Isci,
                    ["baslama_ms"] = talep.BaslamaMs, ["bitis_ms"] = talep.BitisMs,
                    ["bekleme_ms"] = talep.BeklemeMs, ["durum"] = talep.Durum.ToString()
                };
                if (talep.Kod.HasValue)
                {
                    alanlar.Add("kod", talep.Kod.Value.ToString());
                }
                hedef.WriteLine(JsonSerializer.Serialize(alanlar));
            }
            SimulasyonOzeti ozet = sonuc.Ozet;
            hedef.WriteLine(JsonSerializer.Serialize(new
            {
                ozet = new
                {
                    toplam_sure_ms = ozet.ToplamSureMs, toplam_bekleme_ms = ozet.ToplamBeklemeMs,
                    en_uzun_bekleme_ms = ozet.EnUzunBeklemeMs, baglam_degisimi = ozet.BaglamDegisimiSayisi,
                    tamam = ozet.KabulSayisi, red = ozet.RetSayisi
                }
            }));
        }
    }
}
