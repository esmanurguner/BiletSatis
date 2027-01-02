# SahneBilet — Otobüs, Tren ve Uçak Bilet Satış Sistemi (Ön Yüz: RotaBilet)

## Canlı Demo ve API Linkleri
- **Canlı Demo (RotaBilet Frontend):** *Canlı yayın adımında eklenecek* *(yerel önizleme: `http://localhost:5500/index.html`)*
- **Canlı API / Swagger (SahneBilet.API):** *Canlı yayın adımında eklenecek* *(yerel API / Swagger: `http://localhost:5050/swagger`)*

> **Adlandırma Notu:** Çözüm, katmanlı backend projesi ve REST API adı **SahneBilet** olarak kalırken; web arayüzü markası **RotaBilet** (`RB` — *Otobüs • Tren • Uçak Bilet Portalı*) adıyla sunulmaktadır.

## Proje Özeti
Çankırı Karatekin Üniversitesi — Bilgisayar Teknolojileri Bölümü **Yapay Zeka Destekli Uygulama Geliştirme** dersi (Öğr. Gör. İsmail Karaman) kapsamında Clean Architecture ilkeleriyle geliştirilen şehirlerarası otobüs, tren ve uçak bilet satış uygulamasıdır. Kullanıcılar Türkiye'nin 81 ili arasında **44 firmaya** ait seferleri tarih, saat ve kabin sınıfına göre karşılaştırıp koltuk seçerek bilet satın alabilir; yöneticiler ise **Yönetim Paneli** üzerinden sefer, firma, şehir ve siparişleri tek ekrandan yönetebilir.

## Ekran Görüntüleri ve Demo Video

### Masaüstü Ana Sayfa ve Sefer Listesi
![RotaBilet masaüstü ana sayfa ve sefer listesi](assets/rotabilet-masaustu.png)

### Dinamik Koltuk Seçimi ve Fiyat Özeti
![RotaBilet koltuk seçimi ve dinamik fiyat özeti](assets/rotabilet-koltuk.png)

### Mobil Görünüm (`360 × 1050` — Yatay Taşma Yok)
<img src="assets/rotabilet-mobil.png" alt="RotaBilet mobil görünüm (360x1050)" width="320" />

