# SahneBilet — Yapay Zeka Prompt ve Müdahale Günlüğü

Bu dosya geliştirme sürecindeki kritik promptların birebir metnini, bu oturumda gerçekten kullanılan Antigravity komutları ve becerilerini, çıktı özetlerini ve manuel müdahale/doğrulama adımlarını kayıt altına alır.

## Kullanılan Antigravity Komutları, Ajanlar ve Beceriler
* `/plan` — İlk mimari tasarım, veri modeli planı ve adım adım uygulama yol haritası (`implementation_plan.md`)
* `/bilet-katmanli-mimari` (`@bilet-katmanli-mimari`) — 81 il, aranabilir şehir seçicisi ve 44 firma entegrasyonunda Clean Architecture katman sınırlarının (`Domain` ← `Application` ← `Infrastructure` ← `API`) korunması
* `@guvenlik-denetci` (`bilet-solid-denetim`, `bilet-identity-guvenlik` becerileriyle) — Salt okunur SOLID, DTO sızıntısı, XSS, gizli anahtar ve null güvenliği (`CS8618`/`CS8602`) denetimi
* **Uygulanan Çalışma Alanı Becerileri (`SKILL.md`):** `bilet-katmanli-mimari`, `bilet-servis-ve-dto`, `bilet-identity-guvenlik`, `bilet-veritabani-migration`, `bilet-vitrin-responsive`, `bilet-xunit-test`, `bilet-solid-denetim`

---

## Prompt 1
- Kullanılan Slash komutu /plan
- Otobüs tren uçak bilet satışı projesi web sitesi yapacağım.İçinde bilet saatleri firmaların bulunduğu hangi tarihte seyehat yapılacağı nereden nereye gibi şehirlerin seçilebileceği firmalara göre bilet ücretlerinin değiştiği bir site olacak.

* **Çıktı Özeti:**
  * Çalışma alanı incelendi ve 4 netleştirme sorusuyla kapsam (Tek Yön + Gidiş-Dönüş, görsel koltuk haritası + PNR, firma/saat/kabin sınıfı fiyat farkı, Identity `Admin`/`User` ve yönetim paneli) belirlendi.
  * `implementation_plan.md` onayının ardından `.NET 8` Clean Architecture katmanları (`SahneBilet.Domain`, `SahneBilet.Application`, `SahneBilet.Infrastructure`, `SahneBilet.API`), EF Core `InitialCreate` migration, idempotent `DatabaseSeeder`, mobil öncelikli Vanilla JS `Frontend/`, `tests/SahneBilet.Tests/` altında xUnit birim testleri ve `docs/api-collection.json` oluşturuldu.
  * `@guvenlik-denetci` salt okunur denetimi sonrası `.gitignore` (`*.db-shm`, `*.db-wal`), Postman parola değişkeni, geçmiş sefer bilet iptali engeli, pasif firma/sefer kısıtı, `TripUpdate` koruması, Identity lockout ve `/api/auth` rate limiting sertleştirmeleri uygulandı.

---

## Prompt 2
- Kullanılan Slash komutu @bilet-katmanli-mimari
- Nereden nereye şehir kısmına 81 ilin hepsini ekle ve tıkladığımız zaman arama kısmı gelsin. Googledan tüm firmaları ekle.

* **Çıktı Özeti:**
  * Web aramasıyla Türkiye'deki güncel şehirlerarası otobüs, tren ve havayolu firmaları doğrulandı; `TurkeyCatalogData.cs` ve `DatabaseSeeder.cs` üzerinden **81 il** ve **44 firma** (35 otobüs firması, 4 TCDD tren hattı, 5 havayolu şirketi) ile Türkiye geneli seferler idempotent olarak eklendi.
  * `Frontend/js/cityPicker.js`, `Frontend/index.html`, `Frontend/css/styles.css` ve `Frontend/js/app.js` üzerinde **Nereden** ve **Nereye** alanlarına tıklandığında Türkçe/ASCII uyumlu canlı arama kutusu açılan şehir seçici eklendi.
  * Ardından gelen arayüz düzenlemelerinde `Tümü` ulaşım sekmesi kaldırılıp varsayılan tür `Otobüs` yapıldı; **Firma Filtresi** seçilen ulaşım türüne (`Otobüs` / `Tren` / `Uçak`) göre yalnızca ilgili firmaları gösterecek şekilde güncellendi.

---

## Prompt 3
- Prompt (Birebir Metin):
  ```text
  Mevcut src/ ve Frontend/ kodlarını incele. README.md ve docs/er-diyagrami.md dosyalarında konser, seminer veya tiyatro yazan kısımları projemizin gerçek haline (Otobüs, Tren ve Uçak bilet satışı) göre güncelle. Kod dosyalarına dokunma.
  ```
* **Çıktı Özeti:** `README.md` ve `docs/er-diyagrami.md` güncellendi: +49/-29 satır, eski terim taramasında 0 eşleşme.

---

## Manuel Müdahaleler ve Doğrulama
* **`appsettings.json` Gizli Anahtar Kontrolü:** Repoda tutulan `appsettings.json` ve `appsettings.example.json` dosyalarında gerçek JWT anahtarı, bağlantı dizesi veya parola bulunmadığı; yerel gizli değerlerin `.gitignore` kapsamındaki `appsettings.Development.json` dosyasında tutulduğu doğrulandı.
* **`dotnet build`:** Başarılı (`0` Uyarı, `0` Hata; `CS8618`/`CS8602` null güvenliği uyarısı yok).
* **`dotnet test`:** Başarılı (`14/14` xUnit birim testi geçti).
* **GitHub ve Sürüm Kontrolü:** 4 ayrı anlamlı Conventional Commit ile GitHub deposuna yükleme yapıldı, GitHub **About** açıklaması eklendi ve **Issues #1–#4** kayıtları kapatıldı (**#5** canlı yayın için açık bırakıldı).
