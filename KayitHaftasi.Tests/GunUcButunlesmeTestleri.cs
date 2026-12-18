using System.IO;
using KayitHaftasi.Core.DosyaIslemleri;
using KayitHaftasi.Core.Modeller;
using KayitHaftasi.Core.Simulasyon;
using Xunit;

namespace KayitHaftasi.Tests
{
    // Dosya okuyucularından olay döngüsüne kadar Gün 3 akışını doğrular.
    public class GunUcButunlesmeTestleri
    {
        [Fact]
        public void DosyadanSimulasyona_UcTalepTuruDogruZamanlanmali()
        {
            string baslangicYolu = Path.GetTempFileName();
            string talepYolu = Path.GetTempFileName();

            try
            {
                // Bu senaryo FCFS ve sıfır bağlam süresi için hazırlanmıştır.
                string baslangicMetni = """
                    {"politika":"FCFS","isci_sayisi":2,"kuantum_ms":20,
                     "baglam_ms":0,"yaslanma_ms":50,
                     "roller":{"OGRENCI":{"oncelik":1,"kota":2}},
                     "kaynaklar":[{"id":"LAB-1","slot_sayisi":2}],
                     "kullanicilar":[{"id":"u1","rol":"OGRENCI"}]}
                    """;
                string[] talepSatirlari =
                {
                    """
                    {"varis_ms":0,"islem_ms":10,"tur":"rezervasyon","kullanici":"u1","kaynak":"LAB-1","slot":1}
                    """,
                    """
                    {"varis_ms":5,"islem_ms":20,"tur":"paket","kullanici":"u1","kalemler":[{"kaynak":"LAB-1","slot":1},{"kaynak":"LAB-1","slot":2}]}
                    """,
                    """
                    {"varis_ms":10,"islem_ms":5,"tur":"iptal","kullanici":"u1","kaynak":"LAB-1","slot":1}
                    """
                };

                File.WriteAllText(baslangicYolu, baslangicMetni);
                File.WriteAllLines(talepYolu, talepSatirlari);
                BaslangicVerisi baslangic = BaslangicDosyasiOkuyucu.Oku(baslangicYolu);
                IReadOnlyList<Talep> talepler = TalepDosyasiOkuyucu.Oku(talepYolu);
                IReadOnlyList<TalepCalismaDurumu> sonuclar =
                    FcfsSimulasyonu.Calistir(talepler, baslangic.Parametreler.IsciSayisi);

                Assert.Equal(3, sonuclar.Count);
                long[] beklenenBaslamalar = { 0, 5, 10 };
                long[] beklenenBitisler = { 10, 25, 15 };
                int[] beklenenIsciler = { 1, 2, 1 };

                for (int indeks = 0; indeks < sonuclar.Count; indeks++)
                {
                    Assert.Same(talepler[indeks], sonuclar[indeks].Talep);
                    Assert.Equal<long?>(beklenenBaslamalar[indeks], sonuclar[indeks].BaslamaMs);
                    Assert.Equal<long?>(beklenenBitisler[indeks], sonuclar[indeks].BitisMs);
                    Assert.Equal<int?>(beklenenIsciler[indeks], sonuclar[indeks].SonIsciNumarasi);
                    Assert.Equal(0L, sonuclar[indeks].KalanIslemMs);
                }

                Assert.Equal(TalepTuru.PAKET, sonuclar[1].Talep.Tur);
                Assert.Equal(2, sonuclar[1].Talep.SlotIstekleri.Count);
                Assert.Equal(TalepTuru.IPTAL, sonuclar[2].Talep.Tur);
            }
            finally
            {
                File.Delete(baslangicYolu);
                File.Delete(talepYolu);
            }
        }

        [Fact]
        public void SonrakiOlay_TumAktifIscilerinEnErkenBitisiniSecmeli()
        {
            Talep[] talepler =
            {
                TalepOlustur(1, 30),
                TalepOlustur(2, 10),
                TalepOlustur(3, 20)
            };
            SimulasyonDurumu durum = new SimulasyonDurumu(talepler, 3);
            durum.GelenTalepleriKuyrugaEkle();
            durum.BosIscilereFcfsAtamasiYap();

            Assert.Equal<long?>(10L, durum.SonrakiOlayZamaniniBul());
            durum.SaatMs = 10;
            Assert.Equal(2, Assert.Single(durum.BitenFcfsTalepleriniIsle()).Talep.Numara);
            Assert.Equal<long?>(20L, durum.SonrakiOlayZamaniniBul());
            durum.SaatMs = 20;
            Assert.Equal(3, Assert.Single(durum.BitenFcfsTalepleriniIsle()).Talep.Numara);
            Assert.Equal<long?>(30L, durum.SonrakiOlayZamaniniBul());
            durum.SaatMs = 30;
            Assert.Equal(1, Assert.Single(durum.BitenFcfsTalepleriniIsle()).Talep.Numara);
            Assert.Null(durum.SonrakiOlayZamaniniBul());
        }

        [Fact]
        public void FazlaIsci_TalebiBirdenFazlaCalistirmamali()
        {
            Talep[] talepler = { TalepOlustur(1, 3) };
            TalepCalismaDurumu sonuc = Assert.Single(FcfsSimulasyonu.Calistir(talepler, 4));
            Assert.Equal<int?>(1, sonuc.SonIsciNumarasi);
            Assert.Equal<long?>(0L, sonuc.BaslamaMs);
            Assert.Equal<long?>(3L, sonuc.BitisMs);
        }

        // İşçilerin bitiş sırasını sınamak için sıfır anında gelen talep hazırlar.
        private static Talep TalepOlustur(int numara, int islemMs)
        {
            return new Talep
            {
                Numara = numara,
                VarisMs = 0,
                IslemMs = islemMs,
                Tur = TalepTuru.REZERVASYON,
                KullaniciId = "u1",
                SlotIstekleri = new SlotIstegi[]
                {
                    new SlotIstegi { KaynakId = "LAB-1", SlotNumarasi = 1 }
                }
            };
        }
    }
}
