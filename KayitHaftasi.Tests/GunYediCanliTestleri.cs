using System.Text.Json;
using KayitHaftasi.Core.Canli;
using KayitHaftasi.Core.DosyaIslemleri;
using KayitHaftasi.Core.Modeller;
using KayitHaftasi.Core.Rezervasyon;

namespace KayitHaftasi.Tests
{
    public class GunYediCanliTestleri
    {
        [Fact]
        public void TekIsci_NumaraSirasiVarisVePolitikadanBagimsiz()
        {
            BaslangicVerisi baslangic = Baslangic(1, 3);
            Talep[] talepler = { TalepOlustur(3, "u1", 3, 1, 999999),
                TalepOlustur(1, "u1", 1, 20, 888888), TalepOlustur(2, "u1", 2, 1, 0) };
            CanliSonuc sonuc = CanliCalistirici.Calistir(baslangic, talepler);
            Assert.Equal(new int[] { 1, 2, 3 }, sonuc.Gunluk.Select(kayit => kayit.Numara));
            Assert.All(sonuc.Gunluk, kayit => Assert.Equal(1, kayit.Isci));
            Assert.True(sonuc.Dogrulama.Gecerli);
            Assert.True(sonuc.GecenSureMs >= 20, "Gerçek işlem beklemesi atlanmamalı.");
        }

        [Theory]
        [InlineData(2)]
        [InlineData(4)]
        [InlineData(8)]
        public void AyniSlotYarisi_YalnizcaBirKabulVeTamGunluk(int isciSayisi)
        {
            BaslangicVerisi baslangic = Baslangic(isciSayisi, 40);
            Talep[] talepler = Enumerable.Range(1, 40)
                .Select(numara => TalepOlustur(numara, numara % 2 == 0 ? "u1" : "u2", 1)).ToArray();
            for (int tekrar = 0; tekrar < 3; tekrar++)
            {
                CanliSonuc sonuc = CanliCalistirici.Calistir(baslangic, talepler);
                Assert.True(sonuc.Dogrulama.Gecerli, sonuc.Dogrulama.Aciklama);
                Assert.Equal(40, sonuc.Gunluk.Select(kayit => kayit.Numara).Distinct().Count());
                Assert.Single(sonuc.Gunluk.Where(kayit => kayit.Durum == TalepSonucDurumu.TAMAM));
                Assert.All(sonuc.Gunluk.Where(kayit => kayit.Durum == TalepSonucDurumu.RED),
                    kayit => Assert.Equal(HataKodu.SLOT_DOLU, kayit.Kod));
                Assert.All(sonuc.Gunluk, kayit => Assert.InRange(kayit.Isci, 1, isciSayisi));
            }
        }

        [Fact]
        public void AyniKullaniciFarkliSlotlar_KotaAsilmaz()
        {
            CanliSonuc sonuc = CanliCalistirici.Calistir(Baslangic(8, 2),
                Enumerable.Range(1, 40).Select(numara => TalepOlustur(numara, "u1", numara)).ToArray());
            Assert.True(sonuc.Dogrulama.Gecerli);
            Assert.Equal(2, sonuc.Gunluk.Count(kayit => kayit.Durum == TalepSonucDurumu.TAMAM));
            Assert.All(sonuc.Gunluk.Where(kayit => kayit.Durum == TalepSonucDurumu.RED),
                kayit => Assert.Equal(HataKodu.KOTA_DOLU, kayit.Kod));
        }

        [Fact]
        public async Task TersSiraliPaketler_DeadlockOlmadanBiter()
        {
            Talep[] talepler = Enumerable.Range(1, 80).Select(numara => new Talep
            {
                Numara = numara, VarisMs = 0, IslemMs = 1, Tur = TalepTuru.PAKET,
                KullaniciId = numara % 2 == 0 ? "u1" : "u2",
                SlotIstekleri = numara % 2 == 0 ? new[] { Slot(1), Slot(2) } : new[] { Slot(2), Slot(1) }
            }).ToArray();
            CanliSonuc sonuc = await Task.Run(() => CanliCalistirici.Calistir(Baslangic(8, 2), talepler))
                .WaitAsync(TimeSpan.FromSeconds(10));
            Assert.True(sonuc.Dogrulama.Gecerli);
            Assert.Single(sonuc.Gunluk.Where(kayit => kayit.Durum == TalepSonucDurumu.TAMAM));
        }

