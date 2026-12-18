# Kayıt Haftası Rezervasyon Sunucusu

Odalar, laboratuvarlar ve GPU kaynakları için gelen rezervasyon taleplerini işleyen C# / .NET 8 uygulaması. Aynı taleplerin farklı zamanlama politikaları altında nasıl sonuçlandığını simüle eder; canlı modda gerçek iş parçacıklarıyla eş zamanlı çalışmayı gösterir.

Kocaeli Üniversitesi Yazılım Laboratuvarı I kapsamında geliştirildi.

## Özellikler

- **Dört zamanlama politikası:** FCFS, SJF, yaşlandırmalı öncelik ve Round Robin.
- **Rezervasyon işlemleri:** tek slot rezervasyonu, iki veya üç slotlu atomik paket, sahiplik kontrollü iptal ve kullanıcı kotası.
- **Simülasyon:** olaylar arasında ilerleyen sanal saat, kuantum ve bağlam değişimi hesabı.
- **Canlı çalışma:** ortak FIFO kuyruk, gerçek `Thread` işçileri, kullanıcı ve slot bazında kilitler.
- **Günlük doğrulama:** canlı işlemleri kayıt sırasıyla yeniden oynatarak sonuçları kontrol etme.
- **Web arayüzü:** dosya yükleme, parametre seçimi, işçi zaman çizelgesi, sıralanabilir sonuç tablosu, zamanda gezinme ve dört politikayı karşılaştırma.
- **JSONL çıktısı:** simülasyon sonuçlarını ve canlı işlem günlüğünü indirme veya komut satırından kaydetme.

## Kullanılan teknolojiler

| Bölüm | Teknoloji |
| --- | --- |
| İş kuralları ve zamanlama | C#, .NET 8 |
| Web sunucusu | ASP.NET Core MVC |
| Arayüz | Razor, HTML, CSS, JavaScript, Fetch API |
| Veri biçimleri | JSON ve JSON Lines (JSONL) |
| Eş zamanlılık | Thread, Monitor, ConcurrentQueue, ConcurrentDictionary, Interlocked |
| Otomatik testler | xUnit, Microsoft.NET.Test.Sdk |
| Sürekli doğrulama | GitHub Actions: Windows ve Ubuntu |

Zamanlama ve rezervasyon kuralları `KayitHaftasi.Core` içinde çalışır. Web ve komut satırı aynı çekirdeği kullanır. Veritabanı gerekmez; her çalıştırma yeni bir rezervasyon defteriyle başlar.

## Kurulum

Bilgisayarda **.NET 8 SDK** ve uygulamayı çalıştıracak **.NET 8 / ASP.NET Core çalışma zamanları** bulunmalıdır. .NET 8 SDK kurulumu bu çalışma zamanlarını da içerir.

```sh
git clone https://github.com/burakalp20/kayit-haftasi-rezervasyon-sunucusu.git
cd kayit-haftasi-rezervasyon-sunucusu
dotnet restore KayitHaftasiRezervasyon/KayitHaftasiRezervasyon.sln
```

Visual Studio kullanıyorsanız `KayitHaftasiRezervasyon/KayitHaftasiRezervasyon.sln` çözümünü açın. Web için `KayitHaftasi.Web` projesini başlangıç projesi seçip `http` profiliyle çalıştırın.

## Web arayüzünü çalıştırma

Depo kökünde:

```sh
dotnet run --project KayitHaftasi.Web --launch-profile http
```

