namespace SahneBilet.Domain.Exceptions;

/// <summary>
/// Uygulama iş kurallarından kaynaklanan temel domain istisnası.
/// </summary>
public abstract class DomainException : Exception
{
    protected DomainException(string message, int statusCode, string title)
        : base(message)
    {
        StatusCode = statusCode;
        Title = title;
    }

    public int StatusCode { get; }
    public string Title { get; }
}

public sealed class NotFoundException : DomainException
{
    public NotFoundException(string message)
        : base(message, 404, "Kayıt bulunamadı")
    {
    }
}

public sealed class BusinessValidationException : DomainException
{
    public BusinessValidationException(string message)
        : base(message, 400, "İş kuralı doğrulama hatası")
    {
    }
}

public sealed class ConflictException : DomainException
{
    public ConflictException(string message)
        : base(message, 409, "Kaynak çakışması")
    {
    }
}

public sealed class InsufficientSeatsException : DomainException
{
    public InsufficientSeatsException(string message)
        : base(message, 409, "Yetersiz veya dolu koltuk")
    {
    }
}

public sealed class ForbiddenException : DomainException
{
    public ForbiddenException(string message)
        : base(message, 403, "Yetkisiz işlem")
    {
    }
}

public sealed class UnauthorizedDomainException : DomainException
{
    public UnauthorizedDomainException(string message)
        : base(message, 401, "Kimlik doğrulama hatası")
    {
    }
}
