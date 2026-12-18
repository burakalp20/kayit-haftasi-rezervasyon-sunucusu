using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KayitHaftasi.Core.Modeller
{
    // Simülasyondaki bir işçinin çalıştığı talebi ve zaman bilgilerini tutar.
    public class IsciDurumu
    {
        public int IsciNumarasi { get; }

        // İşçi boşta olduğunda null değerindedir.
        public TalepCalismaDurumu? AktifTalep { get; set; }

        // Önceki talebi hatırlayarak bağlam değişimi gerekip gerekmediğini belirlemeyi sağlar.
        public int? SonTalepNumarasi { get; set; }

        // Bağlam değişimi varsa tamamlandıktan sonra çalışmanın başlayacağı an.
        public long? ParcaBaslamaMs { get; set; }

        // İşçinin mevcut çalışma parçasını tamamlayacağı an.
        public long? ParcaBitisMs { get; set; }

        // Mevcut parçada talebe ayrılan gerçek çalışma süresi.
        public long ParcaIslemMs { get; set; }

        // İşçi numaraları 1'den başlar.
        public IsciDurumu(int isciNumarasi)
        {
            if (isciNumarasi < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(isciNumarasi),
                    "İşçi numarası en az 1 olmalıdır.");
            }

            IsciNumarasi = isciNumarasi;
        }
    }
}
