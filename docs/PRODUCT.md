# Quizzard — Ürün Dokümanı 🧙

> Arkadaşlarınla aynı odada (ya da aynı görüntülü aramada) telefonundan oynadığın,
> büyülü ve kaotik bir bilgi yarışması.

Bu doküman **ne** yaptığımızı ve **neden** yaptığımızı anlatır. **Nasıl** yaptığımız ADR'lerde
(`docs/adr/`), **ne zaman** yaptığımız yol haritasında (`docs/ROADMAP.md`).

## Hedef kitle

**Arkadaş grupları — parti oyunu.** 3–12 kişilik bir grup; ev oturması, doğum günü, oyun gecesi,
uzaktaki arkadaşlarla görüntülü arama.

Bilinçli olarak hedeflemediklerimiz (şimdilik): sınıflar/eğitmenler, şirket içi etkinlikler.
Bunlar rapor, öğretmen paneli, kurumsal marka gibi ayrı ihtiyaçlar getirir; ürünü dağıtır.

### Kişiler (personas)

| Kim | Ne istiyor | Ne onu kaçırır |
|---|---|---|
| **Ev sahibi (host)** — oyunu başlatan kişi, genelde TV'ye/laptopa bağlı | 1 dakikada oyunu başlatmak, herkesin eğlendiğini görmek | Uzun kurulum, hesap açma zorunluluğu, boş soru listesi |
| **Oyuncu** — telefonuyla katılan arkadaş | Kodu girip hemen oynamak, rakiplerine hava atmak | Uygulama indirme, kayıt olma, küçük ekranda zor okunan arayüz |
| **Soru ustası** — paket hazırlamayı seven kişi | Kendi iç esprilerini, grubuna özel soruları eklemek | Karmaşık editör, paketini kaybetmek |

## Temel deneyim (MVP'nin kalbi)

1. Host, büyük ekranda bir soru paketi seçip **oda açar**; ekranda 6 haneli **oda kodu** ve QR görünür.
2. Oyuncular telefondan siteye girer, **kodu ve takma adı** yazar — hesap yok, uygulama yok.
3. Host "Başla" der. Soru büyük ekranda, şıklar telefonlarda. **Süre** akar.
4. Doğru ve **hızlı** cevap daha çok puan getirir. Her sorudan sonra kısa bir **skor tablosu**.
5. Son soruda **podyum**: ilk üç büyücü, unvanlar, konfeti.
6. "Tekrar oyna" ile aynı grup aynı odada yeni tura geçer.

## Ürün ilkeleri

1. **Sıfır sürtünme.** Katılmak için hesap, indirme, kurulum yok. Kod + takma ad yeter.
2. **Telefon önce.** Oyuncu ekranı küçük ekran için tasarlanır; büyük ekran (host) ayrı bir görünümdür.
3. **Sunucu hakemdir.** Süre, puan ve doğru cevap sunucuda hesaplanır; istemciye güvenilmez (hile yok).
4. **Eğlence > özellik.** Bir özellik oyunu daha komik, daha heyecanlı ya da daha sosyal yapmıyorsa beklesin.
5. **Erken yayın.** Gerçek arkadaş gruplarının oynadığı en küçük sürümü bir an önce yayına al, sonra iyileştir.

## Ton ve marka

- **Konsept:** Büyücüler arenası. Oyuncular "büyücü", doğru cevap "büyü", yanlış cevap "ters tepen büyü".
- **Dil:** Türkçe, samimi, esprili; asla küçümseyici değil. Hata mesajları bile oyunun parçası
  ("Büyü ters tepti! Sunucuya ulaşılamadı.").
- **Görsel:** Koyu, büyülü bir arka plan; canlı vurgu renkleri; okunaklı, büyük yazı. Tasarım sistemi M2'den önce kurulur.

## MVP kapsamı

**MVP'de var:** soru paketleri (hazır + kendi paketin), oda kur / kodla katıl, takma ad, süreli sorular,
hız bonuslu puan, ara skor tablosu, podyum, tekrar oyna, gerçek bir adreste yayın.

**MVP'de yok (sonra):** kullanıcı hesapları, paket paylaşma, büyü kartları (power-up), başarımlar,
yapay zekâ ile soru üretimi, takım modu, uygulama mağazası sürümü.

## Başarı ölçütleri

MVP yayına çıktığında şunlara bakacağız:

| Ölçüt | Neyi gösterir | İlk hedef |
|---|---|---|
| Oda başına oyuncu | Oyun gerçekten grupla mı oynanıyor? | ≥ 3 |
| Tamamlanan oyun oranı | Başlayan oyunların ne kadarı podyuma ulaşıyor? | ≥ %70 |
| "Tekrar oyna" oranı | Eğlenceli mi? | ≥ %40 |
| Katılma süresi | Koddan ilk soruya kadar sürtünme | < 30 sn |
| Hata oranı | Gerçek zamanlı akış güvenilir mi? | Bağlantı kopması < %2 |

## Açık sorular

- Görüntülü aramada oynayanlar için host ekranı nasıl paylaşılmalı? (ekran paylaşımı yeterli mi?)
- Soru başına süre sabit mi, paket bazında mı ayarlanmalı?
- Uygunsuz takma adlar için filtre MVP'de gerekli mi?
