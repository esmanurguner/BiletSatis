using SahneBilet.Domain.Common;
using SahneBilet.Domain.Enums;

namespace SahneBilet.Domain.Entities;

/// <summary>
/// Bir sefere ait tekil koltuk kaydı ve doluluk durumu.
/// </summary>
public class TripSeat : BaseEntity
{
    public int TripId { get; set; }
    public string SeatNumber { get; set; } = string.Empty;
    public int RowIndex { get; set; }
    public int ColumnIndex { get; set; }
    public SeatClass SeatClass { get; set; } = SeatClass.Standard;
    public bool IsBooked { get; set; }

    public Trip? Trip { get; set; }
}
