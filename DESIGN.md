---
name: Quizzard
description: Arkadaş grupları için gerçek zamanlı bilgi yarışması; karanlık odada ışıklı bir Karagöz perdesi.
colors:
  oda: "#170d12"
  oda-2: "#22141a"
  oda-3: "#301c22"
  cerceve: "#3b2117"
  cerceve-acik: "#5c3424"
  perde: "#f2b04a"
  perde-kenar: "#cf7a2a"
  murekkep: "#1b0f12"
  murekkep-2: "#4a2a1c"
  isik: "#f6e2bd"
  isik-soluk: "#c9a77f"
  kizil: "#b3242b"
  kizil-koyu: "#7e1219"
  civit: "#2b3f8e"
  yaprak: "#2f6e2b"
  safran: "#e0a63a"
  odak: "#ffd88a"
typography:
  display:
    fontFamily: "Rozha One, Atkinson Hyperlegible Next, serif"
    fontSize: "clamp(2.5rem, 1.6rem + 4vw, 4.5rem)"
    fontWeight: 400
    lineHeight: 1.1
    letterSpacing: "-0.01em"
  headline:
    fontFamily: "Rozha One, Atkinson Hyperlegible Next, serif"
    fontSize: "clamp(2rem, 1.5rem + 2vw, 2.75rem)"
    fontWeight: 400
    lineHeight: 1.1
    letterSpacing: "-0.01em"
  title:
    fontFamily: "Rozha One, Atkinson Hyperlegible Next, serif"
    fontSize: "1.6rem"
    fontWeight: 400
    lineHeight: 1.1
  body-lg:
    fontFamily: "Atkinson Hyperlegible Next, system-ui, sans-serif"
    fontSize: "1.25rem"
    fontWeight: 400
    lineHeight: 1.5
  body:
    fontFamily: "Atkinson Hyperlegible Next, system-ui, sans-serif"
    fontSize: "1rem"
    fontWeight: 400
    lineHeight: 1.5
  label:
    fontFamily: "Atkinson Hyperlegible Next, system-ui, sans-serif"
    fontSize: "0.875rem"
    fontWeight: 700
    lineHeight: 1.4
    letterSpacing: "0.02em"
rounded:
  kose: "0.5rem"
  kemer: "1.6rem 1.6rem 0.5rem 0.5rem / 1.3rem 1.3rem 0.5rem 0.5rem"
  hap: "999px"
  daire: "50%"
spacing:
  s-1: "0.25rem"
  s-2: "0.5rem"
  s-3: "0.75rem"
  s-4: "1rem"
  s-5: "1.5rem"
  s-6: "2rem"
  s-7: "3rem"
  s-8: "4.5rem"
components:
  button-birincil:
    backgroundColor: "{colors.kizil}"
    textColor: "{colors.isik}"
    typography: "{typography.body}"
    rounded: "{rounded.kemer}"
    padding: "0.75rem 1.5rem"
    height: "2.75rem"
  button-birincil-hover:
    backgroundColor: "#c42d34"
    textColor: "{colors.isik}"
  button-ikincil:
    backgroundColor: "transparent"
    textColor: "{colors.isik}"
    rounded: "{rounded.kemer}"
    padding: "0.75rem 1.5rem"
    height: "2.75rem"
  button-ikincil-hover:
    backgroundColor: "{colors.oda-3}"
  button-ikincil-perde:
    backgroundColor: "transparent"
    textColor: "{colors.murekkep}"
  button-tehlike:
    backgroundColor: "transparent"
    textColor: "#ff9a8f"
    rounded: "{rounded.kemer}"
    padding: "0.75rem 1.5rem"
  button-tehlike-hover:
    backgroundColor: "{colors.kizil}"
    textColor: "{colors.isik}"
  button-simge:
    backgroundColor: "transparent"
    textColor: "{colors.murekkep-2}"
    rounded: "{rounded.daire}"
    padding: "0.5rem"
    size: "2.5rem"
  rozet:
    backgroundColor: "{colors.murekkep}"
    textColor: "{colors.perde}"
    typography: "{typography.label}"
    rounded: "{rounded.hap}"
    padding: "0.25rem 0.75rem"
  rozet-oda:
    backgroundColor: "{colors.oda-3}"
    textColor: "{colors.safran}"
    rounded: "{rounded.hap}"
  perde:
    backgroundColor: "{colors.perde}"
    textColor: "{colors.murekkep}"
    rounded: "{rounded.kose}"
    padding: "2rem"
  perde-ince:
    backgroundColor: "{colors.perde}"
    textColor: "{colors.murekkep}"
    rounded: "{rounded.kose}"
    padding: "1.5rem"
  tasvir:
    backgroundColor: "{colors.murekkep}"
    textColor: "{colors.isik}"
    typography: "{typography.body-lg}"
    padding: "0.75rem 1.5rem 0.75rem 0.75rem"
    height: "3.5rem"
  tasvir-dogru:
    backgroundColor: "{colors.yaprak}"
    textColor: "{colors.isik}"
  tasvir-yanlis:
    backgroundColor: "{colors.kizil-koyu}"
    textColor: "{colors.isik}"
  tasvir-oda:
    backgroundColor: "{colors.oda-3}"
    textColor: "{colors.isik}"
    height: "4.5rem"
  tasvir-oda-secili:
    backgroundColor: "{colors.perde}"
    textColor: "{colors.murekkep}"
  input:
    backgroundColor: "rgb(255 244 220 / 55%)"
    textColor: "{colors.murekkep}"
    typography: "{typography.body}"
    rounded: "{rounded.kose}"
    padding: "0.5rem 0.75rem"
    height: "2.75rem"
  input-focus:
    backgroundColor: "#fff4dc"
  nav-link:
    textColor: "{colors.isik-soluk}"
    rounded: "{rounded.kemer}"
    padding: "0.5rem 1rem"
  nav-link-active:
    backgroundColor: "{colors.perde}"
    textColor: "{colors.murekkep}"
