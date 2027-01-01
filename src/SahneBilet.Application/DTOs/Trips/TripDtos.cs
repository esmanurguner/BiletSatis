using SahneBilet.Domain.Enums;

namespace SahneBilet.Application.DTOs.Trips;

public sealed class TripSearchQueryDto
{
    public TransportMode? TransportMode { get; set; }
    public int? OriginCityId { get; set; }
    public int? DestinationCityId { get; set; }
    public DateOnly? DepartureDate { get; set; }
    public DateOnly? ReturnDate { get; set; }
    public int? CompanyId { get; set; }
    public string? SortBy { get; set; }
}

public sealed class TripListItemDto
{
    public int Id { get; set; }
    public string TripCode { get; set; } = string.Empty;
    public TransportMode TransportMode { get; set; }
    public string TransportModeName { get; set; } = string.Empty;
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string CompanyBrandColor { get; set; } = string.Empty;
    public string CabinNote { get; set; } = string.Empty;
    public int OriginCityId { get; set; }
    public string OriginCityName { get; set; } = string.Empty;
    public string OriginCityCode { get; set; } = string.Empty;
    public int DestinationCityId { get; set; }
    public string DestinationCityName { get; set; } = string.Empty;
    public string DestinationCityCode { get; set; } = string.Empty;
    public string DepartureTerminal { get; set; } = string.Empty;
    public string ArrivalTerminal { get; set; } = string.Empty;
    public DateTime DepartureTimeUtc { get; set; }
    public DateTime ArrivalTimeUtc { get; set; }
    public int DurationMinutes { get; set; }
    public decimal BasePrice { get; set; }
    public decimal BusinessSurcharge { get; set; }
    public decimal MaxPrice { get; set; }
    public SeatLayoutType SeatLayoutType { get; set; }
    public string SeatLayoutName { get; set; } = string.Empty;
    public int TotalSeats { get; set; }
    public int AvailableSeats { get; set; }
    public bool IsActive { get; set; }
}

public sealed class TripSeatDto
{
    public int Id { get; set; }
    public string SeatNumber { get; set; } = string.Empty;
    public int RowIndex { get; set; }
    public int ColumnIndex { get; set; }
    public SeatClass SeatClass { get; set; }
    public string SeatClassName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public bool IsBooked { get; set; }
}

public sealed class TripDetailDto
{
    public TripListItemDto Trip { get; set; } = new();
    public IReadOnlyList<TripSeatDto> Seats { get; set; } = Array.Empty<TripSeatDto>();
}

public sealed class TripSearchResultDto
{
    public IReadOnlyList<TripListItemDto> OutboundTrips { get; set; } = Array.Empty<TripListItemDto>();
    public IReadOnlyList<TripListItemDto> ReturnTrips { get; set; } = Array.Empty<TripListItemDto>();
    public bool IsRoundTrip { get; set; }
}

public sealed class CreateTripRequestDto
{
    public string TripCode { get; set; } = string.Empty;
    public int CompanyId { get; set; }
    public int OriginCityId { get; set; }
    public int DestinationCityId { get; set; }
    public string DepartureTerminal { get; set; } = string.Empty;
    public string ArrivalTerminal { get; set; } = string.Empty;
    public DateTime DepartureTimeUtc { get; set; }
    public DateTime ArrivalTimeUtc { get; set; }
    public decimal BasePrice { get; set; }
    public decimal BusinessSurcharge { get; set; }
    public SeatLayoutType SeatLayoutType { get; set; }
    public int? TotalSeats { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class UpdateTripRequestDto
{
    public string TripCode { get; set; } = string.Empty;
    public int CompanyId { get; set; }
    public int OriginCityId { get; set; }
    public int DestinationCityId { get; set; }
    public string DepartureTerminal { get; set; } = string.Empty;
    public string ArrivalTerminal { get; set; } = string.Empty;
    public DateTime DepartureTimeUtc { get; set; }
    public DateTime ArrivalTimeUtc { get; set; }
    public decimal BasePrice { get; set; }
    public decimal BusinessSurcharge { get; set; }
    public bool IsActive { get; set; } = true;
}
