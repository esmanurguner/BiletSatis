using SahneBilet.Application.DTOs.Companies;
using SahneBilet.Application.Interfaces.Repositories;
using SahneBilet.Application.Interfaces.Services;
using SahneBilet.Application.Mapping;
using SahneBilet.Domain.Entities;
using SahneBilet.Domain.Enums;
using SahneBilet.Domain.Exceptions;

namespace SahneBilet.Application.Services;

public sealed class CompanyService : ICompanyService
{
    private readonly IRepository<Company> _companyRepository;
    private readonly IRepository<Trip> _tripRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CompanyService(
        IRepository<Company> companyRepository,
        IRepository<Trip> tripRepository,
        IUnitOfWork unitOfWork)
    {
        _companyRepository = companyRepository;
        _tripRepository = tripRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<CompanyDto>> GetAllAsync(
        TransportMode? transportMode = null,
        bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var companies = await _companyRepository.GetAllAsync(cancellationToken);

        return companies
            .Where(c => (!transportMode.HasValue || c.TransportMode == transportMode.Value)
                        && (includeInactive || c.IsActive))
            .OrderBy(c => c.TransportMode)
            .ThenBy(c => c.Name)
            .Select(c => c.ToDto())
            .ToList();
    }

    public async Task<CompanyDto> GetByIdAsync(int id, bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var company = await _companyRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Firma bulunamadı (Id: {id}).");

        if (!includeInactive && !company.IsActive)
        {
            throw new NotFoundException($"Firma bulunamadı (Id: {id}).");
        }

        return company.ToDto();
    }

    public async Task<CompanyDto> CreateAsync(CreateCompanyRequestDto request, CancellationToken cancellationToken = default)
    {
        var normalizedName = request.Name.Trim();

        var exists = await _companyRepository.AnyAsync(
            c => c.Name.ToLower() == normalizedName.ToLower() && c.TransportMode == request.TransportMode,
            cancellationToken);

        if (exists)
        {
            throw new ConflictException("Aynı ulaşım türünde bu firma adı zaten kayıtlı.");
        }

        var company = new Company
        {
            Name = normalizedName,
            TransportMode = request.TransportMode,
            BrandColor = request.BrandColor.Trim(),
            DefaultCabinNote = request.DefaultCabinNote.Trim(),
            IsActive = request.IsActive
        };

        await _companyRepository.AddAsync(company, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return company.ToDto();
    }

    public async Task<CompanyDto> UpdateAsync(int id, UpdateCompanyRequestDto request, CancellationToken cancellationToken = default)
    {
        var company = await _companyRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Firma bulunamadı (Id: {id}).");

        var normalizedName = request.Name.Trim();
        var duplicate = await _companyRepository.AnyAsync(
            c => c.Id != id && c.Name.ToLower() == normalizedName.ToLower() && c.TransportMode == request.TransportMode,
            cancellationToken);

        if (duplicate)
        {
            throw new ConflictException("Aynı ulaşım türünde başka bir firma bu adı kullanıyor.");
        }

        company.Name = normalizedName;
        company.TransportMode = request.TransportMode;
        company.BrandColor = request.BrandColor.Trim();
        company.DefaultCabinNote = request.DefaultCabinNote.Trim();
        company.IsActive = request.IsActive;

        _companyRepository.Update(company);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return company.ToDto();
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var company = await _companyRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Firma bulunamadı (Id: {id}).");

        var hasTrips = await _tripRepository.AnyAsync(t => t.CompanyId == id, cancellationToken);
        if (hasTrips)
        {
            throw new ConflictException("Bu firmaya ait seferler bulunduğu için silinemez; firmayı pasife alabilirsiniz.");
        }

        _companyRepository.Remove(company);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