---

# Design System: Quizzard

## Overview

**Creative North Star: "Karagöz Perdesi"**

Quizzard, karanlık bir odada yanan tek bir Karagöz perdesidir. TV ışıklı perdedir; telefonlar, tasvirleri perdeye bastıran sopalardır. Ekranın geri kalanı oda: patlıcan-siyahı, sessiz, ahşap çerçeveli. Göz her zaman önce perdeye gider; soru orada, gölge mürekkebiyle ve anıtsal boyutta yazılır.

Cevaplar deri tasvirlerdir: sivri kemerli sol uçlu, sağ ucu eklem çentikli, zımbalı plakalar; her birinin içinde renkli deriyle kaplanmış, harfli bir "göz" vardır. Derinlik bir gölge süsü değil, perdeye uzaklığın ölçüsüdür: perdeden uzak tasvirin gölgesi geniş ve yumuşak, perdeye bastırılanınki neredeyse sıfır. Seçmek, bastırmaktır; doğru tasvir yaprak yeşilinde perdede kalır, yanlışı sopasından kayıp yana yatar ("ters tepen büyü").

Hareket dili cimridir: perde ilk göründüğünde bir kez yanar, sonra yalnızca tasvir fiziği vardır; `prefers-reduced-motion` altında hepsi kapanır. Paket editörü gibi iş yüzeyleri aynı dünyayı ölçülü kullanır: ince perde, aynı tipografi, oyun efekti yok. Ürünün reddettiği kategori varsayılanı mor gece göğü üstünde dört renkli cevap kutusudur (Kahoot görünümü).

**Key Characteristics:**
- Koyu oda zemini, içinde tek bir ışıklı safran perde; perde üstünde metin her zaman mürekkep rengindedir.
- Derinlik = perdeye uzaklık; üç adımlı gölge sözlüğü (uzak, yakın, bitişik).
- Kemerli üst köşeler: butonlar ve tasvirler deri kesimi gibi üstten yuvarlak, alttan neredeyse düz.
- Her şıkkın harfli bir gözü vardır; renk tek başına anlam taşımaz.
- Tek ışık yanması, sonra yalnızca fizik; azaltılmış harekette hareket yok.

## Colors

Sıcak, dar bir palet: kızıl-kahve bir karanlık, ortasında tek bir yanık safran ışık ve tasvir boyası olarak dört doygun pigment.

### Primary
- **Perde Işığı** (perde): Işıklı sahne yüzeyinin rengi. Merkezde bu renk, kenarlara doğru **Yanık Perde Kenarı** (perde-kenar) tonuna radyal geçiş yapar; üstte ek bir sıcak parıltı katmanı vardır. Aktif gezinme bağlantısı, ilerleme çubuğunun dolu kısmı, oda kodu madalyonu ve telefondaki seçili tasvir de bu ışığı taşır.

