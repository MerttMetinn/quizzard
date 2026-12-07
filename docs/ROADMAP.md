# Quizzard Yol Haritası 🧙

Takvim yok; her faz kendi içinde küçük PR'lara bölünür. Her fazın sonunda CI yeşil, `docker compose up` çalışır durumda olmalı.
"Öğrenilecekler" sütunu, o fazın asıl amacını gösterir — özellik çıkarmak kadar öğrenmek de hedef.

## Faz 0 — İskelet ✅

- [x] .NET 10 Minimal API, health check'ler (`/health/live`, `/health/ready`)
- [x] Bellek içi soru bankası + `GET /api/questions/random`, `POST /api/questions/{id}/answer`
- [x] React + Vite + TypeScript tek kişilik quiz ekranı
- [x] xUnit entegrasyon testleri (WebApplicationFactory), Vitest + Testing Library
- [x] Docker Compose (PostgreSQL + API + nginx'li web)
- [x] GitHub Actions: build, test, lint, compose smoke test; Dependabot

## Faz 1 — Kalıcı veri

- [x] EF Core + PostgreSQL, ilk migration (bkz. ADR 0002)
- [ ] `QuestionPack` (soru paketi) modeli: bir paket = başlık, zorluk, sorular
- [x] Seed verisi; `InMemoryQuestionBank` yerine `EfQuestionBank`
- [x] Testcontainers ile gerçek Postgres'e karşı entegrasyon testleri
- [ ] Soru paketi CRUD endpoint'leri + doğrulama (FluentValidation veya .NET 10 yerleşik validation)

**Öğrenilecekler:** EF Core modelleme, migration stratejisi, Testcontainers, validation, ProblemDetails.

## Faz 2 — Büyücüler (kimlik)

- [ ] Kayıt / giriş (ASP.NET Core Identity, cookie veya JWT — karşılaştırıp karar ver, ADR yaz)
- [ ] Büyücü profili: takma ad, avatar, unvan ("Çırak", "Usta", "Arşimag")
- [ ] Frontend: React Router, TanStack Query, react-hook-form + zod
- [ ] Yetkilendirme: yalnızca paket sahibi paketini düzenleyebilir

**Öğrenilecekler:** AuthN/AuthZ, policy-based authorization, sunucu durumu yönetimi (TanStack Query).

## Faz 3 — Arena (gerçek zamanlı çok oyunculu) ⚔️

- [ ] SignalR hub: oda oluştur, 6 haneli kodla katıl (Kahoot tarzı)
- [ ] Oyun durum makinesi: Lobi → Soru → Cevaplar → Skor → … → Final
- [ ] Sunucu taraflı zamanlayıcı (BackgroundService / PeriodicTimer), hız bonuslu puanlama
- [ ] Bağlantı kopması / yeniden bağlanma senaryoları
- [ ] Frontend: SignalR client, animasyonlu skor tablosu

**Öğrenilecekler:** SignalR, state machine tasarımı, eşzamanlılık, sunucu otoritesi (hileye karşı).

## Faz 4 — Ölçek ve performans

- [ ] Redis: liderlik tablosu (sorted set), cache, SignalR backplane
- [ ] Rate limiting (ASP.NET Core yerleşik middleware)
- [ ] Yük testi (k6) ve darboğaz analizi

**Öğrenilecekler:** Dağıtık durum, cache invalidation, yatay ölçekleme.

## Faz 5 — Kalite ve gözlemlenebilirlik

- [ ] Playwright E2E testleri (CI'da compose'a karşı)
- [ ] OpenAPI dokümanından TypeScript client üretimi (elle yazılan tipleri kaldır)
- [ ] OpenTelemetry: trace + metric + log; .NET Aspire dashboard ile yerelde izleme
- [ ] Kod kapsamı raporu ve PR yorumu

**Öğrenilecekler:** Test piramidi, sözleşme odaklı geliştirme, observability.

## Faz 6 — Sürekli teslimat (CD)

- [ ] İmajları GitHub Container Registry'ye push (yalnızca `main`)
- [ ] Semantik versiyonlama + otomatik release notları
- [ ] Bir ortama deploy (Azure Container Apps / Fly.io / VPS + Compose), migration adımı
- [ ] Ortam bazlı sırlar (GitHub Environments)

**Öğrenilecekler:** Release yönetimi, deploy stratejileri, sır yönetimi.

## Faz 7 — Eğlence katmanı ✨

- [ ] Büyü kartları (power-up): %50 joker, zamanı dondur, rakibin ekranını bulanıklaştır
- [ ] Başarımlar (achievements) — domain event'lerle
- [ ] Claude API ile konu verilerek otomatik soru paketi üretimi (+ insan onayı akışı)
- [ ] Günlük meydan okuma: herkes aynı 5 soruyu çözer

**Öğrenilecekler:** Domain events, harici API entegrasyonu, LLM çıktısını doğrulama.
