using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KayitHaftasi.Core.Modeller
{
    // Bir simülasyon çalıştırmasının zaman ölçülerini ve talep sayılarını tutar.
    public class SimulasyonOzeti
    {
        public long ToplamSureMs { get; init; }
        public long ToplamBeklemeMs { get; init; }
        public long EnUzunBeklemeMs { get; init; }
        public int BaglamDegisimiSayisi { get; init; }
        public int KabulSayisi { get; init; }
        public int RetSayisi { get; init; }

    }
}
