using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KayitHaftasi.Core.Modeller
{
    // Bir kullanıcının işlem isteğini, zaman bilgilerini ve hedef slotlarını tutar.
    public class Talep
    {
        // Talep dosyasındaki satır sırasından üretilir ve 1'den başlar.
        public int Numara { get; init; }

        // Talebin simülasyon başlangıcından kaç milisaniye sonra ulaştığını belirtir.
        public long VarisMs { get; init; }

        // Talebin tamamlanması için gereken çalışma süresidir. Kuyrukta bekleme ve bağlam değişimi bu süreye dahil değildir.
        public int IslemMs { get; init; }
        public TalepTuru Tur { get; init; }
        public required string KullaniciId { get; init; }

        // Rezervasyon ve iptal bir slotu, paket ise iki veya üç farklı slotu hedefler.
        public required IReadOnlyList<SlotIstegi> SlotIstekleri { get; init; }
    }
}