### Secondary
- **Kök Boya Kızılı** (kizil): Birincil buton, ilk şıkkın gözü, hatalı alan çizgisi ve imleç rengi. Anlam karşılığı `--yanlis`.
- **Koyu Kızıl** (kizil-koyu): Yanlış cevaplanan tasvirin zemini, alan hata metni ve tur sonu skor rakamı.

### Tertiary
Tasvir gözlerinin dört boyası; sıra `li:nth-child(4n+…)` ile sabittir: kızıl, **Çivit** (civit), **Yaprak** (yaprak), **Safran** (safran).
- **Yaprak** (yaprak): Doğru cevabın zemini (`--dogru`) ve editördeki doğru şık radyosunun vurgu rengi.
- **Safran** (safran): Koyu zemindeki bağlantılar, metin seçimi, oda tonundaki rozet metni.
- **Çivit** (civit): Yalnızca ikinci şıkkın gözü.

### Neutral
- **Oda** (oda): Sayfa zemini; her şeyin içinde durduğu karanlık.
- **Oda 2 / Oda 3** (oda-2, oda-3): Sönük paket kartı zemini; ikincil buton üzerine gelme, telefondaki bekleyen tasvir, ilerleme çubuğu yuvası ve oyuncu tasvirleri.
- **Ahşap Çerçeve** (cerceve) ve **Açık Ahşap** (cerceve-acik): Perdeyi ve paket kartını saran çerçeve; ikincil buton kenarı, oyuncu sopası, kaydırma çubuğu.
- **Gölge Mürekkebi** (murekkep): Perde üstündeki tüm metin, tasvirlerin deri zemini, rozet zemini.
- **Soluk Mürekkep** (murekkep-2): Perde üstündeki ikincil metin ve kategori satırı.
- **Kandil Işığı** (isik) ve **Soluk Işık** (isik-soluk): Oda üstündeki birincil ve ikincil metin.
- **Odak Işığı** (odak): Genel `:focus-visible` dış çizgisi (3px, 3px boşluk).

### Named Rules
**The Tek Perde Rule.** Bir ekranda tek bir yanan perde vardır ve göz önce ona gider. Perde rengi oda üzerinde geniş yüzey olarak başka yerde kullanılmaz; sönük paket kartı ancak üzerine gelinince ya da odaklanınca yanar.

**The Mürekkep Rule.** Perde üstündeki metin mürekkep (murekkep, murekkep-2) rengindedir; oda üstündeki metin ışık (isik, isik-soluk) rengindedir. Bir bileşen perdeye girince renkleri tersine döner (ör. ikincil buton perde üstünde mürekkep kenarlı olur).

**The Harfli Göz Rule.** Şık rengi tek başına anlam taşımaz; her tasvirin gözünde A–F harfi vardır ve TV'deki şıkla telefondaki butonu bu harf bağlar.

## Typography

**Display Font:** Rozha One (yedek: Atkinson Hyperlegible Next, serif), yalnızca 400; kendi sunucumuzdan (@fontsource).
**Body Font:** Atkinson Hyperlegible Next (yedek: system-ui, sans-serif), 400 ve 700; kendi sunucumuzdan.

**Character:** Rozha One, yüksek kontrastlı ve kama serifli bir sahne harfidir; kesilmiş deri gibi keskin kenarlar taşır ve Türkçenin bütün harflerini (İ, ı, Ş, Ğ dahil) kapsar; Atkinson Hyperlegible Next ise 2–4 metreden ve telefonda okunurluğu üstlenir. Gösteri harfi sahnede, metin harfi işte.

### Hierarchy
- **Display** (400, clamp 2.5rem–4.5rem, 1.1): Sayfa başlığı ve tur sonu başlığı. 40rem altında headline boyutuna iner.
- **Headline** (400, clamp 2rem–2.75rem, 1.1): Perde üstündeki soru metni, boş durum başlığı, vitrin bölümleri.
- **Title** (400, 1.6rem, 1.1): Paket kartı başlığı, diyalog başlığı, editör soru başlığı, geri bildirim cümlesi, marka adı, skor rakamları.
- **Body Large** (400/700, 1.25rem, 1.5): Sayfa giriş satırı, skor satırı; tasvir metni 700 ağırlıkta bu boyuttadır (40rem altında 1rem).
- **Body** (400, 1rem, 1.5): Varsayılan metin; butonlar 700.
- **Label** (700, 0.875rem, 0.02em): Form etiketleri, rozetler, kategori satırı, alan hataları.

