# ADR 0001 — .NET 10 (LTS) ile başla

- **Durum:** Kabul edildi
- **Tarih:** 2026-12-06

## Bağlam

Aralık 2026 itibarıyla iki destekli sürüm var: .NET 10 (LTS, Kasım 2025) ve .NET 11 (STS, Kasım 2026).
İkisinin de destek bitişi Kasım 2028. .NET 11 bir ay önce çıktı; C# 15 (union types vb.) getiriyor.

## Karar

.NET 10 LTS ile başlıyoruz.

## Gerekçe

- Üçüncü parti paketlerin (HealthChecks, Testcontainers, vb.) .NET 10 desteği olgun; .NET 11 için henüz yeni.
- Öğrenme odağımız mimari ve süreç; dil özellikleri ikincil.

## Sonuçlar

- .NET 11'e geçiş, ileride kendi başına iyi bir öğrenme PR'ı olur: `Directory.Build.props`'taki
  `TargetFramework`, `global.json`, Dockerfile imaj etiketleri ve paket sürümleri değişir.
