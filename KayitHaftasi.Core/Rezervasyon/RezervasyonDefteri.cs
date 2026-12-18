using KayitHaftasi.Core.Modeller;
using System.Collections.Concurrent;

namespace KayitHaftasi.Core.Rezervasyon
{
    // K7-K9: Kullanıcı ve slot kilitleriyle korunan, çalıştırmaya özel rezervasyon durumu.
    public sealed class RezervasyonDefteri
    {
        private readonly Dictionary<string, int> kullaniciKotalari = new(StringComparer.Ordinal);
        private readonly Dictionary<string, int> kaynakSlotSayilari = new(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, int> kullanilanKotalar = new(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<(string KaynakId, int SlotNumarasi), string> sahipler = new();
        private readonly Dictionary<string, object> kullaniciKilitleri = new(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<(string KaynakId, int SlotNumarasi), object> slotKilitleri = new();

        public RezervasyonDefteri(BaslangicVerisi baslangic)
        {
            ArgumentNullException.ThrowIfNull(baslangic);
            foreach (Kullanici kullanici in baslangic.Kullanicilar)
            {
                if (!baslangic.Roller.TryGetValue(kullanici.RolAdi, out Rol? rol) || rol.Kota < 0)
                {
                    throw new ArgumentException("Kullanıcının rolü tanımlı, kotası sıfır veya pozitif olmalıdır.", nameof(baslangic));
                }
                kullaniciKotalari.Add(kullanici.Id, rol.Kota);
                kullanilanKotalar[kullanici.Id] = 0;
                kullaniciKilitleri.Add(kullanici.Id, new object());
            }
            foreach (Kaynak kaynak in baslangic.Kaynaklar)
            {
                if (kaynak.SlotSayisi < 1)
                {
                    throw new ArgumentException("Kaynağın en az bir slotu olmalıdır.", nameof(baslangic));
                }
                kaynakSlotSayilari.Add(kaynak.Id, kaynak.SlotSayisi);
            }
        }

        // Null başarıdır; hata kodu dönerse defterde hiçbir değişiklik yapılmaz.
        public HataKodu? Uygula(Talep talep)
        {
            return UygulaVeKaydet(talep, null);
        }

        // Simülasyon gözlemcisi tek iş parçacığında, olay tamamlandıktan sonra çağırır.
        internal IReadOnlyDictionary<(string KaynakId, int SlotNumarasi), string> SahiplikleriKopyala()
        {
            return new Dictionary<(string KaynakId, int SlotNumarasi), string>(sahipler);
        }

        // Günlük sıra numarası, çakışan işlemlerin kilitleri bırakılmadan alınır.
        // Bildirim yalnızca iç günlük yazımı içindir; dış arayüz kodu burada çağrılmaz.
        internal HataKodu? UygulaVeKaydet(Talep talep, Action<HataKodu?>? kaydet)
        {
            ArgumentNullException.ThrowIfNull(talep);
            List<object> kilitler = new List<object>();
            if (kullaniciKilitleri.TryGetValue(talep.KullaniciId, out object? kullaniciKilidi))
            {
                kilitler.Add(kullaniciKilidi);
            }
            // Her işlem önce kullanıcı, sonra kaynak adı ve slot numarası artan kilitleri alır.
            // Tekrarlanan paket hedefleri aynı kilidin iki kez alınmasına yol açmaz.
            IEnumerable<(string KaynakId, int SlotNumarasi)> hedefler = talep.SlotIstekleri
                .Select(slot => (slot.KaynakId, slot.SlotNumarasi)).Distinct()
                .OrderBy(slot => slot.KaynakId, StringComparer.Ordinal).ThenBy(slot => slot.SlotNumarasi);
            foreach ((string KaynakId, int SlotNumarasi) hedef in hedefler)
            {
                kilitler.Add(slotKilitleri.GetOrAdd(hedef, _ => new object()));
            }
            int alinanKilitSayisi = 0;
            try
            {
                foreach (object kilit in kilitler)
                {
                    Monitor.Enter(kilit);
                    alinanKilitSayisi++;
                }
                HataKodu? sonuc = KilitAltindaUygula(talep);
                kaydet?.Invoke(sonuc);
                return sonuc;
            }
            finally
            {
                // Hata durumunda da kilitler ters sırada bırakılır.
                for (int indeks = alinanKilitSayisi - 1; indeks >= 0; indeks--)
                {
                    Monitor.Exit(kilitler[indeks]);
                }
            }
        }

        private HataKodu? KilitAltindaUygula(Talep talep)
        {
            ArgumentNullException.ThrowIfNull(talep);
            if (!Enum.IsDefined(talep.Tur))
            {
                throw new ArgumentOutOfRangeException(nameof(talep), "Tanımsız talep türü.");
            }
            IReadOnlyList<SlotIstegi> slotlar = talep.SlotIstekleri;
            if (talep.Tur == TalepTuru.PAKET)
            {
                // Paket biçimi, kullanıcı ve kaynak aramasından önce kontrol edilir.
                HashSet<(string KaynakId, int SlotNumarasi)> benzersizSlotlar = new();
                if (slotlar.Count < 2 || slotlar.Count > 3)
                {
                    return HataKodu.GECERSIZ_PAKET;
                }
                foreach (SlotIstegi slot in slotlar)
                {
                    if (!benzersizSlotlar.Add((slot.KaynakId, slot.SlotNumarasi)))
                    {
                        return HataKodu.GECERSIZ_PAKET;
                    }
                }
            }
            else if (slotlar.Count != 1)
            {
                // Dosya okuyucu tekil işlemlerde bir slot üretir; API yanlış kullanımını yakalar.
                throw new ArgumentException("Rezervasyon ve iptal tek slot içermelidir.", nameof(talep));
            }

            if (!kullaniciKotalari.TryGetValue(talep.KullaniciId, out int kota))
            {
                return HataKodu.BULUNAMADI;
            }
            // Bütün hedeflerin varlığı kontrol edilmeden doluluk kararına geçilmez.
            foreach (SlotIstegi slot in slotlar)
            {
                if (!kaynakSlotSayilari.TryGetValue(slot.KaynakId, out int slotSayisi) ||
                    slot.SlotNumarasi < 1 || slot.SlotNumarasi > slotSayisi)
                {
                    return HataKodu.BULUNAMADI;
                }
            }
            if (talep.Tur == TalepTuru.IPTAL)
            {
                SlotIstegi slot = slotlar[0];
                (string KaynakId, int SlotNumarasi) anahtar = (slot.KaynakId, slot.SlotNumarasi);
                if (!sahipler.TryGetValue(anahtar, out string? sahip) ||
                    !StringComparer.Ordinal.Equals(sahip, talep.KullaniciId))
                {
                    return HataKodu.SAHIP_DEGIL;
                }
                sahipler.TryRemove(anahtar, out _);
                kullanilanKotalar[talep.KullaniciId] = checked(kullanilanKotalar[talep.KullaniciId] - 1);
                return null;
            }
            foreach (SlotIstegi slot in slotlar)
            {
                if (sahipler.ContainsKey((slot.KaynakId, slot.SlotNumarasi)))
                {
                    return HataKodu.SLOT_DOLU;
                }
            }
            int kullanilanKota = kullanilanKotalar[talep.KullaniciId];
            // Toplama taşması yerine kalan kapasiteyi karşılaştırır.
            if (slotlar.Count > kota - kullanilanKota)
            {
                return HataKodu.KOTA_DOLU;
            }
            // Tüm kontroller geçti: paket ya bütünüyle uygulanır ya hiç uygulanmaz.
            foreach (SlotIstegi slot in slotlar)
            {
                sahipler[(slot.KaynakId, slot.SlotNumarasi)] = talep.KullaniciId;
            }
            kullanilanKotalar[talep.KullaniciId] = checked(kullanilanKota + slotlar.Count);
            return null;
        }
    }
}
