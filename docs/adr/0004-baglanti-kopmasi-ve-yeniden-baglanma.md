# ADR 0004 — Bağlantı kopması ve yeniden bağlanma

- **Durum:** Kabul edildi
- **Tarih:** 2026-12-20

## Bağlam

Parti ortamında bağlantı sürekli kopar: telefon kilitlenir, tarayıcı arka plana düşer, Wi-Fi gidip gelir,
biri yanlışlıkla sayfayı yeniler. Oyuncu ve host, kaldıkları yerden devam edebilmeli; kopan biri yüzünden
herkes beklememeli. Karar verilmesi gerekenler: geri dönen istemci durumu nasıl alır, kimin bağlı olduğu
nasıl bilinir, host koparsa oyun ne olur.

## Kararlar

1. **Kimlik zaten kalıcı (ADR 0003).** Token tarayıcıda (localStorage) durur; sayfa açılınca aynı token'la
   `JoinRoom` çağrılır. Sunucu kimliği token'dan bulur; yeni hesap, yeni oyuncu açılmaz.
2. **Geri dönen istemci "anlık görüntü" alır.** `JoinRoom`'un cevabı lobi + oyunun o anki aşamasıdır
   (`RoomSnapshot`): soru (sunucu saatiyle), kimlerin cevapladığı, oyuncunun bu sorudaki cevabı ve puanı,
   cevap gösterimi ya da skor tablosu. Koptuğu sürede kaçırdığı olaylar tekrar oynatılmaz; şu anki aşamanın
   tamamı gelir. Böylece istemcide olay geçmişi tutmaya gerek kalmaz.
3. **SignalR'ın otomatik yeniden bağlanması hiç vazgeçmez.** Varsayılan politika birkaç denemeden sonra
   bırakır; biz 0, 1, 2, 4, 8 saniye, sonra en çok 10 saniyede bir denemeye devam ederiz. Bağlantı yine de
   kapanırsa (ör. tarayıcı sekmeyi dondurdu) ekranda "Yeniden bağlan" düğmesi çıkar. Koptuğu sürece ekranın
   üstünde "Bağlantı koptu, yeniden bağlanıyor…" yazar.
4. **Kim bağlı, Redis'te sayılır.** `room:{KOD}:online` hash'i oyuncu başına açık bağlantı sayısını tutar
   (aynı kişi iki sekmeden bağlı olabilir). Sayı 0'a inince oyuncu "kopuk"tur: host ekranında tasviri soluk
   görünür. Kaydı ve puanı silinmez; döndüğünde kaldığı yerden devam eder. Birden fazla API instance'ında da
   doğru çalışır, çünkü sayaç bellekte değil Redis'te.
5. **Kopan oyuncu soruyu bekletmez.** Bağlı oyuncuların hepsi cevapladıysa soru süre dolmadan kapanır
   (cevap sırasında ve biri koptuğunda kontrol edilir).
6. **Host koparsa süre işlemeye devam eder; oyun duraklamaz.** Soru süresi sunucunun zamanlayıcısındadır
   (#29), host'un ekranına bağlı değildir. Açık soru süre dolunca kapanır, oyuncular sonucu telefonlarında
   görür. Sonraki adımlar (skorlar, yeni soru) host'u bekler; host aynı token'la döndüğünde anlık görüntüyle
   kaldığı aşamadan devam eder.
   - Neden duraklatmıyoruz: host'un TV'si çoğu zaman salonun ortasındadır ve kısa kopmalar (Wi-Fi, ekran
     uykusu) sık olur. Her kopmada oyunu durdurmak, telefonundan cevap vermeye hazır herkesi bekletir;
     süreyi oyuncular zaten kendi telefonlarında görür. Duraklatmak ayrıca "kalan süre"yi saklayıp devam
     ettirme mantığı gerektirir; MVP için gereksiz karmaşa.
7. **API yeniden başlarsa soru zamanlayıcısı onarılır.** Zamanlayıcı bellekte durur (ADR 0003, karar 6);
   süreç yeniden başlayınca kaybolur. İstemciler kendiliğinden yeniden bağlanıp `JoinRoom` çağırdığında
   sunucu açık soruya bakar: süresi dolmuşsa soruyu hemen kapatır, dolmamışsa kalan süreye yeni zamanlayıcı
   kurar. Ayrı bir "kurtarma" işi gerekmez.

## Sonuçlar

- (+) Yenileme, kilit ekranı ve kısa ağ kesintileri oyunu bozmaz; kaçırılan olay sorunu yoktur.
- (+) Bağlantı sayacı ve anlık görüntü sunucuda, Redis'te: çok instance'lı kuruluma hazır.
- (−) API süreci beklenmedik şekilde çökerse sayaç `OnDisconnectedAsync` çalışmadığı için azalmaz; oyuncu
  bir süre "bağlı" görünebilir. Oda anahtarları TTL ile zaten silinir; gerekirse ileride bağlantı başına
  zaman damgası (heartbeat) eklenebilir.
- (−) Host uzun süre dönmezse oyun cevap gösteriminde bekler. Host'u başka cihaza devretmek kapsam dışı.
