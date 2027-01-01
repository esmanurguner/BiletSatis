using SahneBilet.Domain.Entities;
using SahneBilet.Domain.Enums;

namespace SahneBilet.Application.Interfaces.Repositories;

/// <summary>
/// Sefer arama, koltuk haritası ve yönetim sorguları için özelleştirilmiş repository sözleşmesi.
/// </summary>
public interface ITripRepository : IRepository<Trip>
{
    Task<IReadOnlyList<Trip>> SearchAsync(
        TransportMode? transportMode,
        int? originCityId,
        int? destinationCityId,
        DateTime? departureStartUtc,
        DateTime? departureEndUtc,
        int? companyId,
        bool onlyActiveAndUpcoming,
        DateTime utcNow,
        CancellationToken cancellationToken = default);

    Task<Trip?> GetWithSeatsAsync(int tripId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Trip>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default);
    Task<bool> HasOrdersAsync(int tripId, CancellationToken cancellationToken = default);
}
