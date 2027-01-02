using FluentValidation;
using SahneBilet.Application.DTOs.TicketOrders;
using SahneBilet.Application.DTOs.Trips;
using SahneBilet.Application.Helpers;
using SahneBilet.Domain.Enums;

namespace SahneBilet.Application.Validators;

public sealed class CreateTripRequestValidator : AbstractValidator<CreateTripRequestDto>
{
    public CreateTripRequestValidator(TimeProvider timeProvider)
    {
        RuleFor(x => x.TripCode)
            .NotEmpty().WithMessage("Sefer kodu zorunludur.")
            .MaximumLength(30);

        RuleFor(x => x.CompanyId)
            .GreaterThan(0).WithMessage("Geçerli bir firma seçiniz.");

        RuleFor(x => x.OriginCityId)
            .GreaterThan(0).WithMessage("Kalkış şehri seçiniz.");

        RuleFor(x => x.DestinationCityId)
            .GreaterThan(0).WithMessage("Varış şehri seçiniz.")
            .NotEqual(x => x.OriginCityId).WithMessage("Kalkış ve varış şehirleri aynı olamaz.");

        RuleFor(x => x.DepartureTerminal)
            .NotEmpty().WithMessage("Kalkış terminali/garı/havalimanı zorunludur.")
            .MaximumLength(120);

        RuleFor(x => x.ArrivalTerminal)
            .NotEmpty().WithMessage("Varış terminali/garı/havalimanı zorunludur.")
            .MaximumLength(120);

        RuleFor(x => x.DepartureTimeUtc)
            .Must(dt => TurkeyTimeHelper.EnsureUtc(dt) > timeProvider.GetUtcNow().UtcDateTime)
            .WithMessage("Yeni seferin kalkış zamanı gelecekte olmalıdır.");

        RuleFor(x => x.ArrivalTimeUtc)
            .GreaterThan(x => x.DepartureTimeUtc)
            .WithMessage("Varış zamanı kalkış zamanından sonra olmalıdır.");

        RuleFor(x => x.BasePrice)
            .GreaterThanOrEqualTo(0).WithMessage("Taban bilet ücreti 0 veya daha büyük olmalıdır.");

        RuleFor(x => x.BusinessSurcharge)
            .GreaterThanOrEqualTo(0).WithMessage("Sınıf fark ücreti negatif olamaz.");

        RuleFor(x => x.SeatLayoutType)
            .IsInEnum().WithMessage("Geçersiz koltuk düzeni.");

        RuleFor(x => x.TotalSeats)
            .InclusiveBetween(6, 60).When(x => x.TotalSeats.HasValue)
            .WithMessage("Koltuk sayısı 6 ile 60 arasında olmalıdır.");
    }
}

public sealed class UpdateTripRequestValidator : AbstractValidator<UpdateTripRequestDto>
{
    public UpdateTripRequestValidator()
    {
        RuleFor(x => x.TripCode)
            .NotEmpty().WithMessage("Sefer kodu zorunludur.")
            .MaximumLength(30);

        RuleFor(x => x.CompanyId)
            .GreaterThan(0).WithMessage("Geçerli bir firma seçiniz.");

        RuleFor(x => x.OriginCityId)
            .GreaterThan(0).WithMessage("Kalkış şehri seçiniz.");

        RuleFor(x => x.DestinationCityId)
            .GreaterThan(0).WithMessage("Varış şehri seçiniz.")
            .NotEqual(x => x.OriginCityId).WithMessage("Kalkış ve varış şehirleri aynı olamaz.");

        RuleFor(x => x.DepartureTerminal)
            .NotEmpty().MaximumLength(120);

        RuleFor(x => x.ArrivalTerminal)
            .NotEmpty().MaximumLength(120);

        RuleFor(x => x.ArrivalTimeUtc)
            .GreaterThan(x => x.DepartureTimeUtc)
            .WithMessage("Varış zamanı kalkış zamanından sonra olmalıdır.");

        RuleFor(x => x.BasePrice)
            .GreaterThanOrEqualTo(0).WithMessage("Taban bilet ücreti negatif olamaz.");

        RuleFor(x => x.BusinessSurcharge)
            .GreaterThanOrEqualTo(0).WithMessage("Sınıf fark ücreti negatif olamaz.");
    }
}

public sealed class SeatSelectionRequestValidator : AbstractValidator<SeatSelectionRequestDto>
{
    public SeatSelectionRequestValidator()
    {
        RuleFor(x => x.SeatNumber)
            .NotEmpty().WithMessage("Koltuk numarası boş olamaz.")
            .MaximumLength(10);

        RuleFor(x => x.PassengerName)
            .NotEmpty().WithMessage("Yolcu adı soyadı zorunludur.")
            .MinimumLength(2).WithMessage("Yolcu adı en az 2 karakter olmalıdır.")
            .MaximumLength(120);
    }
}

public sealed class PurchaseTicketRequestValidator : AbstractValidator<PurchaseTicketRequestDto>
{
    public PurchaseTicketRequestValidator()
    {
        RuleFor(x => x.TripType)
            .IsInEnum().WithMessage("Geçersiz yolculuk tipi.");

        RuleFor(x => x.OutboundTripId)
            .GreaterThan(0).WithMessage("Gidiş seferi seçilmelidir.");

        RuleFor(x => x.OutboundSeats)
            .NotEmpty().WithMessage("En az 1 gidiş koltuğu seçilmelidir.")
            .Must(seats => seats.Count <= 6).WithMessage("Tek siparişte yön başına en fazla 6 koltuk alınabilir.");

        RuleForEach(x => x.OutboundSeats)
            .SetValidator(new SeatSelectionRequestValidator());

        When(x => x.TripType == TripType.RoundTrip, () =>
        {
            RuleFor(x => x.ReturnTripId)
                .NotNull().WithMessage("Gidiş-dönüş seçiminde dönüş seferi zorunludur.")
                .GreaterThan(0).WithMessage("Geçerli bir dönüş seferi seçilmelidir.");

            RuleFor(x => x.ReturnSeats)
                .NotNull().WithMessage("Gidiş-dönüş seçiminde dönüş koltukları zorunludur.")
                .Must(seats => seats != null && seats.Count >= 1 && seats.Count <= 6)
                .WithMessage("Dönüş yönünde 1 ile 6 arasında koltuk seçilmelidir.");

            RuleForEach(x => x.ReturnSeats!)
                .SetValidator(new SeatSelectionRequestValidator());
        });

        RuleFor(x => x.ContactEmail)
            .NotEmpty().WithMessage("İletişim e-postası zorunludur.")
            .EmailAddress().WithMessage("Geçerli bir iletişim e-postası giriniz.")
            .MaximumLength(150);

        RuleFor(x => x.ContactPhone)
            .NotEmpty().WithMessage("İletişim telefonu zorunludur.")
            .MinimumLength(7).WithMessage("Geçerli bir telefon numarası giriniz.")
            .MaximumLength(30);
    }
}
