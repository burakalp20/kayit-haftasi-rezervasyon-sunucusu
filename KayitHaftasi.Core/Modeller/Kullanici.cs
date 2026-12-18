using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KayitHaftasi.Core.Modeller
{
    // Kullanıcının kimliğini ve bağlı olduğu rolün adını tutar.
    public class Kullanici
    {
        public required string Id { get; init; }
        public required string RolAdi { get; init; }


    }
}
