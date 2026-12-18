using KayitHaftasi.Core.DosyaIslemleri;
using KayitHaftasi.Core.Modeller;
using KayitHaftasi.Core.Simulasyon;
using KayitHaftasi.Core.Canli;
using System;
using System.IO;
using System.Text.Json;


try { 
// K9: Canlı çalışma günlüğü standart çıktıya, doğrulama bilgisi standart hataya gider.
if (args.Length == 3 && args[2] == "--canli" && !args[0].StartsWith("--", StringComparison.Ordinal))
{
    BaslangicVerisi baslangic = BaslangicDosyasiOkuyucu.Oku(args[0]);
    IReadOnlyList<Talep> girdiler = TalepDosyasiOkuyucu.Oku(args[1]);
    CanliSonuc sonuc = CanliCalistirici.Calistir(baslangic, girdiler);
    IslemGunluguYazici.Yaz(Console.Out, sonuc.Gunluk);
    Console.Error.WriteLine($"Günlük doğrulaması: {sonuc.Dogrulama.Aciklama} Süre: {sonuc.GecenSureMs} ms.");
    if (!sonuc.Dogrulama.Gecerli)
    {
        Environment.ExitCode = 1;
    }
    return;
}
// Teslim yolu: iki dosya verildiğinde standart çıktıda yalnızca JSONL bulunur.
if (args.Length == 2 && !args[0].StartsWith("--", StringComparison.Ordinal))
{
    BaslangicVerisi baslangic = BaslangicDosyasiOkuyucu.Oku(args[0]);
    IReadOnlyList<Talep> girdiler = TalepDosyasiOkuyucu.Oku(args[1]);
    SimulasyonSonucu sonuc = RezervasyonSimulasyonu.Calistir(baslangic, girdiler);
    SimulasyonSonucuYazici.Yaz(Console.Out, sonuc);
    return;
}
// Eski eğitim komutları korunur; desteklenmeyen seçenek sessizce çalıştırılmaz.
string[] egitimSecenekleri = { "--fcfs-deneme", "--politika-deneme", "--zamanlama" };
bool egitimCagrisi = (args.Length == 1 && egitimSecenekleri.Contains(args[0])) ||
    (args.Length == 3 && !args[0].StartsWith("--", StringComparison.Ordinal) && egitimSecenekleri.Contains(args[2]));
if (args.Length != 0 && !egitimCagrisi)
{
    Console.Error.WriteLine("Kullanım: KayitHaftasi.Cli <baslangic.json> <talepler.jsonl> [--canli]");
    Console.Error.WriteLine("Eğitim: --fcfs-deneme | --politika-deneme | --zamanlama");
    Environment.ExitCode = 1;
    return;
}
// Örnek başlangıç dosyasını okuyup dört bölümden birer değer gösterir.
string dosyaYolu = Path.Combine(AppContext.BaseDirectory, "Ornekler", "baslangic.json");
if (args.Length >= 2 && !args[0].StartsWith("--", StringComparison.Ordinal))
{
    dosyaYolu = args[0];
}
BaslangicVerisi baslangicVerisi = BaslangicDosyasiOkuyucu.Oku(dosyaYolu);

Console.WriteLine($"İşçi sayısı: {baslangicVerisi.Parametreler.IsciSayisi}");
Console.WriteLine($"Rol sayısı: {baslangicVerisi.Roller.Count}");
Console.WriteLine($"Kaynak sayısı: {baslangicVerisi.Kaynaklar.Count}");
Console.WriteLine($"Kullanıcı sayısı: {baslangicVerisi.Kullanicilar.Count}");

// Üç talep türünün ve hedef slotlarının doğru okunduğunu gösterir.
string talepDosyaYolu = Path.Combine(AppContext.BaseDirectory, "Ornekler", "talepler.jsonl");

if (args.Length >= 2 && !args[0].StartsWith("--", StringComparison.Ordinal))
{
    talepDosyaYolu = args[1];
}
IReadOnlyList<Talep> talepler = TalepDosyasiOkuyucu.Oku(talepDosyaYolu);

Console.WriteLine($"Okunan talep sayısı: {talepler.Count}");

foreach (Talep talep in talepler)
{
    Console.WriteLine(
        $"Talep {talep.Numara}: {talep.Tur}, " +
        $"kullanıcı={talep.KullaniciId}, " +
        $"varış={talep.VarisMs}, işlem={talep.IslemMs}, " +
        $"slot sayısı={talep.SlotIstekleri.Count}");

    foreach (SlotIstegi slotIstegi in talep.SlotIstekleri)
    {
        Console.WriteLine(
            $"  Kaynak={slotIstegi.KaynakId}, slot={slotIstegi.SlotNumarasi}");
    }
}

// Gün 3 denemesi FCFS ve sıfır bağlam süresiyle çalışır.
if (args.Contains("--fcfs-deneme"))
{
    Console.WriteLine("FCFS zamanlama denemesi (bağlam süresi: 0 ms)");
    IReadOnlyList<TalepCalismaDurumu> sonuclar =
        FcfsSimulasyonu.Calistir(talepler, baslangicVerisi.Parametreler.IsciSayisi);
    foreach (TalepCalismaDurumu sonuc in sonuclar)
    {
        Console.WriteLine(
            $"Talep {sonuc.Talep.Numara}: işçi={sonuc.SonIsciNumarasi}, " +
            $"başlama={sonuc.BaslamaMs}, bitiş={sonuc.BitisMs}");
    }
}
// Gün 4: Aynı dosyayı üç politikayla, sıfır bağlam süresiyle karşılaştırır.
if (args.Contains("--politika-deneme"))
{
    ZamanlamaPolitikasi[] politikalar =
    {
        ZamanlamaPolitikasi.FCFS, ZamanlamaPolitikasi.SJF, ZamanlamaPolitikasi.ONCELIK
    };
    foreach (ZamanlamaPolitikasi politika in politikalar)
    {
        TalepSecici secici = new TalepSecici(politika,
            baslangicVerisi.Parametreler.YaslanmaMs,
            baslangicVerisi.Kullanicilar, baslangicVerisi.Roller);
        Console.WriteLine($"{politika} zamanlama denemesi (bağlam süresi: 0 ms)");
        IReadOnlyList<TalepCalismaDurumu> sonuclar = KesintisizSimulasyon.Calistir(
            talepler, baslangicVerisi.Parametreler.IsciSayisi, secici);
        foreach (TalepCalismaDurumu sonuc in sonuclar)
        {
            Console.WriteLine($"Talep {sonuc.Talep.Numara}: işçi={sonuc.SonIsciNumarasi}, " +
                $"başlama={sonuc.BaslamaMs}, bitiş={sonuc.BitisMs}");
        }
    }
}
// Gün 5: Politika, kuantum ve bağlam süresi başlangıç dosyasından alınır.
if (args.Contains("--zamanlama"))
{
    ZamanlamaSonucu sonuc = ZamanlamaSimulasyonu.Calistir(baslangicVerisi, talepler);
    Console.WriteLine($"Zamanlama: {baslangicVerisi.Parametreler.Politika}");
    foreach (TalepCalismaDurumu talep in sonuc.Talepler)
    {
        long beklemeMs = checked(talep.BitisMs!.Value - talep.Talep.VarisMs - talep.Talep.IslemMs);
        Console.WriteLine($"Talep {talep.Talep.Numara}: işçi={talep.SonIsciNumarasi}, " +
            $"başlama={talep.BaslamaMs}, bitiş={talep.BitisMs}, bekleme={beklemeMs}");
    }
    Console.WriteLine($"Toplam süre={sonuc.ToplamSureMs}, toplam bekleme={sonuc.ToplamBeklemeMs}, " +
        $"en uzun bekleme={sonuc.EnUzunBeklemeMs}, bağlam değişimi={sonuc.BaglamDegisimiSayisi}");
}
}
catch(JsonException hata)
{
    Console.Error.WriteLine($"JSON hatası: {hata.Message}");
    Environment.ExitCode = 1;
}
catch(IOException hata)
{
    Console.Error.WriteLine($"Dosya hatası: {hata.Message}");
    Environment.ExitCode = 1;
}
catch (UnauthorizedAccessException hata)
{
    Console.Error.WriteLine($"Erişim hatası: {hata.Message}");
    Environment.ExitCode = 1;
}
catch (ArgumentException hata)
{
    Console.Error.WriteLine($"Girdi hatası: {hata.Message}");
    Environment.ExitCode = 1;
}
catch (OverflowException hata)
{
    Console.Error.WriteLine($"Sayısal sınır aşıldı: {hata.Message}");
    Environment.ExitCode = 1;
}
catch (AggregateException hata)
{
    Console.Error.WriteLine($"Canlı çalışma hatası: {hata.Flatten().InnerExceptions[0].Message}");
    Environment.ExitCode = 1;
}
