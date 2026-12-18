using System.ComponentModel.DataAnnotations;

namespace KayitHaftasi.Web.Models;

// Ekrandan gelen ayarlar yalnızca kullanıcı açıkça seçerse dosyanın üzerine uygulanır.
public sealed class SimulasyonFormu
{
    public IFormFile? BaslangicDosyasi { get; set; }
    public IFormFile? TalepDosyasi { get; set; }
    public bool AyarlariDegistir { get; set; }
    public string Mod { get; set; } = "simulasyon";
    public long AnMs { get; set; }
    public string? Politika { get; set; }
    public int? IsciSayisi { get; set; }
    public int? KuantumMs { get; set; }
    public int? BaglamMs { get; set; }
    public int? YaslanmaMs { get; set; }
}
