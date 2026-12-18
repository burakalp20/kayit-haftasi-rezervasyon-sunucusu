using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KayitHaftasi.Core.Modeller
{
    // Hazır kuyruktan sıradaki talebi seçmek için kullanılabilecek politikaları belirtir.
    public enum ZamanlamaPolitikasi
    {
        FCFS,
        SJF,
        ONCELIK,
        RR
    }
}
