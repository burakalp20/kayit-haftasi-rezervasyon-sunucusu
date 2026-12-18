using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KayitHaftasi.Core.Modeller
{
    // Bir çalıştırmada kullanılacak zamanlama politikasını, işçi sayısını ve süre ayarlarını tutar.
    public class CalismaParametreleri
    {
        public ZamanlamaPolitikasi Politika { get; init; }
        public int IsciSayisi { get; init; }
        public int KuantumMs { get; init; }
        public int BaglamMs { get; init; }

        // ONCELIK politikasında, bekledikçe etkin önceliğin 1 arttığı süreyi milisaniye olarak belirtir.
        public int YaslanmaMs { get; init; }

    }
}
