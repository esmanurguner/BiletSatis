using SahneBilet.Domain.Common;
using SahneBilet.Domain.Enums;

namespace SahneBilet.Domain.Entities;

/// <summary>
/// Otobüs, tren veya uçak seferi düzenleyen taşıyıcı firma bilgisi.
/// </summary>
public class Company : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public TransportMode TransportMode { get; set; }
    public string BrandColor { get; set; } = "#0F4C81";
    public string DefaultCabinNote { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public ICollection<Trip> Trips { get; set; } = new List<Trip>();
}
