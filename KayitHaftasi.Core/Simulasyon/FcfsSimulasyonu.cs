using System;
using System.Collections.Generic;
using System.Linq;
using KayitHaftasi.Core.Modeller;

namespace KayitHaftasi.Core.Simulasyon
{
    // FCFS zamanlamasını bağlam değişimi olmadan çalıştırır.
    public static class FcfsSimulasyonu
    {
        // Taleplerin başlama ve bitiş zamanlarını hesaplayıp dosya sırasıyla döndürür.
        public static IReadOnlyList<TalepCalismaDurumu> Calistir(
            IReadOnlyList<Talep> talepler,
            int isciSayisi)
        {
            TalepSecici secici = new TalepSecici(ZamanlamaPolitikasi.FCFS, 1, Array.Empty<Kullanici>(), new Dictionary<string, Rol>());
            return KesintisizSimulasyon.Calistir(talepler, isciSayisi, secici);
        }
    }
}