Host (TV) ekranında boyutlar rem değil `--host-birim: min(1vw, 1.78vh)` ile ölçeklenir: soru 5.6, oda kodu 4.4, başlık ve şıklar 2.6, sayaç 2, oyuncu adları 1.7 birim.

### Named Rules
**The Sahne Harfi Rule.** Rozha One yalnızca başlıklarda, rakamlarda (skor, oda kodu) ve tasvir gözündeki harfte kullanılır; her zaman 400 ağırlıkta. Gövde, etiket ve buton metni Atkinson'dır.

**The Sabit Rakam Rule.** `strong` ve `.sayi` içindeki rakamlar `tabular-nums` ile dizilir; skor değişirken satır kıpırdamaz.

## Layout

Masaüstü/genel kabuk: üst çubuk ve sayfa gövdesi 64rem en fazla genişlikte ortalanır; sayfa dolgusu 1.5rem yan, 4.5rem alt. Oyun ve tur sonu sütunu 44rem, paket formu 45rem, diyalog 28rem ile sınırlıdır. Paket ızgarası `minmax(16rem, 1fr)` ile kendini doldurur, 1.5rem aralıkla.

Boşluk ritmi 4'ün katlarıdır (s-1 … s-8); bileşen içi aralık çoğunlukla s-3 / s-4, bölümler arası s-5 / s-6, vitrin bölümleri s-7.

**Host (TV):** Çerçeve ekranı tamamen kaplar (100vh, en az 32rem). Üç satırlı ızgara: üst kenarda paket adı ve sağ üstte perdenin üstüne taşan oda kodu madalyonu; ortada perde; alt kenarda oyuncu sopaları. Perde içinde sayaç satırı, ortada en fazla 28ch genişliğinde soru, altta tek sırada yan yana şıklar.

**Oyuncu (telefon):** En fazla 30rem, `100dvh`; üstte ad ve puan rozeti, ardından ince perde şeridi (sayaç ve soru), en altta başparmak bölgesinde tam genişlikte alt alta dizilmiş şıklar (en az 4.5rem yükseklik, 1rem aralık). Alt dolgu `env(safe-area-inset-bottom)` hesaba katar.

Tek kırılım 40rem: altında perde çerçevesi 0.5rem'e, dolgusu 1.5rem'e, sayfa başlığı headline boyutuna, tasvir metni 1rem'e iner.

## Elevation & Depth

Derinlik perdeye uzaklıktır. Gölgeler her zaman mürekkep tonlu (`rgb(27 15 18 / …)`), aşağı düşen ve negatif yayılımlıdır; bir şey perdeye yaklaştıkça gölgesi daralır. Oda üstündeki koyu yüzeyler (ikincil buton, tehlike butonu, simge butonu) gölgesizdir; gölge yalnızca perdeyle ilişkisi olan nesnelerde anlam taşır.

### Shadow Vocabulary
- **Uzak** (`box-shadow: 0 1.1rem 1.6rem -0.4rem rgb(27 15 18 / 55%)`): Perdeden uzakta bekleyen tasvir, üzerine gelinen birincil buton, bekleyen oyuncu tasviri.
- **Yakın** (`box-shadow: 0 0.35rem 0.6rem -0.2rem rgb(27 15 18 / 45%)`): Dinlenen birincil buton, oda kodu madalyonu.
- **Bitişik** (`box-shadow: 0 0.05rem 0.1rem rgb(27 15 18 / 40%)`): Perdeye bastırılmış nesne; basılan buton, seçili ve doğru tasvir, cevaplamış oyuncu.
- **Oda gölgesi** (`box-shadow: 0 1.5rem 3rem -1rem rgb(0 0 0 / 70%)`): Perdenin ve host çerçevesinin odaya düşürdüğü gölge.
- **Elde tutulan** (`box-shadow: 0 1.2rem 1.6rem -0.6rem rgb(0 0 0 / 80%)`): Telefondaki, oyuncunun elinde bekleyen tasvirler.

