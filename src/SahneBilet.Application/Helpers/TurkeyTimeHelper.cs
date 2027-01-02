namespace SahneBilet.Application.Helpers;

/// <summary>
/// Türkiye yerel tarihlerini (UTC+3) veritabanı UTC sorgu aralıklarına çevirir.
/// </summary>
public static class TurkeyTimeHelper
{
    private static readonly TimeZoneInfo TurkeyTimeZone = ResolveTurkeyTimeZone();

    public static (DateTime StartUtc, DateTime EndUtcExclusive) GetUtcBoundsForDate(DateOnly localDate)
    {
        var startLocal = localDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        var endLocal = localDate.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);

        var startUtc = DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeToUtc(startLocal, TurkeyTimeZone), DateTimeKind.Utc);
        var endUtc = DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeToUtc(endLocal, TurkeyTimeZone), DateTimeKind.Utc);
        return (startUtc, endUtc);
    }

    public static DateTime ToUtc(DateOnly localDate, TimeOnly localTime)
    {
        var local = localDate.ToDateTime(localTime, DateTimeKind.Unspecified);
        return DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeToUtc(local, TurkeyTimeZone), DateTimeKind.Utc);
    }

    public static DateTime EnsureUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    public static DateOnly GetCurrentTurkeyDate(TimeProvider timeProvider)
    {
        var turkeyNow = TimeZoneInfo.ConvertTimeFromUtc(timeProvider.GetUtcNow().UtcDateTime, TurkeyTimeZone);
        return DateOnly.FromDateTime(turkeyNow);
    }

    private static TimeZoneInfo ResolveTurkeyTimeZone()
    {
        if (TimeZoneInfo.TryFindSystemTimeZoneById("Europe/Istanbul", out var iana))
        {
            return iana;
        }

        if (TimeZoneInfo.TryFindSystemTimeZoneById("Turkey Standard Time", out var windows))
        {
            return windows;
        }

        return TimeZoneInfo.CreateCustomTimeZone("TR-UTC3", TimeSpan.FromHours(3), "Türkiye Saati", "TRT");
    }
}
