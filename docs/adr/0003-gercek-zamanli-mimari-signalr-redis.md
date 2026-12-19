# ADR 0003 — Gerçek zamanlı mimari: SignalR, Redis ve token ile kimlik

- **Durum:** Kabul edildi
- **Tarih:** 2026-12-10

## Bağlam

M2'de bir grup arkadaş aynı odada, telefonlarından canlı bir oyun oynayacak. Bir host (büyük ekran)
ve çok sayıda oyuncu aynı anda bağlı. Herkes aynı soruyu aynı anda görüyor, süre ve puan sunucuda
hesaplanıyor. Karar verilmesi gerekenler: canlı iletişim kanalı, oda durumunun nerede tutulacağı,
hesap olmadan oyuncuların kim olduğunun nasıl bilineceği ve oyun saatinin sahibi.

## Kararlar

1. **Canlı iletişim: ASP.NET Core SignalR.** WebSocket'i (gerekirse long polling'e düşerek) yönetir,
   yeniden bağlanma ve **group** (bir odadaki herkese yayın) kavramlarını hazır verir. .NET ile
   birlikte geliyor; ayrı bir servis yok.
2. **Oda durumu Redis'te.** Odalar, oyuncular, skorlar ve oyunun aşaması **bellekte değil Redis'te**
   tutulur. Sunucu yeniden başlarsa süren oyunlar kaybolmaz ve birden fazla API instance'ı aynı
   durumu görür. Odalar **geçicidir**: anahtarlar TTL ile kendiliğinden silinir, Redis diske yazmaz
   (`--save "" --appendonly no`). Kalıcı veri (paketler, sorular; ileride oyun geçmişi) PostgreSQL'de
   kalır.
3. **SignalR backplane de Redis** (`Microsoft.AspNetCore.SignalR.StackExchangeRedis`, hub ile birlikte
   eklenecek). Birden fazla instance olduğunda bir instance'ın gönderdiği mesaj, oyuncusu başka
   instance'a bağlı olsa da ulaşır.
4. **Kimlik: gizli token, hesap yok.** Odayı açan host'a bir **host token**'ı, katılan her oyuncuya bir
   **oyuncu token**'ı verilir. Token'lar kriptografik rastgele (≥128 bit), tarayıcıda localStorage'da
   saklanır; sayfa yenilenince aynı kişi olarak geri dönmeyi sağlar. Redis'te ham hâliyle değil
   **SHA-256 hash**'i tutulur; Redis içeriği sızsa bile token'lar kullanılamaz. Takma ad tek başına
   kimlik değildir (başkası aynı adla girip yerini alamasın diye).
5. **Oyun saatinin sahibi sunucu.** Süre, cevap zamanı ve puan sunucuda `TimeProvider` ile hesaplanır;
   istemciden gelen zaman bilgisine güvenilmez. İstemciler sunucunun bildirdiği bitiş anına göre geri
   sayım gösterir.
6. **Zamanlayıcı MVP'de tek instance'ta.** Soru süresinin dolmasını tetikleyen zamanlayıcı, M2'de
   API'nin içinde (tek instance) çalışır. Çoklu instance'a (M3) geçerken hangi instance'ın bir odanın
   saatini sürdüreceği (Redis kilidi / lease) ayrıca ele alınacak.
7. **Kütüphane: StackExchange.Redis 2.x.** SignalR'ın Redis paketi 2.x'e bağlı; 3.x'e o paket geçince
   geçilir (Dependabot major güncellemeyi yoksayar).
8. **Testler gerçek Redis'e karşı (Testcontainers),** Postgres ile aynı yaklaşım (ADR 0002).

## Değerlendirilen alternatifler

- **Bellek içi oda durumu:** En basiti; ama yeniden başlatmada oyunlar kaybolur ve ikinci instance
  eklenemez. Arayüz arkasına saklayıp sonra Redis'e geçmek mümkündü; proje sahibi altyapıyı baştan
  gerçeğe yakın kurmayı tercih etti.
- **Durumu PostgreSQL'de tutmak:** Kalıcı ama her cevap/aşama değişikliği bir yazma; gerçek zamanlı
  oyun için gereksiz yük ve karmaşıklık.
- **Sadece takma adla kimlik:** Basit ama başkasının yerine geçmeye açık.

## Sonuçlar

- Yerel geliştirme ve testler için Docker'da Redis gerekir (`docker compose up db redis`).
- `/health/ready` artık Postgres'e ek olarak Redis'e PING atar; Redis yoksa API trafik almaz.
- Redis'teki veri biçimi #27'de belirlendi (ayrıntı: `Rooms/RoomStore.cs`): bir oda `room:{KOD}`,
  `room:{KOD}:players` ve `room:{KOD}:nicknames` hash'lerinden oluşur; süslü parantez Redis Cluster'da üçünü
  aynı düğümde tutar. Üçü de 30 dakika hareketsizlikten sonra silinir (TTL, her katılımda yenilenir).
  Katılım kontrolleri atomik olsun diye tek bir Lua betiğinde çalışır. Oda en fazla 10 oyuncu alır.
- Oyun durumu #29'da aynı düzene eklendi (ayrıntı: `Game/GameStore.cs`): `room:{KOD}:questions` (list),
  `:answers` ve `:scores` (hash); aşama ve soru saati oda hash'inde. Aşama geçişleri koşullu transaction,
  cevap kaydı Lua betiği. Soru zamanlayıcısı `TimeProvider.CreateTimer` ile API içinde (karar 6).
