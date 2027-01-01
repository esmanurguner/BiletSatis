---
name: bilet-veritabani-migration
description: "EF Core Code-First şema tasarımı, migration dosyaları, Seed Data (1 Admin, 1 User, 81 il, 44 firma ve örnek otobüs/tren/uçak seferleri) ve yerelden bulut veritabanına (PostgreSQL/Azure SQL) geçiş adımlarını yönetmek için kullanılır."
---

# Bilet Veritabanı, Migration ve Seed Data Yeteneği

Bu yetenek, veritabanı şemasının sürüm kontrolü altında tutulmasını ve projenin ilk çalıştırmada test edilebilir olmasını sağlar.

## Kullanan Ajanlar ve Bağlı Kurallar
* Ajanlar: [bilet-mimari](../../agents/bilet-mimari.md), [bilet-gelistirici](../../agents/bilet-gelistirici.md)
* Kurallar: [veritabani-ve-migration-kurallari.md](../../rules/veritabani-ve-migration-kurallari.md)

## 5 Adımlı Uygulama Akışı
1. **Fluent API Konfigürasyonu:** `OnModelCreating` (veya ayrı `IEntityTypeConfiguration<T>` sınıfları) ile birincil/yabancı anahtarlar, `decimal(18,2)` fiyat hassasiyeti, zorunlu uzunluklar, `(TripId, SeatNumber)` unique indeksi, `TicketOrder.PnrCode` unique indeksi ve silme davranışlarını (`Restrict` / `Cascade`) açıkça belirle.
2. **İndeks ve Bütünlük:** `Trip.DepartureTimeUtc`, `Trip.OriginCityId`, `Trip.DestinationCityId`, `Trip.CompanyId`, `TicketOrder.UserId` için sorgu hızlandıran indeksler ekle.
3. **Code-First Migration:** Şema değiştiğinde anlamlı isimle migration üret (`InitialCreate` vb.) ve migration dosyalarını repoya dahil et.
4. **Tekrar Çalıştırılabilir (Idempotent) Seed Data:**
   * `Admin` ve `User` rolleri yoksa oluştur.
   * Varsayılan test hesaplarını (1 Admin, 1 User — şifreleri config/env üzerinden okuyarak, repoya düz metin yazmadan veya güvenli geliştirme ortam değişkeni kontrolüyle) ekle.
   * Şehirler, otobüs/tren/uçak firmaları ve yaklaşan farklı tarih-saatlerde fiyatlı örnek sefer + koltuk haritalarını yalnızca tablo boşsa ekle.
5. **Canlı Kalıcı DB Hazırlığı:** Yerelde SQLite kullanıyorsan sağlayıcı değişiminin (`UseSqlite` -> `UseNpgsql` / `UseSqlServer`) sadece `Infrastructure` kayıt noktasından env değişkeniyle seçilebilmesini sağla.

## Kısıtlar
* `*.db`, `*.sqlite`, `*.sqlite-shm`, `*.sqlite-wal` dosyalarını Git deposuna kesinlikle ekleme.
* Üretim verisini silecek `EnsureDeleted()` çağrısını başlangıç koduna koyma.
