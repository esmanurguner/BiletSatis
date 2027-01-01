---
description: "SahneBilet (Otobüs, Tren ve Uçak Bilet Satış Sistemi) için Clean Architecture mimarisini, derleme/test komutlarını ve 6 ajanlı orkestrasyon işleyişini tanımlar."
---

# SahneBilet — Çalışma Alanı Rehberi (AGENTS.md)

Bu dosya Google Antigravity IDE'de her oturumda otomatik yüklenen kök çalışma alanı kuralıdır. **SahneBilet**, şehirlerarası otobüs, tren ve uçak seferlerinin tarih, güzergah (nereden–nereye), sefer saati ve firma bazlı ücretlerle listelendiği, görsel koltuk seçimi ve PNR üretimiyle bilet satın alma işlemlerinin yönetildiği katmanlı bir web uygulamasıdır.

## 1. Proje Mimarisi (Clean Architecture + Ayrı Responsive Frontend)

Uygulama tek katmanlı yapılamaz. Arayüz veritabanına **asla** doğrudan bağlanmaz; tüm iletişim RESTful API üzerinden yürütülür.

```text
SahneBilet/
├── src/
│   ├── SahneBilet.Domain/          # Varlıklar (City, Company, Trip, TripSeat, TicketOrder, TicketItem), Enum'lar, Domain istisnaları
│   ├── SahneBilet.Application/     # DTO'lar, FluentValidation, I...Service arayüzleri, fiyat/koltuk hesaplayıcıları, iş kuralları
│   ├── SahneBilet.Infrastructure/  # EF Core DbContext, Generic/Özel Repository'ler, Identity, Migrations, Seed Data
│   └── SahneBilet.API/             # REST Controller, Swagger/OpenAPI, Global Exception Handling, CORS, DI
├── tests/
│   └── SahneBilet.Tests/           # xUnit iş mantığı, fiyatlandırma ve servis birim testleri
├── Frontend/                       # Mobil öncelikli HTML5/CSS3/JS istemcisi (yalnızca API tüketir)
├── docs/                           # ER diyagramı, ajan bağlantı haritası, Postman koleksiyonu
├── assets/                         # Masaüstü ve mobil ekran görüntüleri
└── .agents/                        # Antigravity çoklu ajan, skill ve kural tanımları
    ├── agents/                     # 1 Yönetici + 5 Uzman Ajan
    ├── skills/                     # 7 Modüler SKILL.md yeteneği
    └── rules/                      # 6 Tetikleyicili kural dosyası
```

### Temel Teknolojiler ve Roller
* **Backend:** .NET 8, ASP.NET Core Web API, EF Core Code-First, Generic Repository + UnitOfWork, Dependency Injection (`AddScoped` / `AddTransient` / `AddSingleton`), ASP.NET Core Identity (`Admin` ve `User` rolleri), FluentValidation, Swagger/OpenAPI.
* **Veritabanı:** Yerel geliştirmede SQLite (veya SQL Server); canlı yayında kalıcı bulut veritabanı (PostgreSQL - Neon/Supabase veya Azure SQL).
* **Frontend:** Responsive HTML5, CSS3, Vanilla JS (fetch ile RESTful API iletişimi, görsel koltuk haritası, PNR yönetimi).
* **Test ve Dokümantasyon:** xUnit birim testleri, `docs/api-collection.json` (Postman koleksiyonu), Mermaid ER diyagramı.

## 2. Derleme, Migration ve Çalıştırma Komutları

Proje `src/` ve `tests/` altına oluşturulduktan sonra kök dizinden çalıştırılacak standart komutlar:

```bash
# Çözümü derle ve null/derleyici uyarılarını kontrol et
dotnet build

# Tüm xUnit birim testlerini çalıştır
dotnet test

# API projesini yerelde başlat (Swagger: /swagger)
dotnet run --project src/SahneBilet.API

# EF Core Code-First migration oluşturma
dotnet ef migrations add InitialCreate --project src/SahneBilet.Infrastructure --startup-project src/SahneBilet.API

# Veritabanını güncelleme
dotnet ef database update --project src/SahneBilet.Infrastructure --startup-project src/SahneBilet.API
```

## 3. Çoklu Ajan Orkestrasyonu ve Bağlantı Haritası

İstekler tek sohbetten plansız yürütülmez; önce yönetici ajan tarafından ayrıştırılır, ardından ilgili uzman ajanlara sırayla devredilir. Ayrıntılı diyagram için [docs/ajan-baglanti-haritasi.md](docs/ajan-baglanti-haritasi.md) dosyasına bakın.

