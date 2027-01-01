using SahneBilet.Application.DTOs.Companies;
using SahneBilet.Domain.Enums;

namespace SahneBilet.Application.Interfaces.Services;

public interface ICompanyService
{
    Task<IReadOnlyList<CompanyDto>> GetAllAsync(TransportMode? transportMode = null, bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<CompanyDto> GetByIdAsync(int id, bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<CompanyDto> CreateAsync(CreateCompanyRequestDto request, CancellationToken cancellationToken = default);
    Task<CompanyDto> UpdateAsync(int id, UpdateCompanyRequestDto request, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
