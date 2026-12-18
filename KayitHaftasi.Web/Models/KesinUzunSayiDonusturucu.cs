using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace KayitHaftasi.Web.Models;

// Tarayıcının Number sınırından bağımsız, 64 bit zamanları kayıpsız taşır.
// Yalnız web JSON sözleşmesine uygulanır; CLI JSONL sayıları değişmez.
public sealed class KesinUzunSayiDonusturucu : JsonConverter<long>
{
    public override long Read(ref Utf8JsonReader okuyucu, Type tur, JsonSerializerOptions secenekler)
    {
        if (okuyucu.TokenType == JsonTokenType.Number && okuyucu.TryGetInt64(out long sayi))
        {
            return sayi;
        }
        if (okuyucu.TokenType == JsonTokenType.String && long.TryParse(okuyucu.GetString(),
            NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long metindekiSayi))
        {
            return metindekiSayi;
        }
        throw new JsonException("Geçerli bir 64 bit tam sayı bekleniyor.");
    }

    public override void Write(Utf8JsonWriter yazici, long sayi, JsonSerializerOptions secenekler)
    {
        yazici.WriteStringValue(sayi.ToString(CultureInfo.InvariantCulture));
    }
}
