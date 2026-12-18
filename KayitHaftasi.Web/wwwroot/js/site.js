"use strict";
(() => {
    const form = document.getElementById("simulasyon-formu");
    if (!form) return;
    const al = (kimlik) => document.getElementById(kimlik);
    let ornekBaslangic = null;
    let ornekTalepler = null;
    let sonuc = null;
    let siralama = { alan: "numara", yon: 1 };
    let istekNumarasi = 0;
    let etkinIstek = null;
    let sonGirdi = null, karsilastirma = null, canliJsonl = "", anIstek = null;
    let tabloSayfa = 0, isciSayfa = 0, slotSayfa = 0, degisenSayfa = 0;
    let slotlar = [], canliGecmis = [];
    const degisenler = new Set();

    const zamanAlanlari = new Set(["varisMs", "baslamaMs", "bitisMs", "beklemeMs", "atamaMs",
        "toplamSureMs", "toplamBeklemeMs", "enUzunBeklemeMs", "anMs"]);
    // Sunucu uzun zamanları metin taşır; yalnız bu alanlar kesin BigInt olur.
    function yanitiOku(metin) {
        return JSON.parse(metin, (alan, deger) => zamanAlanlari.has(alan) ? BigInt(deger) : deger);
    }
    const kucukZaman = (sol, sag) => sol < sag ? sol : sag;
    const buyukZaman = (sol, sag) => sol > sag ? sol : sag;
    function zamanGirisi(kimlik) {
        const metin = al(kimlik).value;
        if (!/^\d+$/.test(metin)) throw new Error("Zaman alanına sıfır veya pozitif tam sayı yazın.");
        return BigInt(metin);
    }
    // Sadece çizim yüzdesi Number'a dönüşür; mutlak zamanlar yuvarlanmaz.
    const yuzde = (fark, sure) => Number(fark * 1000000n / sure) / 10000;
    function kaydiriciyiEsitle() {
        const toplam = sonuc.ozet.toplamSureMs;
        const an = zamanGirisi("an-ms");
        al("an-kaydir").value = toplam === 0n ? "0" : String(an * BigInt(al("an-kaydir").max) / toplam);
    }

    function bildir(metin, tur = "") {
        al("bildirim").textContent = metin;
        al("bildirim").className = "notice " + tur;
    }
    // Girdi değiştiğinde eski çalıştırmanın sonuçları yeni girdiye aitmiş gibi gösterilmez.
    function gecersizKil(ayniGirdi = false) {
        istekNumarasi++;
        etkinIstek?.abort(); anIstek?.abort();
        karsilastirma = null; degisenler.clear();
        al("karsilastirma").hidden = true; al("canli-panel").hidden = true;
        al("durdur").hidden = true;
        if (ayniGirdi !== true) { canliGecmis = []; al("canli-gecmis").replaceChildren(); }
        sonuc = null;
        al("sonuc-icerigi").hidden = true;
        al("bos-durum").hidden = false;
        al("calistir").disabled = false;
        al("calistir").textContent = "▶ Simülasyonu çalıştır";
        bildir("Girdiler hazır olduğunda simülasyonu çalıştırın.");
    }
    function dosyaAdlariniGoster() {
        al("baslangic-adi").textContent = al("baslangic-dosyasi").files[0]?.name ?? ornekBaslangic?.name ?? "Dosya seçilmedi";
        al("talep-adi").textContent = al("talep-dosyasi").files[0]?.name ?? ornekTalepler?.name ?? "Dosya seçilmedi";
    }
    function ayarlariGoster(ayarlar) {
        const eslesmeler = { politika: "politika", isci_sayisi: "isci", kuantum_ms: "kuantum", baglam_ms: "baglam", yaslanma_ms: "yaslanma" };
        for (const [alan, kimlik] of Object.entries(eslesmeler)) {
            if (ayarlar[alan] !== undefined) al(kimlik).value = ayarlar[alan];
        }
    }
    al("baslangic-dosyasi").addEventListener("change", async () => {
        gecersizKil(); ornekBaslangic = null; dosyaAdlariniGoster();
        const sira = istekNumarasi;
        const dosya = al("baslangic-dosyasi").files[0];
        if (!dosya) return;
        try {
            // Yalnızca form alanlarını doldurur; kurallar ve gerçek doğrulama sunucudadır.
            const ayarlar = JSON.parse(await dosya.text());
            if (sira === istekNumarasi) ayarlariGoster(ayarlar);
        } catch { bildir("Başlangıç dosyası JSON olarak okunamadı. Dosyanın içeriğini kontrol edin.", "error"); }
    });
    al("talep-dosyasi").addEventListener("change", () => { gecersizKil(); ornekTalepler = null; dosyaAdlariniGoster(); });
    al("ayarlari-degistir").addEventListener("change", () => {
        al("ayarlar").disabled = !al("ayarlari-degistir").checked;
        al("ayar-aciklamasi").textContent = al("ayarlari-degistir").checked
            ? "Aşağıdaki değerler bu çalıştırmada kullanılacak." : "Dosyanın içindeki ayarlar kullanılacak.";
        gecersizKil();
    });
    al("ayarlar").addEventListener("input", gecersizKil);
    al("ornek-yukle").addEventListener("click", async () => {
        gecersizKil();
        const sira = istekNumarasi;
        al("ornek-yukle").disabled = true;
        try {
            const yanit = await fetch("/api/simulasyon/ornek");
            if (!yanit.ok) throw new Error("Örnek dosyalar yüklenemedi.");
            const ornek = await yanit.json();
            if (sira !== istekNumarasi) return;
            al("baslangic-dosyasi").value = ""; al("talep-dosyasi").value = "";
            ornekBaslangic = new File([ornek.baslangicMetni], "ornek-baslangic.json", { type: "application/json" });
            ornekTalepler = new File([ornek.talepMetni], "ornek-talepler.jsonl", { type: "application/json" });
            ayarlariGoster(JSON.parse(ornek.baslangicMetni));
            al("ayarlari-degistir").checked = false; al("ayarlar").disabled = true;
            al("ayar-aciklamasi").textContent = "Dosyanın içindeki ayarlar kullanılacak.";
            dosyaAdlariniGoster();
            bildir("8 talepli örnek yüklendi. Round Robin ve 2 işçiyle çalıştırmaya hazır.");
        } catch (hata) { if (sira === istekNumarasi) bildir(hata.message, "error"); }
        finally { al("ornek-yukle").disabled = false; }
    });

    form.addEventListener("submit", async (olay) => {
        olay.preventDefault();
        const mod = olay.submitter?.value || "simulasyon";
        gecersizKil(true);
        const baslangic = al("baslangic-dosyasi").files[0] ?? ornekBaslangic;
        const talepler = al("talep-dosyasi").files[0] ?? ornekTalepler;
        if (!baslangic || !talepler) { bildir("Lütfen başlangıç ve talep dosyalarının ikisini de seçin.", "error"); al("bildirim").focus(); return; }
        const veri = new FormData();
        veri.append("BaslangicDosyasi", baslangic); veri.append("TalepDosyasi", talepler);
        veri.append("__RequestVerificationToken", form.querySelector('[name="__RequestVerificationToken"]').value);
        veri.append("AyarlariDegistir", al("ayarlari-degistir").checked);
        if (al("ayarlari-degistir").checked) {
            for (const [alan, kimlik] of Object.entries({ Politika: "politika", IsciSayisi: "isci", KuantumMs: "kuantum", BaglamMs: "baglam", YaslanmaMs: "yaslanma" })) veri.append(alan, al(kimlik).value);
        }
        veri.set("Mod", mod); sonGirdi = veri;
        const sira = istekNumarasi;
        etkinIstek = new AbortController();
        al("durdur").hidden = false;
        al("calistir").disabled = true; al("calistir").textContent = "Hesaplanıyor…";
        bildir("Talepler çalıştırılıyor, sonuçlar hazırlanıyor…", "pending");
        try {
            const yanit = await fetch("/api/simulasyon", { method: "POST", body: veri, signal: etkinIstek.signal });
            if (mod === "canli" && yanit.ok) {
                al("bos-durum").hidden = true; al("canli-panel").hidden = false;
                al("gunluk-indir").disabled = true; al("canli-dogrulama").textContent = "";
                const okuyucu = yanit.body.getReader(), cozumleyici = new TextDecoder();
                let kalan = "", tamamlandi = false;
                while (true) {
                    const parca = await okuyucu.read();
                    kalan += cozumleyici.decode(parca.value, {stream: !parca.done});
                    const satirlar = kalan.split("\n"); kalan = satirlar.pop();
                    for (const satir of satirlar) {
                        if (!satir.trim() || sira !== istekNumarasi) continue;
                        const kayit = JSON.parse(satir);
                        if (kayit.tur === "hata") throw new Error(kayit.mesaj);
                        al("canli-cubuk").max = Math.max(1, kayit.toplam); al("canli-cubuk").value = kayit.islenen;
                        al("canli-durum").textContent = `${kayit.islenen} / ${kayit.toplam} talep · ${kayit.gecenMs} ms`;
                        if (kayit.tur === "sonuc") {
                            tamamlandi = true; canliJsonl = kayit.jsonl; al("gunluk-indir").disabled = false;
                            al("canli-dogrulama").textContent = (kayit.dogrulama.gecerli ? "Doğrulandı: " : "Doğrulama başarısız: ") + kayit.dogrulama.aciklama;
                            canliGecmis.unshift([canliGecmis.length + 1, kayit.kabul, kayit.red, kayit.gecenMs]);
                            basitTablo("canli-gecmis", ["Çalışma", "Kabul", "Ret", "Süre (ms)"], canliGecmis.slice(0, 10));
                        }
                    }
                    if (parca.done) break;
                }
                if (!tamamlandi) throw new Error("Canlı bağlantı sonuç alınmadan kapandı.");
                bildir("Canlı çalışma tamamlandı; günlük yeniden yürütülerek denetlendi."); return;
            }
            const veriMetni = await yanit.text();
            let cevap;
            try { cevap = yanitiOku(veriMetni); } catch { throw new Error(yanit.status === 413 ? "Sunucu dosya boyutunu kabul etmedi." : "İstek tamamlanamadı. Sayfayı yenileyip tekrar deneyin."); }
            if (!yanit.ok) throw new Error(cevap.mesaj ?? "Simülasyon çalıştırılamadı.");
            if (sira !== istekNumarasi) return;
            if (mod === "karsilastirma") {
                karsilastirma = cevap; cevap.degisenTalepler.forEach(numara => degisenler.add(numara));
                karsilastirmayiGoster(); sonucuSec(cevap.sonuclar[0]);
            } else sonucuSec(cevap);
            al("bos-durum").hidden = true; al("sonuc-icerigi").hidden = false;
            al("durum-filtresi").value = "HEPSI"; al("yakinlastir").value = "1"; siralama = { alan: "numara", yon: 1 };
            sonucuGoster();
            bildir(sonuc.talepler.length === 0 ? "Dosyada talep yok. Boş çalıştırmanın ölçüleri sıfırdır." : sonuc.talepler.length + " talep işlendi. Sonuçlar ve zaman çizelgesi hazır.");
        } catch (hata) {
            if (sira === istekNumarasi && hata.name !== "AbortError") { bildir(hata.message || "Sunucuya ulaşılamadı.", "error"); al("bildirim").focus(); }
        } finally {
            if (sira === istekNumarasi) { al("durdur").hidden = true; al("calistir").disabled = false; al("calistir").textContent = "▶ Simülasyonu çalıştır"; }
        }
    });

    function eleman(tur, sinif, metin) {
        const dugum = document.createElement(tur);
        if (sinif) dugum.className = sinif;
        if (metin !== undefined) dugum.textContent = metin; // Dosya içeriği HTML olarak işlenmez.
        return dugum;
    }
    function sonucuGoster() {
        al("sonuc-basligi").textContent = sonuc.politika + " / Simülasyon tamamlandı";
        const ayarlar = sonuc.parametreler;
        al("kullanilan-ayarlar").textContent = ayarlar.isciSayisi + " işçi · Kuantum " + ayarlar.kuantumMs + " ms · Bağlam " + ayarlar.baglamMs + " ms · Yaşlanma " + ayarlar.yaslanmaMs + " ms";
        const ozet = sonuc.ozet;
        const olculer = [
            ["Toplam süre", ozet.toplamSureMs, "ms", ""], ["Toplam bekleme", ozet.toplamBeklemeMs, "ms", ""],
            ["En uzun bekleme", ozet.enUzunBeklemeMs, "ms", ""], ["Bağlam değişimi", ozet.baglamDegisimiSayisi, "kez", ""],
            ["Kabul edilen", ozet.kabulSayisi, "talep", "good"], ["Reddedilen", ozet.retSayisi, "talep", "bad"]
        ];
        al("olculer").replaceChildren();
        for (const [etiket, deger, birim, sinif] of olculer) {
            const kart = eleman("div", "metric " + sinif);
            kart.append(eleman("span", "metric-label", etiket), eleman("span", "metric-value", deger.toLocaleString("tr-TR")), eleman("span", "metric-unit", birim));
            al("olculer").append(kart);
        }
        cizelgeyiGoster(); tabloyuGoster();
    }
    function cizelgeyiGoster() {
        if (!sonuc) return;
        const kapsayici = al("cizelge");
        kapsayici.replaceChildren();
        kapsayici.style.minWidth = (620 * Number(al("yakinlastir").value)) + "px";
        let bas, son;
        try {
            bas = zamanGirisi("pencere-bas"); son = zamanGirisi("pencere-son");
            if (son <= bas) throw new Error("Çizelge bitişi başlangıçtan büyük olmalıdır.");
        } catch (hata) { al("parca-detayi").textContent = hata.message; return; }
        const sure = son - bas;
        const eksen = eleman("div", "axis");
        eksen.append(eleman("span", "", "ms"));
        const isaretler = eleman("div", "axis-track");
        for (let indeks = 0; indeks <= 5; indeks++) {
            const isaret = eleman("span", "", String(bas + sure * BigInt(indeks) / 5n));
            isaret.style.left = (indeks * 20) + "%"; isaretler.append(isaret);
        }
        eksen.append(isaretler); kapsayici.append(eksen);
        sayfalama("isci", isciSayfa, sonuc.parametreler.isciSayisi, 8);
        for (let isci = isciSayfa * 8 + 1; isci <= Math.min((isciSayfa + 1) * 8, sonuc.parametreler.isciSayisi); isci++) {
            const satir = eleman("div", "worker-row");
            satir.append(eleman("span", "worker-label", "İşçi " + isci));
            const pist = eleman("div", "track");
            for (const parca of sonuc.parcalar.filter(parca => parca.isciNumarasi === isci && parca.bitisMs > bas && parca.atamaMs < son)) {
                if (parca.baslamaMs > parca.atamaMs && parca.baslamaMs > bas) {
                    const baglam = eleman("span", "context");
                    baglam.style.left = yuzde(buyukZaman(bas, parca.atamaMs) - bas, sure) + "%";
                    baglam.style.width = yuzde(kucukZaman(son, parca.baslamaMs) - buyukZaman(bas, parca.atamaMs), sure) + "%";
                    baglam.title = "Bağlam: " + parca.atamaMs + "–" + parca.baslamaMs + " ms";
                    pist.append(baglam);
                }
                if (parca.baslamaMs >= son || parca.bitisMs <= bas) continue;
                const dugme = eleman("button", "piece tone-" + parca.talepNumarasi % 4 + (parca.reddedilenSonParca ? " rejected" : ""),
                    (parca.reddedilenSonParca ? "× " : "") + "T" + parca.talepNumarasi);
                dugme.type = "button";
                dugme.style.left = yuzde(buyukZaman(bas, parca.baslamaMs) - bas, sure) + "%";
                dugme.style.width = yuzde(kucukZaman(son, parca.bitisMs) - buyukZaman(bas, parca.baslamaMs), sure) + "%";
                const metin = "Talep " + parca.talepNumarasi + " · İşçi " + isci + " · " + parca.baslamaMs + "–" + parca.bitisMs + " ms" +
                    (parca.reddedilenSonParca ? " · Reddedilen son parça" : "");
                dugme.title = metin; dugme.setAttribute("aria-label", metin);
                dugme.addEventListener("click", () => {
                    kapsayici.querySelectorAll(".selected").forEach(dugum => dugum.classList.remove("selected"));
                    dugme.classList.add("selected");
                    const talep = sonuc.talepler.find(talep => talep.numara === parca.talepNumarasi);
                    al("parca-detayi").textContent = metin + " · " + talep.kullanici + " · " + talep.hedef +
                        " · Bağlam: " + (parca.baslamaMs - parca.atamaMs) + " ms · Talebin nihai kararı: " + talep.durum + (talep.kod ? " / " + talep.kod : "");
                    al("talep-satirlari").querySelectorAll("tr").forEach(satir => satir.classList.toggle("selected", Number(satir.dataset.numara) === parca.talepNumarasi));
                });
                pist.append(dugme);
            }
            satir.append(pist); kapsayici.append(satir);
        }
        al("parca-detayi").textContent = sonuc.parcalar.length ? "Bir çalışma parçasını seçerek ayrıntılarını inceleyin." : "Bu çalıştırmada çalışma parçası yok.";
    }
    function tabloyuGoster() {
        if (!sonuc) return;
        const filtre = al("durum-filtresi").value;
        const arama = al("talep-ara").value.toLocaleLowerCase("tr");
        const satirlar = sonuc.talepler.filter(talep => (filtre === "HEPSI" || talep.durum === filtre) &&
            `${talep.numara} ${talep.kullanici} ${talep.hedef}`.toLocaleLowerCase("tr").includes(arama));
        tabloSayfa = Math.min(tabloSayfa, Math.max(0, Math.ceil(satirlar.length / 100) - 1));
        sayfalama("tablo", tabloSayfa, satirlar.length, 100);
        satirlar.sort((sol, sag) => {
            const solDeger = sol[siralama.alan], sagDeger = sag[siralama.alan];
            const sayisal = typeof solDeger === "number" || typeof solDeger === "bigint";
            const fark = sayisal ? (solDeger < sagDeger ? -1 : solDeger > sagDeger ? 1 : 0)
                : String(solDeger).localeCompare(String(sagDeger), "tr");
            return fark * siralama.yon || sol.numara - sag.numara;
        });
        document.querySelectorAll("th").forEach(baslik => baslik.removeAttribute("aria-sort"));
        document.querySelector('[data-sort="' + siralama.alan + '"]').parentElement.setAttribute("aria-sort", siralama.yon === 1 ? "ascending" : "descending");
        al("talep-satirlari").replaceChildren();
        for (const talep of satirlar.slice(tabloSayfa * 100, (tabloSayfa + 1) * 100)) {
            const satir = eleman("tr", degisenler.has(talep.numara) ? "changed-row" : ""); satir.dataset.numara = talep.numara;
            for (const alan of ["numara", "kullanici", "tur", "hedef", "varisMs", "islemMs", "baslamaMs", "bitisMs", "beklemeMs", "isci"]) satir.append(eleman("td", "", talep[alan]));
            const karar = eleman("td");
            karar.append(eleman("span", "badge " + (talep.durum === "TAMAM" ? "accept" : "reject"), talep.durum));
            if (talep.kod) karar.append(eleman("span", "reason", talep.kod));
            satir.append(karar); al("talep-satirlari").append(satir);
        }
        if (!satirlar.length) {
            const satir = eleman("tr"), hucre = eleman("td", "", "Bu görünümde gösterilecek talep yok.");
            hucre.colSpan = 11; satir.append(hucre); al("talep-satirlari").append(satir);
        }
        al("tablo-ozeti").textContent = satirlar.length + " / " + sonuc.talepler.length + " talep gösteriliyor · Süreler milisaniye cinsindedir.";
    }
    // Görünüm sayfalaması yalnızca ekranı sınırlar; hesaplama ve indirme tüm girdiyi içerir.
    function sayfalama(ad, sayfa, toplam, boyut) {
        al(ad + "-sayfa").textContent = `${sayfa + 1} / ${Math.max(1, Math.ceil(toplam / boyut))}`;
        al(ad + "-once").disabled = sayfa === 0;
        al(ad + "-sonra").disabled = (sayfa + 1) * boyut >= toplam;
    }
    function basitTablo(kimlik, basliklar, satirlar) {
        const tablo = eleman("table"), baslik = eleman("tr");
        basliklar.forEach(metin => baslik.append(eleman("th", "", metin))); tablo.append(baslik);
        for (const degerler of satirlar) {
            const satir = eleman("tr"); degerler.forEach(deger => satir.append(eleman("td", "", deger))); tablo.append(satir);
        }
        al(kimlik).replaceChildren(tablo);
    }
    function sonucuSec(yeni) {
        anIstek?.abort(); sonuc = yeni; tabloSayfa = 0; isciSayfa = 0;
        al("sonuc-icerigi").hidden = false; al("bos-durum").hidden = true;
        const ilkParcalar = yeni.parcalar.slice(0, 200);
        const bas = yeni.ozet.toplamSureMs > BigInt(Number.MAX_SAFE_INTEGER) && ilkParcalar.length
            ? ilkParcalar.reduce((enErken, parca) => kucukZaman(enErken, parca.atamaMs), ilkParcalar[0].atamaMs) : 0n;
        al("pencere-bas").value = String(bas);
        al("pencere-son").value = String(ilkParcalar.reduce((enGec, parca) => buyukZaman(enGec, parca.bitisMs), bas + 1n));
        // Büyük aralıkta kaydırıcı yaklaşık seçim yapar; sayı alanı her ms'yi kesin seçer.
        al("an-kaydir").max = String(kucukZaman(yeni.ozet.toplamSureMs, 10000n));
        al("an-ms").max = String(yeni.ozet.toplamSureMs);
        al("an-kaydir").value = 0; al("an-ms").value = 0;
        al("an-bildirim").textContent = ""; al("hazir-kuyruk").textContent = "Bir an seçip inceleyin.";
        al("an-iscileri").replaceChildren(); al("an-slotlari").replaceChildren(); slotlar = []; slotSayfa = 0;
        sonucuGoster();
    }
    function karsilastirmayiGoster() {
        al("karsilastirma").hidden = false;
        basitTablo("karsilastirma-ozet", ["Politika", "Süre", "Toplam bekleme", "En uzun bekleme", "Bağlam", "Kabul", "Ret"],
            karsilastirma.sonuclar.map(kayit => [kayit.politika, kayit.ozet.toplamSureMs, kayit.ozet.toplamBeklemeMs,
                kayit.ozet.enUzunBeklemeMs, kayit.ozet.baglamDegisimiSayisi, kayit.ozet.kabulSayisi, kayit.ozet.retSayisi]));
        al("politika-secimi").replaceChildren();
        for (const kayit of karsilastirma.sonuclar) {
            const dugme = eleman("button", "button secondary", kayit.politika + " ayrıntıları"); dugme.type = "button";
            dugme.onclick = () => sonucuSec(kayit); al("politika-secimi").append(dugme);
        }
        degisenSayfa = 0; degisenleriGoster();
    }
    function degisenleriGoster() {
        if (!karsilastirma) return;
        const numaralar = karsilastirma.degisenTalepler;
        al("degisen-aciklama").textContent = numaralar.length + " talebin kararı veya ret gerekçesi politikaya göre değişti. İlgili satırlar renklendirildi.";
        basitTablo("degisen-tablo", ["Talep", ...karsilastirma.sonuclar.map(kayit => kayit.politika)],
            numaralar.slice(degisenSayfa * 100, (degisenSayfa + 1) * 100).map(numara => [numara, ...karsilastirma.sonuclar.map(kayit => {
                const talep = kayit.talepler.find(talep => talep.numara === numara); return talep.durum + (talep.kod ? " / " + talep.kod : "");
            })]));
        sayfalama("degisen", degisenSayfa, numaralar.length, 100);
    }
    function slotlariGoster() {
        basitTablo("an-slotlari", ["Kaynak", "Slot", "Sahibi"], slotlar.slice(slotSayfa * 100, (slotSayfa + 1) * 100).map(slot => [slot.kaynak, slot.slot, slot.sahip ?? "BOŞ"]));
        sayfalama("slot", slotSayfa, slotlar.length, 100);
    }
    al("ani-incele").onclick = async () => {
        if (!sonuc || !sonGirdi) return;
        try {
            if (zamanGirisi("an-ms") > sonuc.ozet.toplamSureMs) throw new Error("Seçilen an toplam süreyi aşamaz.");
        } catch (hata) { al("an-bildirim").textContent = hata.message; return; }
        anIstek?.abort(); const denetim = new AbortController(); anIstek = denetim;
        const veri = new FormData(); for (const [anahtar, deger] of sonGirdi) veri.append(anahtar, deger);
        veri.set("Mod", "an"); veri.set("AnMs", al("an-ms").value); veri.set("AyarlariDegistir", "true"); veri.set("Politika", sonuc.politika);
        for (const alan of ["IsciSayisi", "KuantumMs", "BaglamMs", "YaslanmaMs"]) veri.set(alan, sonuc.parametreler[alan[0].toLowerCase() + alan.slice(1)]);
        al("an-bildirim").textContent = "İnceleniyor…";
        try {
            const yanit = await fetch("/api/simulasyon", {method: "POST", body: veri, signal: denetim.signal}); const an = yanitiOku(await yanit.text());
            if (!yanit.ok) throw new Error(an.mesaj);
            al("an-bildirim").textContent = an.anMs + " ms";
            al("hazir-kuyruk").textContent = an.hazirKuyruk.length ? an.hazirKuyruk.map(numara => "T" + numara).join(" → ") : "Hazır kuyruk boş.";
            al("an-iscileri").replaceChildren(...an.isciler.map(isci => eleman("p", "", `İşçi ${isci.isci}: ${isci.durum}${isci.talep ? " / T" + isci.talep : ""}`)));
            slotlar = an.slotlar; slotSayfa = 0; slotlariGoster();
        } catch (hata) { if (hata.name !== "AbortError") al("an-bildirim").textContent = hata.message; }
    };
    al("an-kaydir").oninput = () => {
        if (!sonuc) return;
        const olcek = BigInt(al("an-kaydir").max);
        al("an-ms").value = String(olcek === 0n ? 0n : sonuc.ozet.toplamSureMs * BigInt(al("an-kaydir").value) / olcek);
    };
    al("an-ms").oninput = () => {
        if (!sonuc) return;
        try { kaydiriciyiEsitle(); } catch { /* Tamamlanmamış giriş sorgu sırasında açıklanır. */ }
    };
    al("durdur").onclick = () => { etkinIstek?.abort(); bildir("Çalışma durduruldu."); };
    al("pencere-uygula").onclick = cizelgeyiGoster;
    al("talep-ara").oninput = () => { tabloSayfa = 0; tabloyuGoster(); };
    for (const [ad, oku, yaz, goster] of [
        ["tablo", () => tabloSayfa, deger => tabloSayfa = deger, tabloyuGoster],
        ["isci", () => isciSayfa, deger => isciSayfa = deger, cizelgeyiGoster],
        ["slot", () => slotSayfa, deger => slotSayfa = deger, slotlariGoster],
        ["degisen", () => degisenSayfa, deger => degisenSayfa = deger, degisenleriGoster]]) {
        for (const [yon, artis] of [["once", -1], ["sonra", 1]]) al(ad + "-" + yon).onclick = () => { yaz(Math.max(0, oku() + artis)); goster(); };
    }
    al("gunluk-indir").onclick = () => {
        const adres = URL.createObjectURL(new Blob([canliJsonl], {type: "application/x-ndjson"}));
        const baglanti = eleman("a"); baglanti.href = adres; baglanti.download = "canli-gunluk.jsonl"; baglanti.click(); setTimeout(() => URL.revokeObjectURL(adres), 1000);
    };
    document.querySelectorAll("[data-sort]").forEach(dugme => dugme.addEventListener("click", () => {
        const alan = dugme.dataset.sort;
        siralama = { alan, yon: siralama.alan === alan ? -siralama.yon : 1 }; tabloyuGoster();
    }));
    al("durum-filtresi").addEventListener("change", tabloyuGoster);
    al("yakinlastir").addEventListener("change", cizelgeyiGoster);
    al("indir").addEventListener("click", () => {
        if (!sonuc) return;
        const adres = URL.createObjectURL(new Blob([sonuc.jsonl], { type: "application/x-ndjson;charset=utf-8" }));
        const baglanti = eleman("a"); baglanti.href = adres; baglanti.download = "sonuclar-" + sonuc.politika + ".jsonl";
        document.body.append(baglanti); baglanti.click(); baglanti.remove();
        setTimeout(() => URL.revokeObjectURL(adres), 1000);
    });
})();

