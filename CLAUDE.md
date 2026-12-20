# CLAUDE.md

Bu dosya Claude Code için proje rehberidir. Her oturumun başında okunur.

## Proje

**Quizzard** — arkadaş grupları için gerçek zamanlı, çok oyunculu bilgi yarışması (parti oyunu).
Gerçek bir ürün gibi geliştiriliyor; proje sahibi aynı zamanda **öğrenmek** istiyor: kod review'ı ve
süreç yönetimi ondadır.

- Ürün (hedef kitle, ilkeler, MVP kapsamı): `docs/PRODUCT.md` — özellik kararlarında buna uy.
- Yol haritası (kilometre taşları M1–M5): `docs/ROADMAP.md`
- Mimari kararlar: `docs/adr/`

## Süreç

- Her iş bir GitHub **issue**'sudur ve bir **milestone**'a (M1–M5) bağlıdır. Issue'suz iş başlatma;
  gerekirse önce issue aç (`gh issue create`, şablonlardan biriyle).
- Dal adı issue'ya göre: `feat/<no>-<kısa-ad>`, `fix/<no>-<kısa-ad>` (ör. `feat/12-question-packs`).
- PR açıklaması `Closes #<no>` ile başlar ve PR şablonunu doldurur (Ne / Neden / Yeni kavramlar / Test).
- PR'ı `gh pr create` ile aç; merge'ü proje sahibi yapar (Squash and merge). Claude merge etmez.

## Yapı

```
backend/                 .NET 10 (LTS) çözümü — Quizzard.slnx
  src/Quizzard.Api/      Minimal API; özellik bazlı klasörler (Questions/, ileride Rooms/, Auth/ …)
  tests/Quizzard.Api.Tests/  xUnit + WebApplicationFactory entegrasyon testleri
  Directory.Build.props  Ortak derleme ayarları (uyarılar hata sayılır)
  Directory.Packages.props  Merkezi paket sürümleri — sürümler SADECE burada
frontend/                React 19 + Vite + TypeScript, Vitest, oxlint
e2e/                     Playwright uçtan uca testleri (çalışan sisteme karşı; host + oyuncular)
docker-compose.yml       db (Postgres) + redis + api + web (nginx)
.github/workflows/ci.yml Build, test, lint, compose smoke test
docs/                    Yol haritası, ADR'ler (docs/adr/)
```

## Komutlar

```bash
# Backend
cd backend && dotnet build && dotnet test
dotnet format                       # CI'da --verify-no-changes ile kontrol edilir
dotnet run --project src/Quizzard.Api   # http://localhost:5080 (açılışta migration + seed uygular)

# Veritabanı (EF Core) — testler Testcontainers kullanır, Docker açık olmalı
dotnet tool restore                                  # dotnet-ef (dotnet-tools.json)
dotnet ef migrations add <Ad> --project src/Quizzard.Api --output-dir Data/Migrations
dotnet ef migrations remove --project src/Quizzard.Api   # son (uygulanmamış) migration'ı geri al

# Frontend
cd frontend && npm ci
npm run dev        # http://localhost:5173 (/api -> localhost:5080 proxy)
npm test           # vitest run
npm run lint && npm run typecheck && npm run build

# Tüm sistem
docker compose up --build           # web: :8080, api: :5080, db: :5432, redis: :6379

# Uçtan uca (e2e/) — önce sistem ayakta olmalı; kısa soru süresi için:
#   QUIZZARD_QUESTION_DURATION=00:00:06 docker compose up --build -d --wait
cd e2e && npm ci && npx playwright install chromium
npm test                            # E2E_BASE_URL=http://localhost:5173 ile Vite'a karşı da koşar
docker compose up db redis          # sadece Postgres + Redis (yerel geliştirme için)
```

## Çalışma kuralları

- **Küçük, review edilebilir değişiklikler.** Bir PR = bir konu. Yol haritasındaki maddeleri gerekirse daha da böl.
- Her özellik **testiyle birlikte** gelir. Backend'de endpoint davranışı entegrasyon testiyle, frontend'de
  kullanıcı davranışı Testing Library ile test edilir (implementasyon detayları değil).
- Bitirmeden önce ilgili tarafta build + test + lint çalıştır; kırmızıyla teslim etme.
- Yeni NuGet paketi: sürümü `Directory.Packages.props`'a ekle, `.csproj`'a sürümsüz referans ver.
- Entity/konfigürasyon değişikliği her zaman migration ile gelir; üretilen migration'ı PR'da gözden geçir
  (CI `has-pending-model-changes` ile unutulanı yakalar). Uygulanmış bir migration'ı düzenleme, yenisini ekle.
- Yeni npm paketi eklemeden önce gerekçesini PR açıklamasında belirt.
- Mimari bir karar (auth yöntemi, Redis kullanımı vb.) verildiğinde `docs/adr/NNNN-baslik.md` olarak kısa bir ADR yaz.
- **Öğretici ol:** Yeni bir kavram (ör. SignalR group, EF migration) ilk kez kullanıldığında PR açıklamasında
  2-3 cümleyle ne olduğunu ve neden seçildiğini açıkla. Kodda gereksiz yorum yok; "neden"i anlatan yorumlar serbest.
- Commit mesajları Conventional Commits: `feat:`, `fix:`, `test:`, `chore:`, `docs:`, `refactor:`, `ci:`.
- `main`'e doğrudan commit yok; her zaman issue'ya bağlı bir dal aç (bkz. Süreç).

## Kod stili

- Kod, tanımlayıcılar, commit mesajları: **İngilizce**. Kullanıcıya görünen metinler ve dokümanlar: **Türkçe**.
- C#: file-scoped namespace, `record` DTO'lar, `TypedResults`, nullable açık. Domain modeli (ör. `Question`)
  istemciye asla doğrudan dönmez — her zaman ayrı response DTO.
- Endpoint'ler özellik klasöründe `XxxEndpoints.MapXxxEndpoints()` extension metoduyla tanımlanır.
- React: fonksiyon bileşenleri, named export (App hariç), API çağrıları `src/api/` altında.
  Effect'ler yalnızca dış sistemle senkronizasyon için; state sıfırlama olay işleyicilerinde.

## Sözleşme senkronu

`frontend/src/api/*.ts` içindeki tipler backend DTO'larıyla elle senkron tutuluyor (Faz 5'te OpenAPI'den
üretime geçilecek). Bir DTO'yu değiştirirsen karşılığını da güncelle.