        [Fact]
        public async Task BagimsizKritikBolgeler_GenelKilitOlmadanAyniAndaIlerler()
        {
            RezervasyonDefteri defter = new RezervasyonDefteri(Baslangic(2, 2));
            using ManualResetEventSlim ilkIslemIceride = new ManualResetEventSlim(false);
            using ManualResetEventSlim ilkIslemiBirak = new ManualResetEventSlim(false);
            Task ilkIslem = Task.Run(() => defter.UygulaVeKaydet(TalepOlustur(1, "u1", 1), _ =>
            {
                ilkIslemIceride.Set();
                if (!ilkIslemiBirak.Wait(TimeSpan.FromSeconds(10)))
                {
                    throw new TimeoutException("Test kilit bırakma sinyalini alamadı.");
                }
            }));
            try
            {
                Assert.True(ilkIslemIceride.Wait(TimeSpan.FromSeconds(5)));
                // İlk işlem kendi kilitlerini tutarken bağımsız işlem bitmeli.
                HataKodu? sonuc = await Task.Run(() => defter.Uygula(TalepOlustur(2, "u2", 2)))
                    .WaitAsync(TimeSpan.FromSeconds(5));
                Assert.Null(sonuc);
                Assert.False(ilkIslem.IsCompleted);
            }
            finally
            {
                ilkIslemiBirak.Set();
                await ilkIslem.WaitAsync(TimeSpan.FromSeconds(5));
            }
        }

        [Fact]
        public async Task KayitHatasi_KilitleriSerbestBirakir()
        {
            RezervasyonDefteri defter = new RezervasyonDefteri(Baslangic(1, 2));
            Assert.Throws<InvalidOperationException>(() => defter.UygulaVeKaydet(TalepOlustur(1, "u1", 1),
                _ => throw new InvalidOperationException("Test hatası")));
            Task<HataKodu?> sonraki = Task.Run(() => defter.Uygula(TalepOlustur(2, "u1", 1)));
            HataKodu? sonuc = await sonraki.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(HataKodu.SLOT_DOLU, sonuc);
        }

        [Fact]
        public void IsciHatasi_CagirandaGorunur()
        {
            Talep hatali = new Talep { Numara = 1, IslemMs = 1, KullaniciId = "u1",
                Tur = (TalepTuru)999, SlotIstekleri = new[] { Slot(1) } };
            Assert.Throws<AggregateException>(() => CanliCalistirici.Calistir(Baslangic(2, 2), new[] { hatali }));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void GecersizIsciSayisi_Reddedilir(int isciSayisi)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CanliCalistirici.Calistir(Baslangic(isciSayisi, 2), Array.Empty<Talep>()));
        }

        [Fact]
        public void BosGirdi_BosVeGecerliGunluk()
        {
            CanliSonuc sonuc = CanliCalistirici.Calistir(Baslangic(3, 2), Array.Empty<Talep>());
            Assert.Empty(sonuc.Gunluk);
            Assert.True(sonuc.Dogrulama.Gecerli);
            using StringWriter yazici = new StringWriter();
            IslemGunluguYazici.Yaz(yazici, sonuc.Gunluk);
            Assert.Equal(string.Empty, yazici.ToString());
        }

        [Fact]
        public void TekrarCalistirma_YeniDefterKullanir_JsonlDogruAlanlariIcerir()
        {
            for (int tekrar = 0; tekrar < 2; tekrar++)
            {
                CanliSonuc sonuc = CanliCalistirici.Calistir(Baslangic(1, 2),
                    new[] { TalepOlustur(1, "u1", 1), TalepOlustur(2, "u2", 1) });
                Assert.Equal(TalepSonucDurumu.TAMAM, sonuc.Gunluk[0].Durum);
                using StringWriter yazici = new StringWriter();
                IslemGunluguYazici.Yaz(yazici, sonuc.Gunluk);
                string[] satirlar = yazici.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
                Assert.Equal(2, satirlar.Length);
                for (int indeks = 0; indeks < satirlar.Length; indeks++)
                {
                    using JsonDocument belge = JsonDocument.Parse(satirlar[indeks]);
                    JsonElement kok = belge.RootElement;
                    Assert.Equal(indeks + 1, kok.GetProperty("sira").GetInt32());
                    Assert.Equal(indeks + 1, kok.GetProperty("no").GetInt32());
                    Assert.Equal(1, kok.GetProperty("isci").GetInt32());
                    Assert.Equal(indeks == 0 ? "TAMAM" : "RED", kok.GetProperty("durum").GetString());
                    Assert.Equal(indeks == 1, kok.TryGetProperty("kod", out _));
                    Assert.False(kok.TryGetProperty("ozet", out _));
                }
            }
        }

