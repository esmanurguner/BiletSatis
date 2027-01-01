using SahneBilet.Domain.Enums;

namespace SahneBilet.Application.DTOs.Companies;

public sealed class CompanyDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public TransportMode TransportMode { get; set; }
    public string TransportModeName { get; set; } = string.Empty;
    public string BrandColor { get; set; } = "#0F4C81";
    public string DefaultCabinNote { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public sealed class CreateCompanyRequestDto
{
    public string Name { get; set; } = string.Empty;
    public TransportMode TransportMode { get; set; }
    public string BrandColor { get; set; } = "#0F4C81";
    public string DefaultCabinNote { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

public sealed class UpdateCompanyRequestDto
{
    public string Name { get; set; } = string.Empty;
    public TransportMode TransportMode { get; set; }
    public string BrandColor { get; set; } = "#0F4C81";
    public string DefaultCabinNote { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