| Ajan Dosyası | Rol | Yetki | Bağlı Yetenekler (`SKILL.md`) | Öncelikli Kurallar |
| --- | --- | --- | --- | --- |
| [sahne-orkestrator](.agents/agents/sahne-orkestrator.md) | Yönetici / Orkestratör | Planlama ve yönlendirme | Tüm yeteneklerin kapsamını koordine eder | [kodlama-ve-mimari](.agents/rules/kodlama-ve-mimari-kurallari.md), [test-ve-git-hijyen](.agents/rules/test-ve-git-hijyen-kurallari.md) |
| [bilet-mimari](.agents/agents/bilet-mimari.md) | Mimari ve Veri Modeli Uzmanı | Okuma/Tasarım (`.md`, taslak) | [bilet-katmanli-mimari](.agents/skills/bilet-katmanli-mimari/SKILL.md), [bilet-veritabani-migration](.agents/skills/bilet-veritabani-migration/SKILL.md) | [kodlama-ve-mimari](.agents/rules/kodlama-ve-mimari-kurallari.md), [veritabani-ve-migration](.agents/rules/veritabani-ve-migration-kurallari.md) |
| [etkinlik-gelistirici](.agents/agents/etkinlik-gelistirici.md) | Backend / API ve Identity Uzmanı | Yazma (`src/`) | [bilet-servis-ve-dto](.agents/skills/bilet-servis-ve-dto/SKILL.md), [bilet-identity-guvenlik](.agents/skills/bilet-identity-guvenlik/SKILL.md), [bilet-veritabani-migration](.agents/skills/bilet-veritabani-migration/SKILL.md) | [guvenlik-ve-dto](.agents/rules/guvenlik-ve-dto-kurallari.md), [hata-yonetimi-ve-api](.agents/rules/hata-yonetimi-ve-api-kurallari.md), [veritabani-ve-migration](.agents/rules/veritabani-ve-migration-kurallari.md) |
| [vitrin-tasarimci](.agents/agents/vitrin-tasarimci.md) | Responsive Frontend Uzmanı | Yazma (`Frontend/`) | [bilet-vitrin-responsive](.agents/skills/bilet-vitrin-responsive/SKILL.md) | [ui-ve-responsive](.agents/rules/ui-ve-responsive-kurallari.md), [guvenlik-ve-dto](.agents/rules/guvenlik-ve-dto-kurallari.md) |
| [test-uzmani](.agents/agents/test-uzmani.md) | Test ve API Koleksiyonu Uzmanı | Yazma (`tests/`, `docs/api-collection.json`) | [bilet-xunit-test](.agents/skills/bilet-xunit-test/SKILL.md) | [test-ve-git-hijyen](.agents/rules/test-ve-git-hijyen-kurallari.md), [hata-yonetimi-ve-api](.agents/rules/hata-yonetimi-ve-api-kurallari.md) |
| [guvenlik-denetci](.agents/agents/guvenlik-denetci.md) | SOLID, Güvenlik ve Kod Denetçisi | Salt okunur (Read-Only) | [bilet-solid-denetim](.agents/skills/bilet-solid-denetim/SKILL.md), [bilet-identity-guvenlik](.agents/skills/bilet-identity-guvenlik/SKILL.md) | [guvenlik-ve-dto](.agents/rules/guvenlik-ve-dto-kurallari.md), [kodlama-ve-mimari](.agents/rules/kodlama-ve-mimari-kurallari.md) |

### Standart İş Akışı (5 Aşama)
1. **Planlama:** `sahne-orkestrator` isteği analiz eder, kapsam ve Issue referansını belirler.
2. **Mimari ve Şema:** `bilet-mimari` katman yerleşimini, ER/entity ilişkilerini ve DI yaşam sürelerini onaylar.
3. **Geliştirme:** `etkinlik-gelistirici` (`src/`) ve `vitrin-tasarimci` (`Frontend/`) birbirinin klasörüne dokunmadan üretim yapar.
4. **Test:** `test-uzmani` iş mantığı testlerini (`tests/`) ve Postman koleksiyonunu günceller.
5. **Salt Okunur Denetim:** `guvenlik-denetci` kodu değiştirmeden SOLID, güvenlik, DTO, null uyarısı (`CS8618`, `CS8602`) ve `dotnet build` / `dotnet test` sonuçlarını raporlar.

## 4. Kırmızı Çizgiler (Özet)
* Entity sınıfları Controller veya arayüze doğrudan döndürülmez; her zaman DTO kullanılır.
* Bilet ücretleri ve toplam tutar istemciden alınmaz; daima sunucudaki sefer ve koltuk sınıfı tarifesinden hesaplanır.
* Connection String, JWT anahtarı veya gerçek şifreler koda ve Git deposuna yazılmaz (`appsettings.example.json` şablonu kullanılır).
* Frontend yalnızca RESTful API üzerinden veri alır/gönderir; yükleniyor, boş, hata ve başarı (`loading`, `empty`, `error`, `success`) durumlarının tamamı yönetilir.
* Her kod değişikliği sonrası `dotnet build` ve ilgili aşamada `dotnet test` çalıştırılır.
* Ajanlar görev sınırını aşmaz; `guvenlik-denetci` yalnızca raporlar, kaynak dosya düzenlemez.