        [Theory]
        [InlineData("eksik")]
        [InlineData("tekrar")]
        [InlineData("sira")]
        [InlineData("isci")]
        [InlineData("tanimsiz")]
        [InlineData("durum")]
        [InlineData("kod")]
        public void BozulmusGunluk_Reddedilir(string bozulma)
        {
            BaslangicVerisi baslangic = Baslangic(1, 2);
            Talep[] talepler = { TalepOlustur(1, "u1", 1), TalepOlustur(2, "u2", 1) };
            List<IslemGunluguKaydi> gunluk = CanliCalistirici.Calistir(baslangic, talepler).Gunluk.ToList();
            switch (bozulma)
            {
                case "eksik": gunluk.RemoveAt(1); break;
                case "tekrar": gunluk[1] = gunluk[1] with { Numara = 1 }; break;
                case "sira": gunluk[1] = gunluk[1] with { Sira = 3 }; break;
                case "isci": gunluk[1] = gunluk[1] with { Isci = 2 }; break;
                case "tanimsiz": gunluk[1] = gunluk[1] with { Numara = 99 }; break;
                case "durum": gunluk[1] = gunluk[1] with { Durum = TalepSonucDurumu.TAMAM }; break;
                case "kod": gunluk[1] = gunluk[1] with { Kod = HataKodu.KOTA_DOLU }; break;
            }
            Assert.False(GunlukDogrulayici.Dogrula(baslangic, talepler, gunluk).Gecerli);
        }

        [Fact]
        public void KarisikIslemler_HerCalistirmadaYenidenOynatilabilir()
        {
            Talep[] talepler = Enumerable.Range(1, 120).Select(numara => new Talep
            {
                Numara = numara, IslemMs = 1 + numara % 3, KullaniciId = numara % 2 == 0 ? "u1" : "u2",
                Tur = numara % 3 == 0 ? TalepTuru.IPTAL : numara % 3 == 1 ? TalepTuru.PAKET : TalepTuru.REZERVASYON,
                SlotIstekleri = numara % 3 == 1 ? new[] { Slot(numara % 8 + 1), Slot((numara + 1) % 8 + 1) }
                    : new[] { Slot(numara % 8 + 1) }
            }).ToArray();
            for (int tekrar = 0; tekrar < 5; tekrar++)
            {
                CanliSonuc sonuc = CanliCalistirici.Calistir(Baslangic(8, 3), talepler);
                Assert.True(sonuc.Dogrulama.Gecerli, sonuc.Dogrulama.Aciklama);
                Assert.Equal(120, sonuc.Gunluk.Count);
                Assert.Equal(Enumerable.Range(1, 120), sonuc.Gunluk.Select(kayit => kayit.Sira));
            }
        }

        private static SlotIstegi Slot(int numara) => new SlotIstegi { KaynakId = "LAB-1", SlotNumarasi = numara };
        private static Talep TalepOlustur(int numara, string kullanici, int slot, int sure = 1, long varis = 0) =>
            new Talep { Numara = numara, VarisMs = varis, IslemMs = sure, KullaniciId = kullanici,
                Tur = TalepTuru.REZERVASYON, SlotIstekleri = new[] { Slot(slot) } };
        private static BaslangicVerisi Baslangic(int isciler, int kota) => new BaslangicVerisi
        {
            Parametreler = new CalismaParametreleri { Politika = ZamanlamaPolitikasi.SJF,
                IsciSayisi = isciler, KuantumMs = 1, BaglamMs = 99999, YaslanmaMs = 1 },
            Roller = new Dictionary<string, Rol> { ["ROL"] = new Rol { Ad = "ROL", Kota = kota, Oncelik = 1 } },
            Kullanicilar = new[] { new Kullanici { Id = "u1", RolAdi = "ROL" }, new Kullanici { Id = "u2", RolAdi = "ROL" } },
            Kaynaklar = new[] { new Kaynak { Id = "LAB-1", SlotSayisi = 40 } }
        };
    }
}
