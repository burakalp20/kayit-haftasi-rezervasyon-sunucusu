using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KayitHaftasi.Core.Modeller
{
    // Başlangıç dosyasından okunan çalışma ayarlarını, rolleri, kaynakları ve kullanıcıları tutar.
    public class BaslangicVerisi
    {
        public required CalismaParametreleri Parametreler { get; init; }
        public required IReadOnlyDictionary<string, Rol> Roller { get; init; }
        public required IReadOnlyList<Kaynak> Kaynaklar { get; init; }
        public required IReadOnlyList<Kullanici> Kullanicilar { get; init; }

    }
}
