# SahneBilet — Otobüs, Tren ve Uçak Bilet Satış Sistemi

* **Canlı Demo (Frontend):** Henüz yayınlanmadı (yerel önizleme: `http://localhost:5500/index.html`)
* **Canlı API / Swagger:** Henüz yayınlanmadı (yerel API / Swagger: `http://localhost:5050/swagger`)

Çankırı Karatekin Üniversitesi — Bilgisayar Teknolojileri Bölümü **Yapay Zeka Destekli Uygulama Geliştirme** dersi (Öğr. Gör. İsmail Karaman) kapsamında geliştirilen Clean Architecture tabanlı şehirlerarası otobüs, tren ve uçak bilet satış uygulamasıdır.

## Proje Özeti ve Temel Özellikler
* **81 İl ve Aranabilir Nereden–Nereye Seçimi:** Türkiye'nin 81 ili (Otogar, Tren Garı ve Havalimanı göstergeleriyle) tıklanınca açılan Türkçe/ASCII uyumlu canlı arama kutusu ve şehir değiştirme (`⇄`) desteğiyle seçilir (`Frontend/js/cityPicker.js`).
* **Moda Özel 44 Taşıyıcı Firma ve Sefer Arama:** **Otobüs** (35 ulusal/bölgesel firma), **Tren** (4 TCDD Taşımacılık hattı) ve **Uçak** (5 iç hat havayolu şirketi) sekmeleri; seçili ulaşım türüne göre otomatik filtrelenen firma listesi, **Tek Yön / Gidiş-Dönüş** tarih arama ve kalkış saati, fiyat veya süreye göre sıralama.
* **Firma ve Kabin Sınıfına Göre Fiyatlandırma:** Aynı güzergah ve tarihte farklı firmaların sefer saatine ve koltuk/kabin tipine (`Standart`, `2+1 Tekli / Comfort`, `Business`) göre değişen şeffaf bilet ücretleri.
* **Görsel Koltuk Haritası ve PNR Yönetimi:** Araç tipine göre (`Bus2Plus1`, `Bus2Plus2`, `Train2Plus2`, `Flight3Plus3`) koltuk haritası, eşzamanlılık korumalı (`IsConcurrencyToken`) atomik koltuk kilitleme, sunucu taraflı fiyat doğrulama, 8 karakterli PNR üretimi ve **Biletlerim** üzerinden kalkış öncesi bilet iptali.
* **Kimlik Doğrulama, Güvenlik ve Admin Yönetimi:** ASP.NET Core Identity ile kayıt/giriş/çıkış (`Admin` ve `User` rolleri), brute-force lockout koruması, `/api/auth` rate limiting ve Admin için şehir, firma, sefer, fiyat ve tüm siparişleri yönetim paneli.
* **RESTful API + Kalite Güvencesi:** Swagger/OpenAPI + Global Exception Handling (`ProblemDetails`) + FluentValidation + 14 xUnit birim testi (`tests/SahneBilet.Tests`) + Postman koleksiyonu (`docs/api-collection.json`) + mobil/masaüstü uyumlu (`360px` / `768px` / `1280px+`) responsive Frontend.

## Mimari ve Çoklu Ajan Yapısı
* **ER Diyagramı:** [docs/er-diyagrami.md](docs/er-diyagrami.md)
* **Postman API Koleksiyonu:** [docs/api-collection.json](docs/api-collection.json)
* **Antigravity Ajan–Skill–Rule Bağlantıları:** [docs/ajan-baglanti-haritasi.md](docs/ajan-baglanti-haritasi.md)
* **Kök Orkestrasyon Dosyası:** [AGENTS.md](AGENTS.md)

## Kullanılan Teknolojiler ve AI Araçları
* .NET 8, ASP.NET Core Web API, EF Core Code-First (SQLite yerel, PostgreSQL/SQL Server uyumlu), Identity, FluentValidation, Swagger/OpenAPI, xUnit
* HTML5, CSS3, Vanilla JavaScript (ES Modülleri, `textContent` / `createElement` ile XSS korumalı DOM)
* Google Antigravity IDE (çoklu ajan, `SKILL.md` ve tetikleyicili `rules` mimarisi)

## Yerel Kurulum Adımları
1. Depoyu klonlayın ve kök dizindeki `appsettings.example.json` dosyasını `src/SahneBilet.API/appsettings.Development.json` olarak kopyalayıp yerel geliştirme değerlerinizi (`Jwt:Key`, `Seed` parolaları) girin.
2. `dotnet build` ve `dotnet test` komutlarıyla derleme ve 14 xUnit birim testini doğrulayın.
3. Gerekirse `dotnet tool restore` ardından `dotnet ef database update --project src/SahneBilet.Infrastructure --startup-project src/SahneBilet.API` komutunu çalıştırın (API açılışta da `MigrateAsync()` ve idempotent 81 il / 44 firma tohumlamasını otomatik uygular).
4. `dotnet run --project src/SahneBilet.API` ile API'yi `http://localhost:5050` adresinde başlatın ve `Frontend/` klasörünü yerel bir HTTP sunucusuyla (`python -m http.server 5500`) açarak `http://localhost:5500/index.html` adresine gidin.

## Ekran Görüntüleri ve Demo Video
* Masaüstü ve mobil ekran görüntüleri `assets/` klasörüne eklenecektir.
* 60–90 saniyelik demo video bağlantısı yayınlandıktan sonra eklenecektir.

## Yapay Zeka Kullanım Beyanı
Bu proje, Google Antigravity IDE üzerinde kurulan 1 yönetici ve 5 uzman ajandan (biri salt okunur denetçi) oluşan çoklu ajan mimarisi, 7 modüler `SKILL.md` yeteneği ve 6 kural dosyası rehberliğinde yapay zeka desteğiyle geliştirilmiştir. Tüm mimari kararlar, kod incelemeleri ve test doğrulamaları geliştirici tarafından gözden geçirilip onaylanmış; kullanılan kritik promptlar ve manuel müdahaleler `PROMPTS.md` dosyasında kayıt altına alınmıştır.