- **60–90 sn Demo Video:** [RotaBilet Demo Videosu (Google Drive, 1:22)](https://drive.google.com/file/d/1kDAEI6xWzJ3JMVYkCNBG3VeGXURgGc7o/view?usp=sharing) *(81 il arama, koltuk seçimi, Gidiş-Dönüş akışı, Yönetim Paneli, 360×1050 mobil görünüm ve Swagger UI)*

## Temel Özellikler
- **81 İl Arama ve Hızlı Tarih Seçimi:** Türkiye'nin 81 ili arasında tıklanınca Türkçe/ASCII uyumlu arama açılan Nereden–Nereye seçici (`Frontend/js/cityPicker.js`), yön değiştirme (`⇄`), **Bugün / Yarın** hızlı tarih butonları (`#depTodayBtn`, `#depTomorrowBtn`) ve **Tek Yön / Gidiş-Dönüş** araması.
- **Akıcı Gidiş-Dönüş Akışı:** Gidiş-Dönüş seçildiğinde dönüş tarihi varsayılan olarak **Gidiş Tarihi + 1 gün** ayarlanır; gidiş koltukları kaydedilince kullanıcı **Dönüş Seferleri** bölümüne yönlendirilir, dönüş koltuğu kaydedilince **`#checkoutModal`** penceresi otomatik açılır ve seçili tarihte sefer yoksa **Önceki / Sonraki Gün** butonlarıyla tarih hızlıca değiştirilir.
- **Moda Özel 44 Firma ve Aranabilir Firma Filtresi:** **Otobüs** (35 firma), **Tren** (4 TCDD hattı) ve **Uçak** (5 havayolu) sekmelerine göre filtrelenen aranabilir `#companyPicker` (`Frontend/js/companyPicker.js`), **En Ucuz / En Hızlı** rozetleri ve rota zaman çizelgesi.
- **Araç Tipine Özel Kabin ve Koltuk Seçimi:** `.cabin-bus`, `.cabin-train` ve `.cabin-flight` (`Bus2Plus1`, `Bus2Plus2`, `Train2Plus2`, `Flight3Plus3`) kabin düzenleri, kabin/koltuk sınıfına göre sunucu taraflı ücret hesaplama, özet panelinde **Bilgilerimle Doldur** ve **Seçimi Temizle** düğmeleri, `IsConcurrencyToken` korumalı koltuk kilitleme, 8 karakterli PNR üretimi ve kalkış öncesi iptal.
- **Yönetim Paneli ve Responsive Tasarım:** Admin sekmesinde istemci taraflı hesaplanan özet sayaçları (**Sefer**, **Firma**, **Şehir**, **Sipariş**), `#adminSearchInput` ile anlık tablo/kart araması, tüm sekmelerde (*Seferler, Firmalar, Şehirler, Tüm Siparişler*) tutarlı **arama kutusu → liste/tablo → yeni ekleme formu** sırası, `>=768px` masaüstü tablosu ve `<=767px` mobil kart görünümü; ayrıca `Pasife Al` / `Sil` / `Seferi Oluştur` aksiyonları, UTC → TR (+3) saat dönüşümü ve tüm ekranlarda `loading`, `empty`, `error`, `success` durum yönetimi.

## Mimari ve Proje Yapısı (Clean Architecture)
Ön yüz veritabanına doğrudan erişmez; tüm veri alışverişi yalnızca **SahneBilet** RESTful API üzerinden gerçekleştirilir. Bağımlılık yönü `API -> Infrastructure / Application -> Domain` şeklindedir:

- `src/SahneBilet.Domain/` — Çekirdek varlıklar (`City`, `Company`, `Trip`, `TripSeat`, `TicketOrder`, `TicketItem`), enum tanımları ve domain istisnaları.
- `src/SahneBilet.Application/` — Request/Response DTO'ları, FluentValidation kuralları, `I...Service` ve `IRepository<T>` / `IUnitOfWork` arayüzleri, koltuk ve sunucu taraflı fiyat hesaplama mantığı.
- `src/SahneBilet.Infrastructure/` — EF Core `AppDbContext`, Generic ve özel repository sınıfları, ASP.NET Core Identity (`Admin` / `User`), Code-First Migration'lar ve idempotent 81 il / 44 firma seed verileri.
- `src/SahneBilet.API/` — REST Controller'lar, Swagger/OpenAPI, `ProblemDetails` tabanlı Global Exception Handling, JWT kimlik doğrulama, CORS, rate limiting ve DI yaşam süresi kayıtları (`AddScoped` / `AddTransient` / `AddSingleton`).
- `Frontend/` — Yalnızca API tüketen, mobil öncelikli **RotaBilet** HTML5/CSS3/Vanilla JS istemcisi.
- `tests/SahneBilet.Tests/` — İş mantığı ve fiyat/koltuk kuralları için izole xUnit birim testleri.
- `assets/` — Tarayıcı çubuğu veya kişisel bilgi içermeyen masaüstü, koltuk seçimi ve mobil ekran görüntüleri.
- `docs/` — ER diyagramı, Postman API koleksiyonu ve çoklu ajan bağlantı dokümanları.

### Dokümantasyon ve Bağlantılar
- **ER Diyagramı:** [docs/er-diyagrami.md](docs/er-diyagrami.md)
- **Postman API Koleksiyonu:** [docs/api-collection.json](docs/api-collection.json)
- **Antigravity Ajan–Skill–Rule Haritası:** [docs/ajan-baglanti-haritasi.md](docs/ajan-baglanti-haritasi.md)
- **Kök Orkestrasyon Rehberi:** [AGENTS.md](AGENTS.md)
- **Prompt ve Müdahale Günlüğü:** [PROMPTS.md](PROMPTS.md)

## Kullanılan Teknolojiler ve Yapay Zeka Araçları
- **Backend:** .NET 8, ASP.NET Core Web API, Entity Framework Core Code-First (yerelde SQLite; bulutta PostgreSQL / SQL Server uyumlu), ASP.NET Core Identity, JWT, FluentValidation, Swagger/OpenAPI, xUnit.
- **Frontend (RotaBilet):** HTML5, CSS3, Vanilla JavaScript (ES Modülleri; `textContent` / `createElement` / `createElementNS` ile XSS korumalı DOM).
- **Yapay Zeka ve Orkestrasyon Araçları:** Google Antigravity IDE, `.agents/` çoklu ajan mimarisi (yönetici + uzman/denetim ajanları, 7 `SKILL.md` yeteneği ve kural dosyaları), `/plan`, `/grill-me`, `/teamwork` slash komutları ve `@bilet-katmanli-mimari` / `@guvenlik-denetci` çağrıları.

## Doğrulama Özeti
- **Canlı Tarayıcı Kabul Testleri:** `64/64` canlı headless Microsoft Edge (CDP) kabul testi geçti (`1280x800`, `768x900` ve `360x780` görünümlerinde yatay taşma yok).
- **Birim Testleri:** `14/14` xUnit birim testi (`tests/SahneBilet.Tests`) geçti.
- **Derleme ve Kalite:** `dotnet build` çıktısında `0` derleme hatası ve `0` null güvenliği/derleyici uyarısı; XSS güvenliği (`textContent`/`createElement`) doğrulandı.
- **Görsel Gizlilik ve Depo Hijyeni:** `assets/` ekran görüntüleri tarayıcı çubuğu veya gerçek kişisel bilgi içermez; `appsettings.Development.json`, `bin/`, `obj/`, `.vs/`, `node_modules/`, `*.db` ve `*.sqlite` dosyaları `.gitignore