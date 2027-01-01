using SahneBilet.Application.DTOs.Trips;

namespace SahneBilet.Application.Interfaces.Services;

public interface ITripService
{
    Task<TripSearchResultDto> SearchTripsAsync(TripSearchQueryDto query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TripListItemDto>> GetAllForAdminAsync(CancellationToken cancellationToken = default);
    Task<TripDetailDto> GetByIdAsync(int id, bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TripSeatDto>> GetSeatsByTripIdAsync(int tripId, bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<TripDetailDto> CreateAsync(CreateTripRequestDto request, CancellationToken cancellationToken = default);
    Task<TripDetailDto> UpdateAsync(int id, UpdateTripRequestDto request, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
