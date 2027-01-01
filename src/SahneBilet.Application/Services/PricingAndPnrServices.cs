using System.Security.Cryptography;
using SahneBilet.Application.Interfaces.Helpers;
using SahneBilet.Domain.Enums;

namespace SahneBilet.Application.Services;

/// <summary>
/// Koltuk sınıfı ve sefer tarifesi üzerinden birim bilet ücretini hesaplar.
/// </summary>
public sealed class TicketPricingCalculator : ITicketPricingCalculator
{
    private static readonly IReadOnlyDictionary<SeatClass, Func<decimal, decimal, decimal>> PricingRules =
        new Dictionary<SeatClass, Func<decimal, decimal, decimal>>
        {
            [SeatClass.Standard] = (basePrice, _) => basePrice,
            [SeatClass.Comfort] = (basePrice, surcharge) => basePrice + surcharge,
            [SeatClass.Business] = (basePrice, surcharge) => basePrice + surcharge
        };

    public decimal CalculateUnitPrice(decimal basePrice, decimal businessSurcharge, SeatClass seatClass)
    {
        var rule = PricingRules.TryGetValue(seatClass, out var fn)
            ? fn
            : PricingRules[SeatClass.Standard];

        var raw = rule(Math.Max(0m, basePrice), Math.Max(0m, businessSurcharge));
        return Math.Round(raw, 2, MidpointRounding.AwayFromZero);
    }
}

/// <summary>
/// Çakışma olasılığı düşük, okunabilir 8 karakterli PNR kodu üretir.
/// </summary>
public sealed class PnrGenerator : IPnrGenerator
{
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public string Generate()
    {
        Span<char> buffer = stackalloc char[8];
        for (var i = 0; i < buffer.Length; i++)
        {
            buffer[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        }

        return new string(buffer);
    }
}
