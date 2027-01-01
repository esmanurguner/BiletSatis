# SahneBilet — ER Diyagramı (Otobüs, Tren ve Uçak Bilet Satışı)

Bu diyagram; `src/SahneBilet.Domain/Entities` ve `src/SahneBilet.Infrastructure/Persistence/Configurations/EntityConfigurations.cs` içinde Code-First olarak tanımlanan şehirlerarası otobüs, tren ve uçak bilet satış veritabanı şemasını gösterir.

```mermaid
erDiagram
    CITY ||--o{ TRIP : "kalkis_noktasi (OriginCityId)"
    CITY ||--o{ TRIP : "varis_noktasi (DestinationCityId)"
    COMPANY ||--o{ TRIP : "isletir (CompanyId)"
    TRIP ||--|{ TRIP_SEAT : "sahiptir (TripId)"
    APPLICATION_USER ||--o{ TICKET_ORDER : "satin_alir (UserId)"
    TICKET_ORDER ||--|{ TICKET_ITEM : "icerir (TicketOrderId)"
    TRIP ||--o{ TICKET_ITEM : "sefer_kalemi (TripId)"
    TRIP_SEAT ||--o{ TICKET_ITEM : "koltuk_referansi (TripSeatId)"

    CITY {
        int Id PK
        string Name UK
        string Code UK
        bool HasBusTerminal
        bool HasTrainStation
        bool HasAirport
    }

    COMPANY {
        int Id PK
        string Name
        int TransportMode
        string BrandColor
        string DefaultCabinNote
        bool IsActive
    }

    TRIP {
        int Id PK
        string TripCode
        int TransportMode
        int CompanyId FK
        int OriginCityId FK
        int DestinationCityId FK
        string DepartureTerminal
        string ArrivalTerminal
        datetime DepartureTimeUtc
        datetime ArrivalTimeUtc
        decimal BasePrice
        decimal BusinessSurcharge
        int SeatLayoutType
        int TotalSeats
        int AvailableSeats
        bool IsActive
    }

    TRIP_SEAT {
        int Id PK
        int TripId FK
        string SeatNumber
        int RowIndex
        int ColumnIndex
        int SeatClass
        bool IsBooked
    }

    APPLICATION_USER {
        string Id PK
        string FullName
        string UserName
        string NormalizedUserName UK
        string Email
        string PasswordHash
        datetime CreatedAtUtc
    }

    TICKET_ORDER {
        int Id PK
        string PnrCode UK
        string UserId FK
        int TripType
        datetime OrderDateUtc
        decimal TotalAmount
        int Status
        datetime CancelledAtUtc
        string ContactEmail
        string ContactPhone
    }

    TICKET_ITEM {
        int Id PK
        int TicketOrderId FK
        int TripId FK
        int TripSeatId FK
        int Direction
        string SeatNumber
        int SeatClass
        string PassengerName
        decimal UnitPrice
    }
```

## Enum Eşlemeleri (`SahneBilet.Domain.Enums`)
* `TransportMode`: `Bus = 1` (Otobüs), `Train = 2` (Tren), `Flight = 3` (Uçak)
* `SeatLayoutType`: `Bus2Plus1 = 1`, `Bus2Plus2 = 2`, `Train2Plus2 = 3`, `Flight3Plus3 = 4`
* `SeatClass`: `Standard = 1`, `Comfort = 2`, `Business = 3`
* `TripType`: `OneWay = 1` (Tek Yön), `RoundTrip = 2` (Gidiş-Dönüş)
* `JourneyDirection`: `Outbound = 1` (Gidiş), `Return = 2` (Dönüş)
* `OrderStatus`: `Confirmed = 1` (Onaylandı), `Cancelled = 2` (İptal Edildi)

## Temel Kısıtlar ve İndeksler
* **81 İl ve 44 Firma Tohumlaması:** `TurkeyCatalogData` + `DatabaseSeeder` üzerinden Türkiye'nin 81 ili ile 35 otobüs, 4 TCDD tren ve 5 havayolu firması idempotent olarak yüklenir.
* **Benzersizlik Kısıtları:**
  * `CITY.Name` ve `CITY.Code` alanları ayrı ayrı benzersizdir (`Unique Index`).
  * `COMPANY(Name, TransportMode)` bileşik indeksi benzersizdir (`Unique Index`).
  * `TRIP_SEAT(TripId, SeatNumber)` bileşik indeksi benzersizdir (`Unique Index`).
  * `TICKET_ORDER.PnrCode` benzersizdir (8 karakterli alfanümerik PNR).
  * `APPLICATION_USER` tekilliği ASP.NET Core Identity `NormalizedUserName` benzersiz indeksi ve `AuthService` e-posta kontrolü ile sağlanır.
* **Veri Bütünlüğü ve Eşzamanlılık:**
  * `TRIP.AvailableSeats` (`0..TotalSeats`) ve `TRIP_SEAT.IsBooked` alanları EF Core `IsConcurrencyToken()` ile korunur; çakışmada `409 Conflict` döndürülür.
  * `TRIP.BasePrice`, `TRIP.BusinessSurcharge`, `TICKET_ITEM.UnitPrice` ve `TICKET_ORDER.TotalAmount` alanları `decimal(18,2)` hassasiyetindedir.
  * `TICKET_ORDER.TotalAmount` istemciden değil sunucuda `TicketPricingCalculator` üzerinden `sum(TICKET_ITEM.UnitPrice)` olarak hesaplanır.
  * Kalkış saati geçmiş seferler için standart kullanıcı iptali engellenir; onaylanan iptallerde `TICKET_SEAT.IsBooked = false` yapılarak `TRIP.AvailableSeats` geri artırılır.
  * `TRIP` silme davranışında `Company`, `OriginCity` ve `DestinationCity` ilişkileri `Restrict`, `TripSeat` ve `TicketItem` sipariş alt kayıtları `Cascade` olarak yapılandırılmıştır.
