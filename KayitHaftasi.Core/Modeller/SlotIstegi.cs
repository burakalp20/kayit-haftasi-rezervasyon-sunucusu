using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KayitHaftasi.Core.Modeller
{
    // Talep edilen slotu kaynak kimliği ve slot numarasıyla tanımlar.
    public class SlotIstegi
    {
        public required string KaynakId { get; init; }
        public int SlotNumarasi { get; init; }
    }
}
