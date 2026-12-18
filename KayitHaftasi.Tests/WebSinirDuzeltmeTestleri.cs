using System.Text;
using System.Text.Json;
using KayitHaftasi.Web.Controllers;
using KayitHaftasi.Web.Models;
using KayitHaftasi.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace KayitHaftasi.Tests;

public sealed class WebSinirDuzeltmeTestleri
{
    private static string Ornek(string ad) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Ornekler", ad));
    private static IFormFile Dosya(string metin)
    {
        byte[] baytlar = Encoding.UTF8.GetBytes(metin);
        return new FormFile(new MemoryStream(baytlar), 0, baytlar.Length, "dosya", "ornek.json");
    }
    private static SimulasyonFormu Form(bool elle) => new()
    {
        BaslangicDosyasi = Dosya(Ornek("gun6-baslangic.json")),
        TalepDosyasi = Dosya(Ornek("gun6-talepler.jsonl")),
        AyarlariDegistir = elle
    };
    private static SimulasyonController Denetleyici() => new(new(), NullLogger<SimulasyonController>.Instance);

    [Theory]
    [InlineData("IsciSayisi")]
    [InlineData("KuantumMs")]
    [InlineData("BaglamMs")]
    [InlineData("YaslanmaMs")]
    [InlineData("form.IsciSayisi")]
    public async Task DosyaModunda_KullanilmayanElleDegerinBaglamaHatasiYokSayilir(string alan)
    {
        SimulasyonController denetleyici = Denetleyici();
        denetleyici.ModelState.AddModelError(alan, "1.5 tam sayı değildir.");
        OkObjectResult yanit = Assert.IsType<OkObjectResult>(await denetleyici.Calistir(Form(false), default));
        WebSimulasyonSonucu sonuc = Assert.IsType<WebSimulasyonSonucu>(yanit.Value);
        Assert.Equal(2, sonuc.Parametreler.IsciSayisi);
        Assert.Equal(225L, sonuc.Ozet.ToplamBeklemeMs);
    }

    [Theory]
    [InlineData(true, "IsciSayisi")]
    [InlineData(false, "AnMs")]
    [InlineData(false, "AyarlariDegistir")]
    public async Task KullanilanAlaninBaglamaHatasi_Korunur(bool elle, string alan)
    {
        SimulasyonController denetleyici = Denetleyici();
        denetleyici.ModelState.AddModelError(alan, "Geçersiz değer.");
        Assert.IsType<BadRequestObjectResult>(await denetleyici.Calistir(Form(elle), default));
    }

    [Theory]
    [InlineData(9007199254740993L)]
    [InlineData(long.MaxValue - 2)]
    public void WebZamanlari_KayipsizMetinCliCiktisi_SayiKalir(long varis)
    {
        string talepler = JsonSerializer.Serialize(new { varis_ms = varis, islem_ms = 2,
            tur = "rezervasyon", kullanici = "u1", kaynak = "ODA-1", slot = 1 });
        WebSimulasyonSonucu sonuc = new WebSimulasyonServisi().Calistir(Ornek("gun6-baslangic.json"), talepler, new());
        JsonSerializerOptions ayarlar = new(JsonSerializerDefaults.Web);
        ayarlar.Converters.Add(new KesinUzunSayiDonusturucu());
        using JsonDocument web = JsonDocument.Parse(JsonSerializer.Serialize(sonuc, ayarlar));
        JsonElement ilk = web.RootElement.GetProperty("talepler")[0];
        Assert.Equal(varis.ToString(System.Globalization.CultureInfo.InvariantCulture), ilk.GetProperty("baslamaMs").GetString());
        Assert.Equal((varis + 2).ToString(System.Globalization.CultureInfo.InvariantCulture), ilk.GetProperty("bitisMs").GetString());
        using JsonDocument cli = JsonDocument.Parse(sonuc.Jsonl.Split('\n')[0]);
        Assert.Equal(JsonValueKind.Number, cli.RootElement.GetProperty("baslama_ms").ValueKind);
        Assert.Equal(varis, cli.RootElement.GetProperty("baslama_ms").GetInt64());
        Assert.Equal(varis + 2, cli.RootElement.GetProperty("bitis_ms").GetInt64());
    }
}
