using SahneBilet.Application.DTOs.Cities;

namespace SahneBilet.Application.Interfaces.Services;

public interface ICityService
{
    Task<IReadOnlyList<CityDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<CityDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<CityDto> CreateAsync(CreateCityRequestDto request, CancellationToken cancellationToken = default);
    Task<CityDto> UpdateAsync(int id, UpdateCityRequestDto request, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
