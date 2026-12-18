# Bağımsız teslim senaryoları
Beklenen dosyalar uygulamanın çıktısından türetilmemiştir; aşağıdaki küçük senaryolar elle hesaplanmıştır.

- kota-iptal: tek işçi, bağlam 0; bitişler 1,2,3,4,5. Kota reddi, başkasının iptali, doğru iptal ve boşalan kotanın yeniden kullanılması.
- paket-atomiklik: kota 1 iken iki slotlu paket reddedilir. Ardından slot 1 alınabildiği için reddedilen paketin kısmi etkisi olmadığı anlaşılır. Tekrarlı paket, olmayan slot, dolu slot hata sıraları denetlenir.
- esit-bitis: iki işçi 5 ms'de aynı slota etki eder. K2/K5 gereği talep 1 kazanır; talep 2 reddedilir.

Her senaryo için `calistir.bat ornekler/ozel/AD-baslangic.json ornekler/ozel/AD-talepler.jsonl` çalıştırılır. Çıktı AD-beklenen.jsonl ile karşılaştırılır. Otomatik testler de bu dosyaları kullanır.

Bağlam süresi 0 olsa da ilk iki senaryoda dört farklı-talebe geçiş vardır; bağlam_degisimi bu yüzden 4 olur.
