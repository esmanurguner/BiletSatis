using SahneBilet.Domain.Entities;
using SahneBilet.Domain.Enums;

namespace SahneBilet.Application.Interfaces.Helpers;

/// <summary>
/// Araç koltuk düzenine göre koltuk satırlarını ve sınıflarını üretir.
/// </summary>
public interface ISeatLayoutGenerator
{
    IReadOnlyList<TripSeat> GenerateSeats(SeatLayoutType layoutType, int? requestedSeatCount = null);
}

/// <summary>
/// Sefer taban fiyatı ve koltuk sınıfına göre birim bilet ücretini hesaplar.
/// </summary>
public interface ITicketPricingCalculator
{
    decimal CalculateUnitPrice(decimal basePrice, decimal businessSurcharge, SeatClass seatClass);
}

/// <summary>
/// Bilet siparişi için benzersiz görünümlü 8 karakterli PNR kodu üretir.
/// </summary>
public interface IPnrGenerator
{
    string Generate();
}
