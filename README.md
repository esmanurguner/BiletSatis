# SahneBilet — Otobüs, Tren ve Uçak Bilet Satış Sistemi

* **Canlı Demo (Frontend):** Henüz yayınlanmadı (canlıya alındıktan sonra tıklanabilir URL buraya eklenecek)
* **Canlı API / Swagger:** Henüz yayınlanmadı (canlıya alındıktan sonra tıklanabilir `/swagger` URL buraya eklenecek)

Çankırı Karatekin Üniversitesi — Bilgisayar Teknolojileri Bölümü **Yapay Zeka Destekli Uygulama Geliştirme** dersi (Öğr. Gör. İsmail Karaman) kapsamında geliştirilen Clean Architecture tabanlı şehirlerarası otobüs, tren ve uçak bilet satış uygulamasıdır.

## Proje Özeti ve Temel Özellikler
* **Çok Modlu Sefer Arama:** Otobüs, Tren ve Uçak sekmeleri; **Nereden → Nereye** şehir seçimi, **Tek Yön / Gidiş-Dönüş** tarih arama ve firma/fiyat/saat sıralama
* **Firma Bazlı Dinamik Ücretlendirme:** Aynı rota ve tarihte farklı firmaların sefer saatine ve koltuk/kabin tipine (`2+1`, `Standart`, `Business`) göre değişen şeffaf bilet fiyatları
* **Görsel Koltuk Seçimi ve PNR:** Araç tipine göre (`2+1`, `2+2`, `3+3`) koltuk haritası, atomik koltuk kilitleme, sunucu taraflı fiyat doğrulama, PNR üretimi ve **Biletlerim** üzerinden bilet iptali
* **Kimlik Doğrulama ve Admin Yönetimi:** ASP.NET Core Identity ile kayıt/giriş/çıkış (`Admin` ve `User` rolleri) ve Admin için şehir, firma, sefer ve fiyat yönetim paneli
* **RESTful API + Kalite Güvencesi:** Swagger/OpenAPI + Global Exception Handling (`ProblemDetails`) + FluentValidation + xUnit birim testleri + mobil/masaüstü uyumlu (`360px` / `768px` / `1280px+`) responsive Frontend

## Mimari ve Çoklu Ajan Yapısı
* **ER Diyagramı:** [docs/er-diyagrami.md](docs/er-diyagrami.md)
* **Antigravity Ajan–Skill–Rule Bağlantıları:** [docs/ajan-baglanti-haritasi.md](docs/ajan-baglanti-haritasi.md)
* **Kök Orkestrasyon Dosyası:** [AGENTS.md](AGENTS.md)

## Kullanılan Teknolojiler ve AI Araçları
* .NET 8, ASP.NET Core Web API, EF Core Code-First, Identity, FluentValidation, Swagger/OpenAPI, xUnit
* HTML5, CSS3, Vanilla JavaScript
* Google Antigravity IDE (çoklu ajan, `SKILL.md` ve tetikleyicili `rules` mimarisi)

## Yerel Kurulum Adımları
1. Depoyu klonlayın ve kök dizindeki `appsettings.example.json` dosyasını `src/SahneBilet.API/appsettings.Development.json` olarak kopyalayıp kendi yerel değerlerinizi (`Jwt:Key`, `Seed` parolaları) girin.
2. `dotnet build` ve `dotnet test` komutlarıyla derleme/test doğrulaması yapın.
3. `dotnet ef database update --project src/SahneBilet.Infrastructure --startup-project src/SahneBilet.API` ile veritabanını hazırlayın.
4. `dotnet run --project src/SahneBilet.API` ile API'yi başlatın ve `Frontend/` klasörünü yerel bir HTTP sunucusuyla (`python -m http.server 5500`) açın.

## Ekran Görüntüleri ve Demo Video
* Masaüstü ve mobil ekran görüntüleri `assets/` klasörüne eklenecektir.
* 60–90 saniyelik demo video bağlantısı yayınlandıktan sonra eklenecektir.

## Yapay Zeka Kullanım Beyanı
Bu proje, Google Antigravity IDE üzerinde kurulan 1 yönetici ve 5 uzman ajandan (biri salt okunur denetçi) oluşan çoklu ajan mimarisi, 7 modüler `SKILL.md` yeteneği ve 6 kural dosyası rehberliğinde yapay zeka desteğiyle geliştirilmiştir. Tüm mimari kararlar, kod incelemeleri ve test doğrulamaları geliştirici tarafından gözden geçirilip onaylanmış; kullanılan kritik promptlar ve manuel müdahaleler `PROMPTS.md` dosyasında kayıt altına alınmıştır.