### Named Rules
**The Bastır Rule.** Seçim ve basma, gölgeyi uzak/yakın'dan bitişik'e indirir ve nesneyi 1px aşağı iter. Hover ise nesneyi kaldırır (−1px / −2px) ve gölgeyi açar. Gölge hiçbir zaman süs olarak eklenmez.

**The Ters Tepen Büyü Rule.** Yanlış tasvir gözünün hizasındaki menteşe noktasından (`transform-origin: 1.5rem 50%`) 620ms'de yana yatar (4deg, 8px aşağı) ve gölgesi uzaklaşır. Azaltılmış harekette yalnızca son duruş gösterilir.

## Shapes

İki köşe dili vardır. **Kemer:** üstte geniş, altta dar yarıçaplı eliptik köşeler; deri tasvirin kesik başı. Butonlar ve gezinme bağlantıları kemeri (kemer) kullanır. Cevap tasvirleri köşe değil, **deri kesimi** kullanır: `--kesim-sol` (sivri kemer) ve `--kesim-sag` (eklem çentiği) SVG maskeleri iki uca, düz bir şerit ortaya yerleşir; tasvir her genişlikte uçları bozulmadan uzar (uç genişliği `--uc`). **Köşe:** perde, paket kartı ve alanlar için sade 0.5rem köşe (kose); alanlarda yalnızca üst köşeler yuvarlaktır, alt kenar mürekkep çizgisidir. Hap (rozet, ilerleme çubuğu) ve daire (simge butonu, tasvir gözü, madalyon) yardımcı biçimlerdir.

Perdenin çerçevesi kalın ahşap kenardır (0.75rem; ince perdede 0.375rem). Tasvirin üst kenarında iri ve ufak zımba deliklerinden dizili bir süs, alt kenarında ince bir delik sırası vardır; delikler arkadaki ışığın rengini (`--delik`: perdede perde, odada oda) taşır. Tasvirin gölgesi `filter: drop-shadow` ile silüeti izler (`--golge-uzak` / `--golge-yakin` / `--golge-bitisik`).

## Components

### Buttons
Dokunsal, kemerli ve perdeye uzaklıkla konuşan.
- **Shape:** Küçük kemer (rounded.kemer); en az 2.75rem yükseklik, 2px kenar.
- **Birincil:** Kızıl zemin, kandil ışığı metin, 700 ağırlık; dinlenirken yakın gölge.
- **Hover / Active / Focus:** Hover'da −1px kalkar, uzak gölge, biraz açık kızıl; basınca +1px iner, bitişik gölge. Geçişler 140ms `cubic-bezier(0.16, 1, 0.3, 1)`. Odak: 3px odak ışığı dış çizgi.
- **İkincil:** Şeffaf, açık ahşap kenar, gölgesiz; hover'da oda-3 zemin. Perde üstünde mürekkep metin ve mürekkep kenar.
- **Tehlike:** Şeffaf, kızıl kenar, açık mercan metin; hover'da kızıl dolar.
- **Simge:** 2.5rem daire, soluk mürekkep simge; hover'da hafif mürekkep zemin, kalkma yok.
- **Disabled:** %50 opaklık, gölge yok.

Bağlantılar da `buttonClass()` ile aynı görünümü alabilir.

### Chips
- **Rozet:** Hap biçimli, mürekkep zemin üzerinde perde rengi metin, label tipografisi. Oda üstünde `oda` tonu: oda-3 zemin, safran metin. Paket kartında açık ahşap ince iç kenar alır.

### Cards / Containers
- **Perde (Stage):** Sistemin kart bileşeni; soru, form bölümleri, diyalog ve tur sonu bunun üstünde durur. Radyal safran ışık, 0.75rem ahşap çerçeve, 0.5rem köşe, içe düşen sıcak kenar karartısı ve oda gölgesi; dolgu 2rem. `thin` varyantı 0.375rem çerçeve ve 1.5rem dolgu. `lightUp` ile ilk göründüğünde 700ms'de bir kez yanar (parlaklık 0.55'ten tama).
- **Paket kartı:** Raftaki sönük perde: oda-2 zemin, 0.375rem ahşap çerçeve, ışık metin. Üzerine gelince ya da içindeki bir öğe odaklanınca perde ışığı 320ms'de yanar ve metin mürekkebe döner.

