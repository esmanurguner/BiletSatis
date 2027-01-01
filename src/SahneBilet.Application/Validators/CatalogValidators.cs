using FluentValidation;
using SahneBilet.Application.DTOs.Cities;
using SahneBilet.Application.DTOs.Companies;

namespace SahneBilet.Application.Validators;

public sealed class CreateCityRequestValidator : AbstractValidator<CreateCityRequestDto>
{
    public CreateCityRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Şehir adı zorunludur.")
            .MaximumLength(100).WithMessage("Şehir adı en fazla 100 karakter olabilir.");

        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Şehir kodu zorunludur.")
            .Length(2, 10).WithMessage("Şehir kodu 2 ile 10 karakter arasında olmalıdır.");

        RuleFor(x => x)
            .Must(x => x.HasBusTerminal || x.HasTrainStation || x.HasAirport)
            .WithMessage("Şehir en az bir ulaşım terminaline (Otogar, Gar veya Havalimanı) sahip olmalıdır.");
    }
}

public sealed class UpdateCityRequestValidator : AbstractValidator<UpdateCityRequestDto>
{
    public UpdateCityRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Şehir adı zorunludur.")
            .MaximumLength(100).WithMessage("Şehir adı en fazla 100 karakter olabilir.");

        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Şehir kodu zorunludur.")
            .Length(2, 10).WithMessage("Şehir kodu 2 ile 10 karakter arasında olmalıdır.");

        RuleFor(x => x)
            .Must(x => x.HasBusTerminal || x.HasTrainStation || x.HasAirport)
            .WithMessage("Şehir en az bir ulaşım terminaline sahip olmalıdır.");
    }
}

public sealed class CreateCompanyRequestValidator : AbstractValidator<CreateCompanyRequestDto>
{
    public CreateCompanyRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Firma adı zorunludur.")
            .MaximumLength(120).WithMessage("Firma adı en fazla 120 karakter olabilir.");

        RuleFor(x => x.TransportMode)
            .IsInEnum().WithMessage("Geçersiz ulaşım türü.");

        RuleFor(x => x.BrandColor)
            .NotEmpty()
            .Matches("^#[0-9A-Fa-f]{6}$").WithMessage("Marka rengi geçerli bir HEX kod (#RRGGBB) olmalıdır.");

        RuleFor(x => x.DefaultCabinNote)
            .MaximumLength(200).WithMessage("Kabin açıklaması en fazla 200 karakter olabilir.");
    }
}

public sealed class UpdateCompanyRequestValidator : AbstractValidator<UpdateCompanyRequestDto>
{
    public UpdateCompanyRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Firma adı zorunludur.")
            .MaximumLength(120);

        RuleFor(x => x.TransportMode)
            .IsInEnum().WithMessage("Geçersiz ulaşım türü.");

        RuleFor(x => x.BrandColor)
            .NotEmpty()
            .Matches("^#[0-9A-Fa-f]{6}$").WithMessage("Marka rengi geçerli bir HEX kod (#RRGGBB) olmalıdır.");

        RuleFor(x => x.DefaultCabinNote)
            .MaximumLength(200);
    }
}
