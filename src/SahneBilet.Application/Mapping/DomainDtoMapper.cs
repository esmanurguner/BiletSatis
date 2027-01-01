using SahneBilet.Application.DTOs.Cities;
using SahneBilet.Application.DTOs.Companies;
using SahneBilet.Application.DTOs.TicketOrders;
using SahneBilet.Application.DTOs.Trips;
using SahneBilet.Application.Interfaces.Helpers;
using SahneBilet.Domain.Entities;
using SahneBilet.Domain.Enums;

namespace SahneBilet.Application.Mapping;

/// <summary>
/// Domain varlıklarını güvenli biçimde Response DTO nesnelerine dönüştürür.
/// </summary>
public static class DomainDtoMapper
{
    public static CityDto ToDto(this City city) => new()
    {
        Id = city.Id,
        Name = city.Name,
        Code = city.Code,
        HasBusTerminal = city.HasBusTerminal,
        HasTrainStation = city.HasTrainStation,
        HasAirport = city.HasAirport
    };

    public static CompanyDto ToDto(this Company company) => new()
    {
        Id = company.Id,
        Name = company.Name,
        TransportMode = company.TransportMode,
        TransportModeName = GetTransportModeLabel(company.TransportMode),
        BrandColor = company.BrandColor,
        DefaultCabinNote = company.DefaultCabinNote,
        IsActive = company.IsActive
    };

    public static TripListItemDto ToListItemDto(this Trip trip)
    {
        var duration = (int)Math.Max(0, (trip.ArrivalTimeUtc - trip.DepartureTimeUtc).TotalMinutes);

        return new TripListItemDto
        {
            Id = trip.Id,
            TripCode = trip.TripCode,
            TransportMode = trip.TransportMode,
            TransportModeName = GetTransportModeLabel(trip.TransportMode),
            CompanyId = trip.CompanyId,
            CompanyName = trip.Company?.Name ?? string.Empty,
            CompanyBrandColor = trip.Company?.BrandColor ?? "#0F4C81",
            CabinNote = trip.Company?.DefaultCabinNote ?? string.Empty,
            OriginCityId = trip.OriginCityId,
            OriginCityName = trip.OriginCity?.Name ?? string.Empty,
            OriginCityCode = trip.OriginCity?.Code ?? string.Empty,
            DestinationCityId = trip.DestinationCityId,
            DestinationCityName = trip.DestinationCity?.Name ?? string.Empty,
            DestinationCityCode = trip.DestinationCity?.Code ?? string.Empty,
            DepartureTerminal = trip.DepartureTerminal,
            ArrivalTerminal = trip.ArrivalTerminal,
            DepartureTimeUtc = trip.DepartureTimeUtc,
            ArrivalTimeUtc = trip.ArrivalTimeUtc,
            DurationMinutes = duration,
            BasePrice = trip.BasePrice,
            BusinessSurcharge = trip.BusinessSurcharge,
            MaxPrice = trip.BasePrice + trip.BusinessSurcharge,
            SeatLayoutType = trip.SeatLayoutType,
            SeatLayoutName = GetSeatLayoutLabel(trip.SeatLayoutType),
            TotalSeats = trip.TotalSeats,
            AvailableSeats = trip.AvailableSeats,
            IsActive = trip.IsActive
        };
    }

    public static TripSeatDto ToDto(this TripSeat seat, Trip trip, ITicketPricingCalculator pricingCalculator) => new()
    {
        Id = seat.Id,
        SeatNumber = seat.SeatNumber,
        RowIndex = seat.RowIndex,
        ColumnIndex = seat.ColumnIndex,
        SeatClass = seat.SeatClass,
        SeatClassName = GetSeatClassLabel(seat.SeatClass),
        Price = pricingCalculator.CalculateUnitPrice(trip.BasePrice, trip.BusinessSurcharge, seat.SeatClass),
        IsBooked = seat.IsBooked
    };

    public static TicketOrderResponseDto ToDto(this TicketOrder order) => new()
    {
        Id = order.Id,
        PnrCode = order.PnrCode,
        TripType = order.TripType,
        TripTypeName = order.TripType == TripType.RoundTrip ? "Gidiş-Dönüş" : "Tek Yön",
        OrderDateUtc = order.OrderDateUtc,
        TotalAmount = order.TotalAmount,
        Status = order.Status,
        StatusName = order.Status == OrderStatus.Confirmed ? "Onaylandı" : "İptal Edildi",
        CancelledAtUtc = order.CancelledAtUtc,
        ContactEmail = order.ContactEmail,
        ContactPhone = order.ContactPhone,
        Items = order.TicketItems
            .OrderBy(i => i.Direction)
            .ThenBy(i => i.SeatNumber)
            .Select(i => new TicketItemResponseDto
            {
                Id = i.Id,
                TripId = i.TripId,
                TripCode = i.Trip?.TripCode ?? string.Empty,
                TransportModeName = i.Trip is null ? string.Empty : GetTransportModeLabel(i.Trip.TransportMode),
                CompanyName = i.Trip?.Company?.Name ?? string.Empty,
                OriginCityName = i.Trip?.OriginCity?.Name ?? string.Empty,
                DestinationCityName = i.Trip?.DestinationCity?.Name ?? string.Empty,
                DepartureTerminal = i.Trip?.DepartureTerminal ?? string.Empty,
                ArrivalTerminal = i.Trip?.ArrivalTerminal ?? string.Empty,
                DepartureTimeUtc = i.Trip?.DepartureTimeUtc ?? DateTime.MinValue,
                ArrivalTimeUtc = i.Trip?.ArrivalTimeUtc ?? DateTime.MinValue,
                Direction = i.Direction,
                DirectionName = i.Direction == JourneyDirection.Outbound ? "Gidiş" : "Dönüş",
                SeatNumber = i.SeatNumber,
                SeatClass = i.SeatClass,
                SeatClassName = GetSeatClassLabel(i.SeatClass),
                PassengerName = i.PassengerName,
                UnitPrice = i.UnitPrice
            })
            .ToList()
    };

    public static string GetTransportModeLabel(TransportMode mode) => mode switch
    {
        TransportMode.Bus => "Otobüs",
        TransportMode.Train => "Tren",
        TransportMode.Flight => "Uçak",
        _ => "Ulaşım"
    };

    public static string GetSeatLayoutLabel(SeatLayoutType layout) => layout switch
    {
        SeatLayoutType.Bus2Plus1 => "2+1 Rahat",
        SeatLayoutType.Bus2Plus2 => "2+2 Standart",
        SeatLayoutType.Train2Plus2 => "YHT Vagon (2+2)",
        SeatLayoutType.Flight3Plus3 => "Uçak Kabini (3+3)",
        _ => "Standart"
    };

    public static string GetSeatClassLabel(SeatClass seatClass) => seatClass switch
    {
        SeatClass.Standard => "Standart",
        SeatClass.Comfort => "2+1 Tekli (Comfort)",
        SeatClass.Business => "Business",
        _ => "Standart"
    };
}