### Inputs / Fields
- **Style:** Perde üstünde yarı saydam açık kâğıt zemin, alt kenarda 2px mürekkep çizgisi, yalnızca üst köşeler yuvarlak; kızıl imleç. Etiket label tipografisinde, 0.25rem aralıkla üstte.
- **Focus:** 3px mürekkep dış çizgi (2px boşluk), zemin tam açık kâğıda döner.
- **Error:** Alt çizgi kızıl, zemin pembeleşir; altında koyu kızıl, 700 ağırlıkta hata satırı.

### Navigation
- **Style:** Üst çubukta solda marka (sopalı tasvir işareti + title boyutunda Rozha One "Quizzard"), sağda bağlantılar. Bağlantılar soluk ışık renginde, 700 ağırlık, küçük kemer biçimi; hover'da ışık rengine döner; aktif bağlantı perde ışığıyla dolar ve mürekkep metin alır.

### Tasvir (cevap şıkkı)
Sistemin imza bileşeni. Mürekkep deri zeminli, deri kesimi silüetli, zımbalı tam genişlik buton; solda 2.25rem harfli göz (şık boyası ile perde ışığının radyal karışımı, mürekkep halkası), sağda body-large 700 metin. Durumlar: bekleyen (uzak gölge), hover (−2px), seçili (bitişik gölge, +1px, %99 ölçek, 3px mürekkep dış çizgi), doğru (yaprak zemin, bitişik gölge), yanlış (koyu kızıl, ters tepen büyü), soluk (%40 opaklık). Geçişler 320ms. Telefonda (`tasvirler--oda`) bekleyen tasvir oda-3 zeminli ve elde tutulan gölgeli; seçilen perde ışığıyla dolar.

### Host çerçevesi ve oyuncu sopaları
TV düzeni: ahşap çerçeve, perdenin sağ üstüne taşan mürekkep madalyonda perde rengi oda kodu (Rozha One, 0.08em aralık, perde ve çerçeve halkalı). Alt kenarda her oyuncu, sopası üstünde külahlı bir gölge oyunu kuklasıdır (`--kukla` SVG maskesi, delik göz); cevaplayınca perde ışığı alır, kalkar ve gölgesi bitişiğe iner.

## Do's and Don'ts

### Do:
- **Do** perde üstündeki her metni mürekkep (murekkep / murekkep-2), oda üstündeki her metni ışık (isik / isik-soluk) renginde tutun.
- **Do** derinliği yalnızca uzak / yakın / bitişik / oda gölgesi sözlüğüyle ifade edin; seçim ve basma gölgeyi bitişiğe indirir.
- **Do** her cevap şıkkına harfli göz verin ve göz boyasını sabit sırayla (kızıl, çivit, yaprak, safran) dağıtın.
- **Do** butonlarda kemer köşesini (rounded.kemer), cevap tasvirlerinde deri kesimi maskelerini, yüzeylerde 0.5rem köşeyi kullanın.
- **Do** başlık ve rakamlarda Rozha One'ı 400 ağırlıkta, diğer her şeyde Atkinson Hyperlegible Next'i kullanın.
- **Do** her animasyonu `prefers-reduced-motion: no-preference` arkasına koyun; perde girişte yalnızca bir kez yanar.
- **Do** host ekranındaki ölçüleri `--host-birim` ile ölçekleyin; TV 2–4 metreden okunur.

### Don't:
- **Don't** cevapları 2x2 renkli şekilli kutular olarak dizmeyin; mor gece göğü üstünde dört renkli kutu, ürünün reddettiği Kahoot görünümüdür.
- **Don't** anlamı yalnızca renge yüklemeyin; doğru/yanlış ve şık kimliği harf ve konumla da okunmalıdır.
- **Don't** bir ekranda ikinci bir yanan perde açmayın ve perde rengini oda üstünde geniş zemin olarak kullanmayın.
- **Don't** oda üstündeki koyu butonlara gölge eklemeyin; gölge perdeye uzaklık demektir.
- **Don't** Rozha One'ı kalınlaştırmayın ya da gövde metninde kullanmayın.

## Açık konular

Bunlar sistemin hedeflediği ama yapının henüz taşımadığı biçimlerdir; yeni yüzeyler bunları örnek almamalıdır.

- **Host ve oyuncu düzenleri yalnızca vitrinde.** `/tasarim/host` ve `/tasarim/oyuncu` dışında henüz gerçek bir oyun ekranında kullanılmıyor; ilk gerçek kullanımda ölçüler doğrulanmalı.
