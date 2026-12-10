# Quizzard 🧙

> Bilgi büyücüleri arenası — arkadaşlarınla telefondan oynadığın, gerçek zamanlı bilgi yarışması.

**Durum:** v0.1 (temel) tamamlandı — tek kişilik quiz, PostgreSQL, testler, Docker ve CI hazır.
Sıradaki kilometre taşı **M1 — İçerik** (soru paketleri).

- Ürün: [docs/PRODUCT.md](docs/PRODUCT.md) — kimin için, neden, MVP'de ne var
- Yol haritası: [docs/ROADMAP.md](docs/ROADMAP.md)
- Mimari kararlar: [docs/adr/](docs/adr/)

## Teknoloji

| Katman   | Seçim |
|----------|-------|
| Backend  | .NET 10 (LTS), ASP.NET Core Minimal API, xUnit v3 (Microsoft.Testing.Platform) |
| Frontend | React 19, Vite, TypeScript, Vitest, Testing Library, oxlint |
| Veri     | PostgreSQL 19, EF Core 10 (Npgsql), Testcontainers |
| Altyapı  | Docker Compose, nginx, GitHub Actions, Dependabot |

## Hızlı başlangıç

**Her şey Docker'da:**

```bash
docker compose up --build
```

- Uygulama: http://localhost:8080
- API: http://localhost:5080/api/questions/random
- Sağlık: http://localhost:5080/health/ready

**Yerel geliştirme** (.NET 10 SDK ve Node 24 gerekir):

```bash
docker compose up db redis -d                    # sadece Postgres + Redis
cd backend && dotnet run --project src/Quizzard.Api
cd frontend && npm ci && npm run dev             # http://localhost:5173
```

## Testler

Backend testleri gerçek bir PostgreSQL'e karşı koşar (Testcontainers): **Docker açık olmalı**.

```bash
cd backend && dotnet test
cd frontend && npm test
```

## Proje yapısı ve kurallar

Bkz. [CLAUDE.md](CLAUDE.md) — hem Claude Code hem insanlar için geçerli çalışma kuralları.
