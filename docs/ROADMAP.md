# Quizzard Yol Haritası 🧙

Yol haritası **teknolojiye göre değil, kullanıcıya sağlanan değere göre** sıralanır: her kilometre taşı
bittiğinde birisi daha önce yapamadığı bir şeyi yapabilir. Ürünün ne olduğu ve kimin için olduğu:
[PRODUCT.md](PRODUCT.md).

- Takvim yok. Her madde bir GitHub **issue**'su, her kilometre taşı bir GitHub **milestone**'udur.
- Her kilometre taşı bir **sürüm** (v0.x) olarak etiketlenir.
- "Öğrenilecekler" o aşamanın teknik kazanımlarını gösterir — öğrenmek de hedefin parçası.

## Tamamlananlar — v0.1 Temel ✅

- [x] .NET 10 Minimal API, health check'ler, React + Vite + TypeScript tek kişilik quiz ekranı
- [x] xUnit v3 + Testcontainers ile gerçek Postgres'e karşı entegrasyon testleri, Vitest + Testing Library
- [x] Docker Compose (PostgreSQL 19 + API + nginx'li web)
- [x] GitHub Actions: format, build, migration kontrolü, test, lint, compose smoke test; Dependabot
- [x] EF Core + PostgreSQL, ilk migration, seed verisi (ADR 0002)

---

## M1 — İçerik (v0.2)

**Bitince:** Soru ustası kendi soru paketini oluşturup düzenleyebilir; oyun hazır paketlerden soru çeker.

- [x] `QuestionPack` modeli: başlık, açıklama, sorular (+ migration, mevcut sorular "Karışık" paketine taşındı)
- [x] Paket API'si: listele, getir, oluştur, güncelle, sil + doğrulama (ProblemDetails)
- [x] Hazır başlangıç paketleri (seed): genel kültür, yazılım, Türkiye, bilim
- [x] Frontend: React Router, TanStack Query; paket listesi ekranı
- [x] Frontend: paket editörü ekranı (oluştur, düzenle, sil)
- [ ] Tek kişilik mod seçilen paketten soru sorar

**Öğrenilecekler:** İlişkisel modelleme (1-N), REST tasarımı, doğrulama, sunucu durumu yönetimi (TanStack Query), formlar.

## M2 — Oynanabilir MVP (v0.3) ⚔️

**Bitince:** Bir grup arkadaş aynı odada, telefonlarından, baştan sona bir oyun oynayabilir.

- [ ] Tasarım sistemi: renkler, tipografi, bileşenler; host (büyük ekran) ve oyuncu (telefon) düzenleri
- [ ] Oda oluştur (host) + 6 haneli kod ve QR ile katıl (oyuncu, takma ad, hesap yok)
- [ ] SignalR hub ve lobi: kimin katıldığı canlı görünür, host oyunu başlatır
- [ ] Oyun durum makinesi: Lobi → Soru → Cevaplar → Skor → … → Podyum
- [ ] Sunucu taraflı zamanlayıcı, hız bonuslu puanlama (sunucu hakem; istemciye güvenilmez)
- [ ] Ara skor tablosu, final podyumu, "tekrar oyna"
- [ ] Bağlantı kopması / yeniden bağlanma (sayfa yenilense de oyuna dönebilme)
- [ ] Playwright uçtan uca testi: host + 3 oyuncu bir oyunu baştan sona oynar

**Öğrenilecekler:** SignalR (hub, group), durum makinesi, eşzamanlılık, gerçek zamanlı UI, E2E testleri.

## M3 — Yayında (v0.4, açık beta) 🚀

**Bitince:** Quizzard gerçek bir adreste; herkes linkle arkadaşlarını oyuna çağırabilir.

- [ ] Ortam: bulut sağlayıcı seçimi (ADR), alan adı, HTTPS
- [ ] CD: `main`'den GitHub Container Registry'ye imaj, staging ve production ortamları
- [ ] Üretimde migration ayrı adım (migration bundle), sırlar GitHub Environments'ta
- [ ] Gözlemlenebilirlik: OpenTelemetry (trace, metric, log), hata izleme ve alarm
- [ ] Ürün ölçümleri: PRODUCT.md'deki başarı ölçütlerini toplayan olaylar (gizliliğe saygılı)
- [ ] Tanıtım sayfası, gizlilik/KVKK metni, rate limiting ve kötüye kullanım önlemleri
- [ ] Sürüm yönetimi: semantik versiyon, otomatik CHANGELOG ve release notları

**Öğrenilecekler:** Deploy stratejileri, sır yönetimi, observability, üretim işletimi.

## M4 — Hesaplar (v0.5)

**Bitince:** Kayıt olan kullanıcı paketlerini saklar, paylaşır; profilinde oyun geçmişini görür.

- [ ] Kayıt / giriş (yöntem ADR ile seçilecek)
- [ ] Paket sahipliği ve yetkilendirme; paketi link ile paylaşma
- [ ] Büyücü profili: takma ad, avatar, unvan ("Çırak", "Usta", "Arşimag"), oyun geçmişi
- [ ] Misafir oyuncunun oyun sonunda hesaba geçebilmesi

**Öğrenilecekler:** AuthN/AuthZ, policy-based authorization, güvenli oturum yönetimi.

## M5 — Eğlence ve büyüme (v1.0) ✨

**Bitince:** Oyun, arkadaş gruplarının tekrar tekrar açtığı bir parti oyunu olur.

- [ ] Büyü kartları (power-up): %50 joker, zamanı dondur, rakibin ekranını bulanıklaştır
- [ ] Başarımlar — domain event'lerle
- [ ] Claude API ile konu verilerek soru paketi üretimi (+ insan onayı akışı)
- [ ] Günlük meydan okuma: herkes aynı 5 soruyu çözer
- [ ] Redis: liderlik tablosu, SignalR backplane; yük testi (k6)

**Öğrenilecekler:** Domain events, harici API ve LLM çıktısını doğrulama, dağıtık durum, yatay ölçekleme.

---

## Sürekli işler (her kilometre taşında)

- Bağımlılık güncellemeleri (Dependabot PR'ları) ve güvenlik uyarıları
- Erişilebilirlik ve mobil uyumluluk kontrolü
- OpenAPI'den TypeScript client üretimi (sözleşme senkronunu elle tutmayı bırakmak için, en geç M2)
- .NET 11 / Node LTS gibi büyük sürüm geçişleri: ayrı PR + ADR
