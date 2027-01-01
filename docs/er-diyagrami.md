# SahneBilet — ER Diyagramı (Otobüs, Tren ve Uçak Bilet Satışı)

Bu diyagram; şehirlerarası otobüs, tren ve uçak seferlerinin listelenmesi, firma ve kabin sınıfına göre fiyatlandırılması, görsel koltuk seçimi ve PNR tabanlı bilet satın alma akışları için Code-First ile oluşturulacak tabloları gösterir.

```mermaid
erDiagram
    CITY ||--o{ TRIP : "kalkis_veya_varis"
    COMPANY ||--o{ TRIP : "isletir"
    TRIP ||--|{ TRIP_SEAT : "sahiptir"
    APPLICATION_USER ||--o{ TICKET_ORDER : "satin_alir"
    TICKET_ORDER ||--|{ TICKET_ITEM : "icerir"
    TRIP ||--o{ TICKET_ITEM : "sefer_kalemi"
    TRIP_SEAT ||--o{ TICKET_ITEM : "koltuk_referansi"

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
        string Email UK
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

## Temel Kısıtlar
* `TRIP.AvailableSeats`, `0` ile `TRIP.TotalSeats` arasında kalmalıdır ve koltuk kilitleme sırasında eşzamanlılık denetimi uygulanır.
* `(TRIP_SEAT.TripId, TRIP_SEAT.SeatNumber)` ikilisi ve `(COMPANY.Name, COMPANY.TransportMode)` ikilisi benzersizdir (`Unique Index`).
* `APPLICATION_USER` benzersizliği ASP.NET Core Identity `NormalizedUserName` benzersiz indeksi ve servis doğrulamasıyla korunur.
* `TRIP.BasePrice`, `TRIP.BusinessSurcharge`, `TICKET_ITEM.UnitPrice` ve `TICKET_ORDER.TotalAmount` alanları `decimal(18,2)` hassasiyetindedir.
* `TICKET_ORDER.TotalAmount`, istemciden değil sunucuda `sum(TICKET_ITEM.UnitPrice)` ile hesaplanır; `UnitPrice` ise seferin `BasePrice` ve koltuğun `SeatClass` farkından belirlenir.
* `TICKET_ORDER.PnrCode` benzersizdir (8 karakter) ve bilet iptal edildiğinde ilgili `TRIP_SEAT.IsBooked` değerleri yeniden `false` yapılır.
