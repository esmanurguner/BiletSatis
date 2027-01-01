---
name: bilet-solid-denetim
description: "SahneBilet kod tabanında salt okunur SOLID (SRP, OCP, LSP, ISP, DIP) denetimi, katman ihlali kontrolü, CS8618/CS8602 null güvenliği taraması ve ödev yönergesi uygunluk incelemesi yapmak için kullanılır."
---

# Bilet SOLID ve Kod Kalite Denetim Yeteneği (Salt Okunur)

Bu yetenek, kod yazılmadan önce veya geliştirme aşamaları sonunda mimari erozyonu ve yönerge eksiklerini yakalamak için kullanılır.

## Kullanan Ajanlar ve Bağlı Kurallar
* Ajanlar: [guvenlik-denetci](../../agents/guvenlik-denetci.md), [bilet-orkestrator](../../agents/bilet-orkestrator.md)
* Kurallar: [kodlama-ve-mimari-kurallari.md](../../rules/kodlama-ve-mimari-kurallari.md), [guvenlik-ve-dto-kurallari.md](../../rules/guvenlik-ve-dto-kurallari.md)

## 5 Adımlı Denetim Akışı
1. **SOLID Kontrol Listesi:**
   * **SRP:** Controller yalnızca HTTP akışını mı yönetiyor, iş kuralı serviste mi?
   * **OCP:** Yeni ulaşım türü/koltuk sınıfı fiyat kuralı eklemek mevcut dev `switch` bloklarını kırmadan mümkün mü?
   * **LSP:** Türeyen sınıf/implementasyon temel sözleşmeyi şaşırtıcı istisnayla bozuyor mu?
   * **ISP:** `IRepository<T>` veya servis arayüzleri gereksiz metotlar dayatıyor mu?
   * **DIP:** Üst katmanlar somut sınıf (`TripRepository`) yerine arayüz (`ITripService`, `ITripRepository`, `IRepository<T>`) üzerinden mi bağlı?
2. **Katman ve DTO Sızıntısı:** API Controller'larında doğrudan `Entity` dönüşü veya `DbContext` enjeksiyonu olup olmadığını kontrol et.
3. **Null Güvenliği ve Derleyici Uyarıları:** `dotnet build` çıktısında `CS8618`, `CS8602`, `CS8604` gibi uyarıları tara.
4. **Güvenlik ve Hata Kontrolü:** Global Exception Handling, FluentValidation, Identity rol öznitelikleri ve CORS beyaz listesi ayarlarını gözden geçir.
5. **Ödev Kontrolü ve Rapor:** Her bulguyu `KRİTİK / ORTA / İYİLEŞTİRME` olarak etiketle, dosya+satır ver ve düzeltmeyi ilgili ajana öner; kendin hiçbir dosya değiştirme.

## Kısıtlar
* Bu yetenek **salt okunurdur**; doğrudan kod yaması uygulama veya otomatik refactor dosyası yazma.
