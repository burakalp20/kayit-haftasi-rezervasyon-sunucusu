namespace KayitHaftasi.Core.Modeller
{
    // Her atamanın bağlam aralığını ve gerçek çalışma parçasını kaydeder.
    public sealed record CalismaParcasi(
        int TalepNumarasi, int IsciNumarasi, long AtamaMs,
        long BaslamaMs, long BitisMs, bool BaglamDegisti);

    // Rezervasyon kararlarından bağımsız, K6 zamanlama ölçüleridir.
    public sealed class ZamanlamaSonucu
    {
        public required IReadOnlyList<TalepCalismaDurumu> Talepler { get; init; }
        public required IReadOnlyList<CalismaParcasi> Parcalar { get; init; }
        public required IReadOnlyList<int> TamamlanmaSirasi { get; init; }
        public long ToplamSureMs { get; init; }
        public long ToplamBeklemeMs { get; init; }
        public long EnUzunBeklemeMs { get; init; }
        public int BaglamDegisimiSayisi { get; init; }
    }
}
