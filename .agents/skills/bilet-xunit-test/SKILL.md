---
name: bilet-xunit-test
description: "SahneBilet iş mantığı katmanı için xUnit birim testleri (tests/SahneBilet.Tests/) ve Postman API koleksiyonu (docs/api-collection.json) oluşturup çalıştırmak için kullanılır."
---

# Bilet xUnit Birim Test ve API Koleksiyonu Yeteneği

Bu yetenek, ödev yönergesindeki en az 2–3 anlamlı birim test ve Postman koleksiyonu beklentisini sağlamlaştırır.

## Kullanan Ajanlar ve Bağlı Kurallar
* Ajanlar: [test-uzmani](../../agents/test-uzmani.md)
* Kurallar: [test-ve-git-hijyen-kurallari.md](../../rules/test-ve-git-hijyen-kurallari.md)

## 5 Adımlı Uygulama Akışı
1. **Test Stratejisini Seç:** Öncelik `Application` iş servislerindedir (özellikle `TicketOrderService`, `TripService` ve validator'lar). Gerçek ağ veya dış veritabanına bağlı kırılgan test yerine sahte (`Fake`/Mock) repository ve test `TimeProvider` kullan.
2. **Minimum Kritik Senaryolar (AAA):**
   * Tek yön ve gidiş-dönüş koltuk seçiminde koltukların kilitlenmesi, `AvailableSeats` düşümü, PNR oluşumu ve sunucu taraflı fiyat hesabı.
   * Dolu veya yetersiz koltukta `ConflictException` fırlatılması ve stok değişmemesi.
   * Geçmiş tarihli veya aynı şehre sefer oluşturmanın reddedilmesi.
   * Bilet iptalinde koltukların serbest bırakılması ve yetkisiz kullanıcının engellenmesi.
3. **Adlandırma ve Bağımsızlık:** `MetotAdi_Durum_BeklenenSonuc` kuralını uygula; testler çalıştırma sırasından bağımsız olmalıdır.
4. **Postman Koleksiyonu:** `docs/api-collection.json` dosyasını v2.1 formatında `{{baseUrl}}` ve `{{token}}` değişkenleriyle üret; Auth, Cities, Companies, Trips ve TicketOrders klasörlerini ekle.
5. **Çalıştır ve Raporla:** `dotnet test --verbosity normal` çalıştır ve sonucu özetle.

## Kısıtlar
* Testi geçirmek için üretim kodundaki doğrulamayı gevşetme.
* `assert(true)` gibi anlamsız veya iş kuralı sınamayan test ekleme.
