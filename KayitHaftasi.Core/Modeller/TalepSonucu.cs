using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KayitHaftasi.Core.Modeller
{
    // Bir talebin simülasyon sonucunu ve zaman ölçümlerini tutar.
    public class TalepSonucu
    {
        public int Numara { get; init; }
        public int Isci { get; init; }
        public long BaslamaMs { get; init; }
        public long BitisMs { get; init; }
        public long BeklemeMs { get; init; }
        public TalepSonucDurumu Durum { get; init; }

        // Hata kodu yalnızca reddedilen taleplerde bulunur.
        public HataKodu? Kod { get; init; }

    }
}
