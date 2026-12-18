using KayitHaftasi.Core.Modeller;

namespace KayitHaftasi.Core.Simulasyon
{
    // Üç kesintisiz politika için sıfır bağlam süreli ortak olay döngüsü.
    public static class KesintisizSimulasyon
    {
        public static IReadOnlyList<TalepCalismaDurumu> Calistir(
            IReadOnlyList<Talep> talepler, int isciSayisi, TalepSecici secici)
        {
            ArgumentNullException.ThrowIfNull(secici);
            SimulasyonDurumu durum = new SimulasyonDurumu(talepler, isciSayisi);
            List<TalepCalismaDurumu> tamamlananlar = new List<TalepCalismaDurumu>();
            while (true)
            {
                // K2: Bitişler, yeni gelişler ve atama sırasıyla işlenir.
                tamamlananlar.AddRange(durum.BitenKesintisizTalepleriIsle());
                durum.GelenTalepleriKuyrugaEkle();
                durum.BosIscilereAtamaYap(secici);
                long? sonrakiOlayMs = durum.SonrakiOlayZamaniniBul();
                if (sonrakiOlayMs == null)
                {
                    break;
                }
                if (sonrakiOlayMs.Value <= durum.SaatMs)
                {
                    throw new InvalidOperationException("Sonraki olay zamanı ilerlemelidir.");
                }
                durum.SaatMs = sonrakiOlayMs.Value;
            }
            return tamamlananlar.OrderBy(durum => durum.Talep.Numara).ToList().AsReadOnly();
        }
    }
}
