---
name: bilet-servis-ve-dto
description: "SahneBilet Application ve API katmanlarında I... arayüzlü ...Async iş servisleri, Request/Response DTO sınıfları ve FluentValidation kuralları üretmek için kullanılır. Şehir, firma ve sefer CRUD, güzergah/tarih/firma filtreleme ve bilet satın alma iş mantığı yazılırken kullanılır."
---

# Bilet Servis, DTO ve Doğrulama Yeteneği

Bu yetenek, iş mantığını Controller'lardan soyutlar ve veritabanı varlıklarının doğrudan dışarı sızmasını engeller.

## Kullanan Ajanlar ve Bağlı Kurallar
* Ajanlar: [bilet-gelistirici](../../agents/bilet-gelistirici.md)
* Kurallar: [kodlama-ve-mimari-kurallari.md](../../rules/kodlama-ve-mimari-kurallari.md), [guvenlik-ve-dto-kurallari.md](../../rules/guvenlik-ve-dto-kurallari.md), [hata-yonetimi-ve-api-kurallari.md](../../rules/hata-yonetimi-ve-api-kurallari.md)

## 5 Adımlı Uygulama Akışı
1. **Arayüz Tanımı (`I...`):** `Application/Interfaces/` altında `ITripService`, `ICityService`, `ICompanyService`, `ITicketOrderService`, `IAuthService` arayüzlerini tüm I/O metotları `...Async` ve `CancellationToken` destekli olacak şekilde tanımla.
2. **DTO Ayrımı:** `CreateTripRequestDto`, `UpdateTripRequestDto`, `TripListItemDto`, `TripDetailDto`, `TripSearchQueryDto`, `TripSearchResultDto`, `PurchaseTicketRequestDto`, `TicketOrderResponseDto` gibi ayrı istek/yanıt modelleri oluştur. İstemciye `Id` veya `UserId` dışında iç alanları açma.
3. **FluentValidation Kuralları:**
   * Sefer kodu boş olamaz, kalkış ve varış şehirleri aynı olamaz.
   * Taban fiyat (`BasePrice`) ve sınıf farkı (`BusinessSurcharge`) `>= 0` olmalıdır.
   * Varış zamanı kalkış zamanından sonra, yeni seferin kalkış zamanı gelecekte olmalıdır.
   * Tek siparişte yön başına en fazla 6 koltuk seçilebilir; Gidiş-Dönüş siparişinde dönüş seferi kalkışı gidiş varışından önce olamaz.
4. **İş Kuralı ve Kontenjan Koruma:** `PurchaseTicketAsync` içinde sefer varlığını, tarihinin geçmediğini, seçilen `TripSeat` kayıtlarının boş (`!IsBooked`) olduğunu ve `AvailableSeats >= quantity` koşulunu kontrol et; toplam tutarı istemciden **alma**, veritabanındaki `Trip.BasePrice`, `Trip.BusinessSurcharge` ve `TripSeat.SeatClass` üzerinden sunucuda hesapla.
5. **Controller Bağlantısı:** Controller yalnızca gelen isteği alır, servis metodunu çağırır ve uygun HTTP durum kodu (`200`, `201`, `204`, `400`, `404`, `409`) ile DTO döner.

## Örnek İmza
```csharp
public interface ITicketOrderService
{
    Task<TicketOrderResponseDto> PurchaseTicketAsync(
        string userId,
        PurchaseTicketRequestDto request,
        CancellationToken cancellationToken = default);
}
```

## Kısıtlar
* `Controller` metodunda `if/else` iş kuralı yığını veya `DbContext` sorgusu bulundurma.
* `CS8618` / `CS8602` uyarıları bırakma (`required` veya uygun başlangıç değeri kullan).
