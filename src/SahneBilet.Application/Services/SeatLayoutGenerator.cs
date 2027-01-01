using SahneBilet.Application.Interfaces.Helpers;
using SahneBilet.Domain.Entities;
using SahneBilet.Domain.Enums;

namespace SahneBilet.Application.Services;

/// <summary>
/// Araç koltuk düzenine göre koltuk satırlarını ve sınıflarını üretir.
/// </summary>
public sealed class SeatLayoutGenerator : ISeatLayoutGenerator
{
    private sealed record LayoutSpec(string[] Columns, int DefaultRows, int PremiumRows, int[] PremiumColumnIndexes, SeatClass PremiumClass);

    private static readonly IReadOnlyDictionary<SeatLayoutType, LayoutSpec> Specs =
        new Dictionary<SeatLayoutType, LayoutSpec>
        {
            [SeatLayoutType.Bus2Plus1] = new(
                Columns: new[] { "A", "B", "C" },
                DefaultRows: 8,
                PremiumRows: 8,
                PremiumColumnIndexes: new[] { 1 },
                PremiumClass: SeatClass.Comfort),
            [SeatLayoutType.Bus2Plus2] = new(
                Columns: new[] { "A", "B", "C", "D" },
                DefaultRows: 6,
                PremiumRows: 0,
                PremiumColumnIndexes: Array.Empty<int>(),
                PremiumClass: SeatClass.Standard),
            [SeatLayoutType.Train2Plus2] = new(
                Columns: new[] { "A", "B", "C", "D" },
                DefaultRows: 6,
                PremiumRows: 2,
                PremiumColumnIndexes: new[] { 1, 2, 3, 4 },
                PremiumClass: SeatClass.Business),
            [SeatLayoutType.Flight3Plus3] = new(
                Columns: new[] { "A", "B", "C", "D", "E", "F" },
                DefaultRows: 5,
                PremiumRows: 1,
                PremiumColumnIndexes: new[] { 1, 2, 3, 4, 5, 6 },
                PremiumClass: SeatClass.Business)
        };

    public IReadOnlyList<TripSeat> GenerateSeats(SeatLayoutType layoutType, int? requestedSeatCount = null)
    {
        if (!Specs.TryGetValue(layoutType, out var spec))
        {
            spec = Specs[SeatLayoutType.Bus2Plus1];
        }

        var rowCount = requestedSeatCount.HasValue
            ? Math.Clamp((int)Math.Ceiling(requestedSeatCount.Value / (double)spec.Columns.Length), 3, 15)
            : spec.DefaultRows;

        var seats = new List<TripSeat>(rowCount * spec.Columns.Length);

        for (var row = 1; row <= rowCount; row++)
        {
            for (var colIdx = 1; colIdx <= spec.Columns.Length; colIdx++)
            {
                var isPremium = row <= spec.PremiumRows && spec.PremiumColumnIndexes.Contains(colIdx);
                seats.Add(new TripSeat
                {
                    SeatNumber = $"{row}{spec.Columns[colIdx - 1]}",
                    RowIndex = row,
                    ColumnIndex = colIdx,
                    SeatClass = isPremium ? spec.PremiumClass : SeatClass.Standard,
                    IsBooked = false
                });
            }
        }

        return seats;
    }
}
