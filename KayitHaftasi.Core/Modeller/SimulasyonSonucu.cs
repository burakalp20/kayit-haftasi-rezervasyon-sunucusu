using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KayitHaftasi.Core.Modeller
{
    // Tek tek talep sonuçlarını ve çalıştırmanın genel özetini bir arada tutar.
    public class SimulasyonSonucu
    {
        // Sonuçlar talep numarasına göre sıralanır.
        public required IReadOnlyList<TalepSonucu> TalepSonuclari { get; init; }
        public required SimulasyonOzeti Ozet { get; init; }
        // Arayüz aynı çalıştırmanın parçalarını kullanır; zamanlayıcı tekrar çalıştırılmaz.
        public IReadOnlyList<CalismaParcasi> Parcalar { get; init; } = Array.Empty<CalismaParcasi>();

    }
}
