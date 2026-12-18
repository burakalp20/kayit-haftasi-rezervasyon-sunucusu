using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
    
namespace KayitHaftasi.Core.Modeller
{
    // Bir talebin simülasyon sırasında değişen çalışma bilgilerini tutar.
    public class TalepCalismaDurumu
    {
        public Talep Talep { get; }

        // Talebin tamamlanması için gereken kalan çalışma süresi.
        public long KalanIslemMs { get; set; }

        // Talep ilk kez çalışmaya başlayana kadar null kalır.
        public long? BaslamaMs { get; set; }

        // Talep tamamlanana kadar null kalır.
        public long? BitisMs { get; set; }

        // Talebin en son çalıştığı işçinin numarası.
        public int? SonIsciNumarasi { get; set; }

        // Başlangıçta kalan süre, talebin toplam işlem süresine eşittir.
        public TalepCalismaDurumu(Talep talep)
        {
            ArgumentNullException.ThrowIfNull(talep);

            Talep = talep;
            KalanIslemMs = talep.IslemMs;
        }
    }
}
