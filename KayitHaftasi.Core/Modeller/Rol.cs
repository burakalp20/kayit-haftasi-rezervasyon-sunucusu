using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KayitHaftasi.Core.Modeller
{
    // Bir rolün zamanlama önceliğini ve aynı anda tutabileceği slot kotasını tanımlar
    public class Rol
    {
        public required string Ad { get; init; }
        public int Oncelik { get; init; }
        public int Kota { get; init; }

    }
}
