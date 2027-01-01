using SahneBilet.Domain.Common;

namespace SahneBilet.Domain.Entities;

/// <summary>
/// Sefer kalkış ve varış noktası olarak seçilebilen şehir bilgisi.
/// </summary>
public class City : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public bool HasBusTerminal { get; set; } = true;
    public bool HasTrainStation { get; set; }
    public bool HasAirport { get; set; }

    public ICollection<Trip> DepartingTrips { get; set; } = new List<Trip>();
    public ICollection<Trip> ArrivingTrips { get; set; } = new List<Trip>();
}
