using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KayitHaftasi.Core.Modeller
{
    // Rezervasyona açılan bir kaynağın kimliğini ve slot sayısını tutar.
    public class Kaynak
    {
        public required string Id { get; init; }

        // Slotlar 1'den başlayarak SlotSayisi değerine kadar numaralandırılır.
        public int SlotSayisi { get; init; }
    }
}
