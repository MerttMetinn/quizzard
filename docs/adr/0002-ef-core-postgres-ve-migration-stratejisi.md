# ADR 0002 — EF Core + PostgreSQL, migration stratejisi ve test veritabanı

- **Durum:** Kabul edildi
- **Tarih:** 2026-12-06

## Bağlam

Faz 1'de sorular bellekten kalıcı bir veritabanına taşınıyor. Karar verilmesi gerekenler:
ORM, şema değişikliklerinin nasıl uygulanacağı, başlangıç verisinin nasıl ekleneceği ve testlerin
hangi veritabanına karşı koşacağı.

## Kararlar

1. **EF Core 10 + Npgsql**, tablo/kolon adları **snake_case** (`EFCore.NamingConventions`).
   PostgreSQL'de büyük harfli adlar her yerde tırnak gerektirir; snake_case elle SQL yazmayı kolaylaştırır.
2. **Şıklar tek bir `text[]` kolonunda.** Şıklar her zaman sorusuyla birlikte okunuyor ve tek başına
   sorgulanmıyor; ayrı bir tablo şu an fazladan join'den başka bir şey getirmiyor. Kural
   (`correct_index` şık sayısı içinde olmalı) bir **CHECK kısıtı** ile veritabanında da korunuyor.
3. **Migration'lar kodla birlikte versiyonlanır** (`Data/Migrations`). Geliştirme ortamında ve testlerde
   uygulama açılışta `Database:MigrateOnStartup=true` ile migration'ları kendisi uygular.
   Üretimde bu ayar kapalı; migration ayrı bir deploy adımı olacak (Faz 6, migration bundle).
   Sebep: birden fazla instance aynı anda açılırsa migration ve seed yarışır.
4. **Seed verisi `UseSeeding`/`UseAsyncSeeding` ile**, `HasData` ile değil. Tablo boşsa eklenir.
   `HasData`, veriyi migration'ların içine gömer ve her veri değişikliğinde yeni migration ister;
   başlangıç soruları için gereksiz bir yük.
5. **Testler gerçek PostgreSQL'e karşı (Testcontainers).** EF Core InMemory sağlayıcısı ya da SQLite
   `text[]`, CHECK kısıtı ve `random()` gibi Postgres'e özgü davranışları test edemez.
   Tüm test assembly'si tek bir konteyneri paylaşır (`AssemblyFixture`).
6. **CI, unutulmuş migration'ı yakalar:** `dotnet ef migrations has-pending-model-changes`.

## Sonuçlar

- Testleri çalıştırmak için Docker gerekir (yerelde Docker Desktop, CI'da runner'ın Docker'ı).
- Testler veritabanını paylaştığı için ileride veri değiştiren testler birbirini etkileyebilir;
  o noktada her test için transaction geri alma ya da Respawn gibi bir sıfırlama yöntemi düşünülecek.
