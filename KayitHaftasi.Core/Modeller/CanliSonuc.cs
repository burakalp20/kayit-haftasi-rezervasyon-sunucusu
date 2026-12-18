namespace KayitHaftasi.Core.Modeller
{
    // Sıra uygulama sırasıdır; Numara dosyadaki talep numarasıdır.
    public sealed record IslemGunluguKaydi(int Sira, int Numara, int Isci,
        TalepSonucDurumu Durum, HataKodu? Kod);

    public sealed record GunlukDogrulamaSonucu(bool Gecerli, string Aciklama);

    public sealed class CanliSonuc
    {
        public required IReadOnlyList<IslemGunluguKaydi> Gunluk { get; init; }
        public required GunlukDogrulamaSonucu Dogrulama { get; init; }
        public long GecenSureMs { get; init; }
    }
}