Tarayıcıda [http://localhost:5219](http://localhost:5219) adresini açın. Windows'ta aynı işlem için `web-baslat.bat` dosyasını da çalıştırabilirsiniz.

1. **Örnek dosyaları yükle** düğmesine basın veya başlangıç JSON'u ile talep JSONL'sini seçin.
2. Başlangıç dosyasındaki ayarları kullanın; farklı değerler denemek için **Ayarları elle değiştir** seçeneğini açın.
3. **Simülasyonu çalıştır** ile sonuçları ve işçi zaman çizelgesini inceleyin.
4. **Dört politikayı karşılaştır** ile aynı girdinin ölçülerini ve değişen kararlarını karşılaştırın.
5. **Anı incele** ile seçilen milisaniyedeki hazır kuyruğu, işçileri ve slot sahiplerini görün.
6. **Canlı modu başlat** ile gerçek işçileri çalıştırın; ilerlemeyi, günlük doğrulamasını ve tekrarların sonuçlarını izleyin.

Sunucu açık kaldığı sürece arayüz kullanılabilir. Terminalde `Ctrl+C` ile durdurulur.

## Komut satırından çalıştırma

### Windows / PowerShell

```powershell
# Simülasyon sonucu: her talep için bir satır, en sonda özet.
.\calistir.bat ornekler\gun6-baslangic.json ornekler\gun6-talepler.jsonl > sonuc.jsonl

# Canlı mod: uygulama sırasına göre işlem günlüğü.
.\calistir.bat ornekler\gun6-baslangic.json ornekler\gun6-talepler.jsonl --canli > gunluk.jsonl
```

### Linux / macOS / Git Bash

```sh
./calistir.sh ornekler/gun6-baslangic.json ornekler/gun6-talepler.jsonl > sonuc.jsonl
./calistir.sh ornekler/gun6-baslangic.json ornekler/gun6-talepler.jsonl --canli > gunluk.jsonl
```

ZIP üzerinden indirdiyseniz betiğe çalıştırma izni vermek için `chmod +x calistir.sh` kullanın; alternatif olarak `sh ./calistir.sh ...` çağrısı yapılabilir.

Betikler uygulamayı derler ve çalıştırır. Derleme ve hata iletileri standart hata kanalına, JSONL kayıtları standart çıktı kanalına yazılır. Boşluk içeren dosya yollarını çift tırnak içine alın. `>` yönlendirmesi aynı adlı çıktı dosyasının üzerine yazar.

## Girdi ve çıktı biçimleri

**Başlangıç dosyası (`.json`):** politika, işçi sayısı, kuantum, bağlam ve yaşlanma süreleri ile roller, kaynaklar ve kullanıcıları içerir. Tam örnek: [gun6-baslangic.json](ornekler/gun6-baslangic.json).

**Talep dosyası (`.jsonl`):** her satır ayrı bir JSON nesnesidir. Talep numarası 1'den başlayan dosya satır sırasıdır. Örnek bir rezervasyon:

```json
{"varis_ms":0,"islem_ms":50,"tur":"rezervasyon","kullanici":"u1","kaynak":"ODA-1","slot":1}
```

**Simülasyon çıktısı:** talep numarasına göre sıralanır. `RED` sonuçlarında hata kodu bulunur; son kayıt genel özettir. Tam örnek: [gun6-beklenen.jsonl](ornekler/gun6-beklenen.jsonl).

```json
{"no":1,"isci":2,"baslama_ms":0,"bitis_ms":105,"bekleme_ms":55,"durum":"TAMAM"}
```

**Canlı günlük:** her talebin uygulama sırasını, numarasını, işçisini ve kararını içerir. Simülasyondaki özet satırı bu biçimde bulunmaz.

```json
{"sira":1,"no":2,"isci":2,"durum":"TAMAM"}
```

## Çalışma mantığı

| Politika | Hazır kuyruktan seçim |
| --- | --- |
| FCFS | En erken varış; eşitlikte küçük talep numarası |
| SJF | En kısa işlem süresi; eşitlikte varış ve talep numarası |
| ONCELIK | En yüksek etkin öncelik; eşitlikte varış ve talep numarası |
| RR | Kuyruğun başı; en fazla kuantum kadar çalışma |

Etkin öncelik, `rol önceliği + (seçim zamanı - varış zamanı) / yaşlanma süresi` ile tam sayı olarak hesaplanır. İlk üç politika kesintisizdir. RR'de bitmeyen talep kuyruğa döner.

Her olay anında önce biten parçalar ve tamamlanan işlemler, sonra yeni gelişler, ardından RR dönüşleri işlenir. Boş işçilere numara sırasıyla atama yapılır. Rezervasyon etkisi talebin bütün işi bittiğinde uygulanır; aynı anda biten talepler numara sırasıyla sonuçlanır.

Bekleme süresi `bitiş - varış - işlem süresi` olarak hesaplanır. Bağlam değişimi beklemeye dahildir. Sonuçtaki işçi, talebin son parçasını çalıştıran işçidir.

Canlı modda talepler numara sırasındaki ortak kuyruktan alınır. Simülasyonun varış zamanları, politika, kuantum, bağlam ve yaşlanma ayarları uygulanmaz. İşlem süresi kadar gerçek beklemenin ardından kullanıcı ve hedef slot kilitleri alınır. Kilitler kullanıcı, kaynak adı ve slot numarası sırasıyla alınarak döngüsel bekleme önlenir; `finally` içinde ters sırada bırakılır. Bekleme boyunca bu kilitler tutulmaz.

Canlı sonuçlar iş parçacıklarının çalışma sırasına göre değişebilir. Doğruluk, her talebin tam bir kez kaydedilmesi ve günlüğün sırayla yeniden oynatılmasında aynı kararların elde edilmesiyle denetlenir.

## Proje yapısı

```text
KayitHaftasi.Core/
  Canli/             Gerçek işçiler ve günlük doğrulama
  DosyaIslemleri/     JSON/JSONL okuyucuları ve çıktı yazıcıları
  Modeller/          Girdi, çalışma durumu ve sonuç modelleri
  Rezervasyon/       Sahiplik, kota, paket ve kilit yönetimi
  Simulasyon/        Olay döngüsü, politika seçimi ve zamanda gezinme
KayitHaftasi.Cli/     Komut satırı giriş noktası
KayitHaftasi.Web/     MVC sunucusu, Razor ekranı, CSS ve JavaScript
KayitHaftasi.Tests/   Birim ve bütünleşme testleri
KayitHaftasiRezervasyon/
  KayitHaftasiRezervasyon.sln
ornekler/            Örnek girdiler ve beklenen sonuçlar
  ozel/              Kota, paket atomikliği ve eşit bitiş senaryoları
.github/workflows/   Windows ve Ubuntu doğrulama iş akışı
calistir.bat         Windows CLI betiği
calistir.sh          Shell CLI betiği
web-baslat.bat       Windows Web başlatma betiği
```

## Testler

```sh
dotnet test KayitHaftasiRezervasyon/KayitHaftasiRezervasyon.sln --configuration Release
```

Testler zamanlama sırasını, kuantum ve bağlam değişimini, rezervasyon kurallarını, hata önceliklerini, paket atomikliğini, eş zamanlı kota/slot erişimini, günlük doğrulamasını ve Web sınır durumlarını kapsar.

Sekiz talepli RR örneğinin beklenen özeti:

| Ölçü | Değer |
| --- | --- |
| Toplam süre | 105 ms |
| Toplam bekleme | 225 ms |
| En uzun bekleme | 55 ms |
| Bağlam değişimi | 9 |
| Kabul / ret | 5 / 3 |

Ek senaryoların açıklamaları [ornekler/ozel/README.md](ornekler/ozel/README.md) dosyasındadır. GitHub Actions, Windows ve Ubuntu üzerinde testleri ve örnek CLI çıktısını denetler.

## Kullanım notları

- Dosyalar bellekte işlenir; çalıştırmalar arasında rezervasyon durumu saklanmaz.
- Büyük girdilerde kapasite bellek, işlemci ve canlı modda oluşturulabilecek iş parçacığı sayısıyla sınırlıdır.
- Zamanda gezinme, seçilen görüntüyü elde etmek için simülasyonu yeniden çalıştırır.
- Web arayüzü yerel kullanım ve proje gösterimi için hazırlanmıştır; kullanıcı oturumu ve kalıcı veritabanı içermez.
