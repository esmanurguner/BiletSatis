---
trigger: glob
description: "EF Core DbContext, Entity, Repository, Migration ve Seed Data dosyalarında Code-First, veri bütünlüğü ve tekrar çalıştırılabilirlik kurallarını zorlar."
globs: "**/*Context*.cs, **/Migrations/**, **/Seed*.cs, **/Entities/**, **/Repositories/**"
---

# Veritabanı ve Migration Kuralları

* **Code-First Zorunluluğu:** Şema yalnızca EF Core Code-First Migration ile yönetilir; elle SQL tablosu oluşturarak migration dosyalarını atlamak yasaktır.
* **Migration Dosyaları:** Üretilen tüm `Migrations/*.cs` ve `ModelSnapshot.cs` dosyaları sürüm kontrolüne (Git) dahil edilir; mevcut uygulanmış migration geçmişi rastgele silinmez.
* **Veri Bütünlüğü:**
  * Fiyat alanları `decimal(18,2)` hassasiyetiyle tanımlanır.
  * Sefer kontenjanı (`AvailableSeats`) hiçbir işlemde `0` altına düşürülemez ve `TotalSeats` değerini aşamaz; `TripSeat.IsBooked` durumu ile tutarlı kalır.
  * Zaman alanları UTC (`DepartureTimeUtc`, `ArrivalTimeUtc`, `OrderDateUtc`, `CreatedAtUtc`) olarak saklanır.
* **Idempotent Seed Data:** Başlangıç tohumlama kodu (en az 1 Admin, 1 User, örnek şehirler, otobüs/tren/uçak firmaları ve yaklaşan seferler) tekrar çalıştırıldığında mükerrer kayıt üretmemelidir.
* **Veritabanı Güvenliği:** Başlangıçta `Database.EnsureDeleted()` bulunamaz; canlıda veri kaybı olmaması için kalıcı veritabanı bağlantısı yapılandırmadan (env) okunur.
* **Depo Hijyeni:** `*.db`, `*.sqlite`, `*.sqlite-shm`, `*.sqlite-wal` dosyaları asla commit edilmez.
* **İlgili Skill:** [bilet-veritabani-migration](../skills/bilet-veritabani-migration/SKILL.md).
