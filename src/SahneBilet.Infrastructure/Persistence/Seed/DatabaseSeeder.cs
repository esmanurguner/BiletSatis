using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SahneBilet.Application.Constants;
using SahneBilet.Application.Helpers;
using SahneBilet.Application.Interfaces.Helpers;
using SahneBilet.Domain.Entities;
using SahneBilet.Domain.Enums;
using SahneBilet.Infrastructure.Identity;

namespace SahneBilet.Infrastructure.Persistence.Seed;

/// <summary>
/// Tekrar çalıştırılabilir (idempotent) başlangıç rol, kullanıcı, 81 il, 44 firma ve sefer verisi üreticisi.
/// </summary>
public sealed class DatabaseSeeder
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly ISeatLayoutGenerator _seatLayoutGenerator;
    private readonly IConfiguration _configuration;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(
        AppDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        ISeatLayoutGenerator seatLayoutGenerator,
        IConfiguration configuration,
        TimeProvider timeProvider,
        ILogger<DatabaseSeeder> logger)
    {
        _context = context;
        _userManager = userManager;
        _roleManager = roleManager;
        _seatLayoutGenerator = seatLayoutGenerator;
        _configuration = configuration;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await SeedRolesAndUsersAsync();
        await SeedTravelCatalogAsync(cancellationToken);
    }

    private async Task SeedRolesAndUsersAsync()
    {
        foreach (var roleName in new[] { RoleNames.Admin, RoleNames.User })
        {
            if (!await _roleManager.RoleExistsAsync(roleName))
            {
                var roleResult = await _roleManager.CreateAsync(new IdentityRole(roleName));
                if (!roleResult.Succeeded)
                {
                    _logger.LogWarning("{Role} rolü oluşturulamadı.", roleName);
                }
            }
        }

        await EnsureSeedUserAsync(
            email: _configuration["Seed:AdminEmail"],
            password: _configuration["Seed:AdminPassword"],
            fullName: "SahneBilet Yönetici",
            role: RoleNames.Admin);

        await EnsureSeedUserAsync(
            email: _configuration["Seed:UserEmail"],
            password: _configuration["Seed:UserPassword"],
            fullName: "Demo Yolcu",
            role: RoleNames.User);
    }

    private async Task EnsureSeedUserAsync(string? email, string? password, string fullName, string role)
    {
        if (string.IsNullOrWhiteSpace(email) || IsPlaceholder(password))
        {
            _logger.LogWarning("{Role} seed kullanıcısı için yapılandırmada geçerli şifre bulunamadı; kullanıcı oluşturulmadı.", role);
            return;
        }

        var normalizedEmail = email.Trim().ToLowerInvariant();
        var user = await _userManager.FindByEmailAsync(normalizedEmail);
        if (user is null)
        {
            user = new ApplicationUser
            {
                FullName = fullName,
                UserName = normalizedEmail,
                Email = normalizedEmail,
                EmailConfirmed = true,
                CreatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime
            };

            var result = await _userManager.CreateAsync(user, password!);
            if (!result.Succeeded)
            {
                _logger.LogWarning("{Email} seed kullanıcısı oluşturulamadı: {Errors}",
                    normalizedEmail,
                    string.Join(", ", result.Errors.Select(e => e.Description)));
                return;
            }
        }

        if (!await _userManager.IsInRoleAsync(user, role))
        {
            var addRoleResult = await _userManager.AddToRoleAsync(user, role);
            if (!addRoleResult.Succeeded)
            {
                _logger.LogWarning("{Email} kullanıcısına {Role} rolü atanamadı.", normalizedEmail, role);
            }
        }
    }

    private async Task SeedTravelCatalogAsync(CancellationToken cancellationToken)
    {
        await SeedMissingCitiesAsync(cancellationToken);
        await SeedMissingCompaniesAsync(cancellationToken);
        await SeedMissingTripsAsync(cancellationToken);
    }

    private async Task SeedMissingCitiesAsync(CancellationToken cancellationToken)
    {
        var existingCities = await _context.Cities.AsNoTracking().ToListAsync(cancellationToken);
        var existingNames = new HashSet<string>(existingCities.Select(c => c.Name), StringComparer.OrdinalIgnoreCase);
        var existingCodes = new HashSet<string>(existingCities.Select(c => c.Code), StringComparer.OrdinalIgnoreCase);

        var newCities = TurkeyCatalogData.CreateAllProvinces()
            .Where(p => !existingNames.Contains(p.Name) && !existingCodes.Contains(p.Code))
            .ToList();

        if (newCities.Count > 0)
        {
            await _context.Cities.AddRangeAsync(newCities, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task SeedMissingCompaniesAsync(CancellationToken cancellationToken)
    {
        var existingCompanies = await _context.Companies.AsNoTracking().ToListAsync(cancellationToken);
        var existingKeys = new HashSet<(string Name, TransportMode Mode)>(
            existingCompanies.Select(c => (c.Name.ToLowerInvariant(), c.TransportMode)));

        var newCompanies = TurkeyCatalogData.CreateAllCompanies()
            .Where(c => !existingKeys.Contains((c.Name.ToLowerInvariant(), c.TransportMode)))
            .ToList();

        if (newCompanies.Count > 0)
        {
            await _context.Companies.AddRangeAsync(newCompanies, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task SeedMissingTripsAsync(CancellationToken cancellationToken)
    {
        var existingCodeList = await _context.Trips
            .AsNoTracking()
            .Select(t => t.TripCode)
            .ToListAsync(cancellationToken);
        var existingCodes = new HashSet<string>(existingCodeList, StringComparer.OrdinalIgnoreCase);

        var cityMap = await _context.Cities.AsNoTracking()
            .ToDictionaryAsync(c => c.Code, c => c.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);
        var companyList = await _context.Companies.AsNoTracking().ToListAsync(cancellationToken);

        int Co(string name) => companyList.First(c => c.Name == name).Id;

        var baseDate = TurkeyTimeHelper.GetCurrentTurkeyDate(_timeProvider);
        var candidates = new List<Trip>();

        void AddIfNew(
            string tripCode,
            TransportMode mode,
            string companyName,
            string originCode,
            string destCode,
            string depTerminal,
            string arrTerminal,
            DateOnly localDate,
            TimeOnly localTime,
            TimeSpan duration,
            decimal basePrice,
            decimal surcharge,
            SeatLayoutType layout,
            string[] preBooked)
        {
            if (existingCodes.Contains(tripCode))
            {
                return;
            }

            if (!cityMap.TryGetValue(originCode, out var originId) || !cityMap.TryGetValue(destCode, out var destId))
            {
                return;
            }

            candidates.Add(BuildTrip(
                tripCode, mode, Co(companyName), originId, destId,
                depTerminal, arrTerminal, localDate, localTime, duration,
                basePrice, surcharge, layout, preBooked));
            existingCodes.Add(tripCode);
        }

        // Önümüzdeki 4 gün: İstanbul ↔ Ankara ana koridoru (farklı firmalar, saatler ve ücretler)
        for (var dayOffset = 1; dayOffset <= 4; dayOffset++)
        {
            var d = baseDate.AddDays(dayOffset);

            AddIfNew($"KML-{dayOffset}01", TransportMode.Bus, "Kamil Koç", "IST", "ANK",
                "Esenler Otogarı", "AŞTİ Otogarı", d, new(8, 30), TimeSpan.FromHours(6), 780m, 120m, SeatLayoutType.Bus2Plus1, new[] { "1A", "2B", "3C" });
            AddIfNew($"MTR-{dayOffset}02", TransportMode.Bus, "Metro Turizm", "IST", "ANK",
                "Alibeyköy Cep Otogarı", "AŞTİ Otogarı", d, new(11, 0), TimeSpan.FromMinutes(380), 690m, 0m, SeatLayoutType.Bus2Plus2, new[] { "1B", "2A" });
            AddIfNew($"PMK-{dayOffset}03", TransportMode.Bus, "Pamukkale Turizm", "IST", "ANK",
                "Dudullu Terminali", "AŞTİ Otogarı", d, new(15, 30), TimeSpan.FromMinutes(345), 840m, 140m, SeatLayoutType.Bus2Plus1, new[] { "2A", "4B" });
            AddIfNew($"VRN-{dayOffset}04", TransportMode.Bus, "Varan Turizm", "IST", "ANK",
                "Ataşehir Terminali", "AŞTİ Otogarı", d, new(19, 15), TimeSpan.FromMinutes(340), 910m, 160m, SeatLayoutType.Bus2Plus1, new[] { "1A" });

            AddIfNew($"YHT-{dayOffset}11", TransportMode.Train, "TCDD YHT", "IST", "ANK",
                "Söğütlüçeşme YHT Garı", "Ankara YHT Garı", d, new(7, 15), TimeSpan.FromMinutes(270), 540m, 270m, SeatLayoutType.Train2Plus2, new[] { "1A", "1B", "3C" });
            AddIfNew($"YHT-{dayOffset}12", TransportMode.Train, "TCDD YHT", "IST", "ANK",
                "Halkalı / Bakırköy YHT", "Ankara YHT Garı", d, new(13, 45), TimeSpan.FromMinutes(280), 590m, 290m, SeatLayoutType.Train2Plus2, new[] { "2B", "4D" });
            AddIfNew($"EXP-{dayOffset}13", TransportMode.Train, "TCDD Anahat", "IST", "ANK",
                "Pendik Tren Garı", "Ankara Garı", d, new(18, 10), TimeSpan.FromMinutes(360), 410m, 160m, SeatLayoutType.Train2Plus2, new[] { "1C" });

            AddIfNew($"PC-{dayOffset}21", TransportMode.Flight, "Pegasus", "IST", "ANK",
                "Sabiha Gökçen (SAW)", "Esenboğa (ESB)", d, new(7, 50), TimeSpan.FromMinutes(65), 1850m, 950m, SeatLayoutType.Flight3Plus3, new[] { "1A", "2C", "3D" });
            AddIfNew($"VF-{dayOffset}22", TransportMode.Flight, "AJet", "IST", "ANK",
                "Sabiha Gökçen (SAW)", "Esenboğa (ESB)", d, new(11, 40), TimeSpan.FromMinutes(70), 1990m, 900m, SeatLayoutType.Flight3Plus3, new[] { "2B", "3E" });
            AddIfNew($"TK-{dayOffset}23", TransportMode.Flight, "Türk Hava Yolları", "IST", "ANK",
                "İstanbul Havalimanı (IST)", "Esenboğa (ESB)", d, new(14, 20), TimeSpan.FromMinutes(70), 2650m, 1450m, SeatLayoutType.Flight3Plus3, new[] { "1B", "1C", "4A" });

            // Ankara -> İstanbul dönüş seferleri
            AddIfNew($"KML-R{dayOffset}01", TransportMode.Bus, "Kamil Koç", "ANK", "IST",
                "AŞTİ Otogarı", "Esenler Otogarı", d, new(17, 0), TimeSpan.FromHours(6), 790m, 120m, SeatLayoutType.Bus2Plus1, new[] { "1A" });
            AddIfNew($"YHT-R{dayOffset}11", TransportMode.Train, "TCDD YHT", "ANK", "IST",
                "Ankara YHT Garı", "Söğütlüçeşme YHT Garı", d, new(16, 30), TimeSpan.FromMinutes(270), 560m, 270m, SeatLayoutType.Train2Plus2, new[] { "2A" });
            AddIfNew($"TK-R{dayOffset}21", TransportMode.Flight, "Türk Hava Yolları", "ANK", "IST",
                "Esenboğa (ESB)", "İstanbul Havalimanı (IST)", d, new(19, 15), TimeSpan.FromMinutes(75), 2590m, 1400m, SeatLayoutType.Flight3Plus3, new[] { "2E" });
            AddIfNew($"PC-R{dayOffset}22", TransportMode.Flight, "Pegasus", "ANK", "IST",
                "Esenboğa (ESB)", "Sabiha Gökçen (SAW)", d, new(20, 45), TimeSpan.FromMinutes(65), 1890m, 950m, SeatLayoutType.Flight3Plus3, new[] { "3A" });
        }

        // Ulusal ve bölgesel firmalarla Türkiye geneli çok modlu popüler rotalar (Yarın + Sonraki Gün)
        var tomorrow = baseDate.AddDays(1);
        var dayAfter = baseDate.AddDays(2);

        AddIfNew("PMK-301", TransportMode.Bus, "Pamukkale Turizm", "IST", "IZM", "Esenler Otogarı", "İzmir Otogarı", tomorrow, new(9, 15), TimeSpan.FromHours(7), 920m, 150m, SeatLayoutType.Bus2Plus1, new[] { "1A", "2C" });
        AddIfNew("NLF-302", TransportMode.Bus, "Nilüfer Turizm", "IST", "IZM", "Dudullu Terminali", "İzmir Otogarı", tomorrow, new(13, 0), TimeSpan.FromHours(7), 890m, 130m, SeatLayoutType.Bus2Plus1, new[] { "2A" });
        AddIfNew("PC-302", TransportMode.Flight, "Pegasus", "IST", "IZM", "Sabiha Gökçen (SAW)", "Adnan Menderes (ADB)", tomorrow, new(12, 10), TimeSpan.FromMinutes(70), 2150m, 980m, SeatLayoutType.Flight3Plus3, new[] { "1F", "3B" });
        AddIfNew("XQ-303", TransportMode.Flight, "SunExpress", "IZM", "AYT", "Adnan Menderes (ADB)", "Antalya Havalimanı (AYT)", tomorrow, new(10, 30), TimeSpan.FromMinutes(65), 1740m, 750m, SeatLayoutType.Flight3Plus3, new[] { "2C" });
        AddIfNew("PMK-R301", TransportMode.Bus, "Pamukkale Turizm", "IZM", "IST", "İzmir Otogarı", "Esenler Otogarı", dayAfter, new(14, 0), TimeSpan.FromHours(7), 940m, 150m, SeatLayoutType.Bus2Plus1, Array.Empty<string>());

        AddIfNew("TK-401", TransportMode.Flight, "Türk Hava Yolları", "IST", "AYT", "İstanbul Havalimanı (IST)", "Antalya Havalimanı (AYT)", tomorrow, new(10, 0), TimeSpan.FromMinutes(80), 2890m, 1500m, SeatLayoutType.Flight3Plus3, new[] { "1A", "2B" });
        AddIfNew("XC-403", TransportMode.Flight, "Corendon Airlines", "IST", "AYT", "Sabiha Gökçen (SAW)", "Antalya Havalimanı (AYT)", tomorrow, new(16, 15), TimeSpan.FromMinutes(80), 2190m, 890m, SeatLayoutType.Flight3Plus3, new[] { "3D" });
        AddIfNew("KML-402", TransportMode.Bus, "Kamil Koç", "ANK", "AYT", "AŞTİ Otogarı", "Antalya Otogarı", tomorrow, new(21, 30), TimeSpan.FromMinutes(450), 860m, 140m, SeatLayoutType.Bus2Plus1, new[] { "3A" });
        AddIfNew("GAK-404", TransportMode.Bus, "Güney Akdeniz Seyahat", "AYT", "ANK", "Antalya Otogarı", "AŞTİ Otogarı", dayAfter, new(10, 0), TimeSpan.FromMinutes(460), 790m, 110m, SeatLayoutType.Bus2Plus1, Array.Empty<string>());

        AddIfNew("YHT-501", TransportMode.Train, "TCDD YHT", "ANK", "ESK", "Ankara YHT Garı", "Eskişehir Garı", tomorrow, new(9, 0), TimeSpan.FromMinutes(95), 295m, 145m, SeatLayoutType.Train2Plus2, new[] { "1A" });
        AddIfNew("YHT-502", TransportMode.Train, "TCDD YHT", "ANK", "KNY", "Ankara YHT Garı", "Konya YHT Garı", tomorrow, new(11, 15), TimeSpan.FromMinutes(110), 330m, 160m, SeatLayoutType.Train2Plus2, new[] { "2C" });
        AddIfNew("YHT-503", TransportMode.Train, "TCDD YHT", "ANK", "VAS", "Ankara YHT Garı", "Sivas YHT Garı", tomorrow, new(13, 10), TimeSpan.FromMinutes(150), 475m, 220m, SeatLayoutType.Train2Plus2, new[] { "1B" });
        AddIfNew("DOGU-504", TransportMode.Train, "TCDD Turistik", "ANK", "KRS", "Ankara Garı", "Kars Garı", tomorrow, new(16, 0), TimeSpan.FromHours(24), 1650m, 950m, SeatLayoutType.Train2Plus2, new[] { "1A", "2B" });

        AddIfNew("VF-601", TransportMode.Flight, "AJet", "IST", "TZX", "Sabiha Gökçen (SAW)", "Trabzon Havalimanı (TZX)", tomorrow, new(13, 20), TimeSpan.FromMinutes(105), 2290m, 1100m, SeatLayoutType.Flight3Plus3, new[] { "2A", "4F" });
        AddIfNew("AOU-602", TransportMode.Bus, "Ali Osman Ulusoy", "IST", "TZX", "Esenler Otogarı", "Trabzon Otogarı", tomorrow, new(18, 0), TimeSpan.FromHours(15), 1450m, 200m, SeatLayoutType.Bus2Plus1, new[] { "1A" });
        AddIfNew("LKS-603", TransportMode.Bus, "Lüks Karadeniz", "IST", "SZF", "Esenler Otogarı", "Samsun Otogarı", tomorrow, new(20, 30), TimeSpan.FromHours(10), 1080m, 150m, SeatLayoutType.Bus2Plus1, Array.Empty<string>());
        AddIfNew("ART-604", TransportMode.Bus, "Lüks Artvin Seyahat", "TZX", "ART", "Trabzon Otogarı", "Artvin Terminali", tomorrow, new(11, 0), TimeSpan.FromMinutes(210), 480m, 80m, SeatLayoutType.Bus2Plus1, Array.Empty<string>());

        AddIfNew("NLF-701", TransportMode.Bus, "Nilüfer Turizm", "IST", "BRS", "Alibeyköy Otogarı", "Bursa Şehirlerarası Terminali", tomorrow, new(10, 0), TimeSpan.FromMinutes(150), 420m, 70m, SeatLayoutType.Bus2Plus1, new[] { "2A" });
        AddIfNew("EFE-702", TransportMode.Bus, "Efe Tur", "IST", "KCL", "Esenler Otogarı", "İzmit Otogarı", tomorrow, new(9, 45), TimeSpan.FromMinutes(105), 310m, 50m, SeatLayoutType.Bus2Plus1, Array.Empty<string>());
        AddIfNew("TRV-703", TransportMode.Bus, "Çanakkale Truva Turizm", "IST", "CKL", "Esenler Otogarı", "Çanakkale Otogarı", tomorrow, new(12, 30), TimeSpan.FromHours(5), 680m, 100m, SeatLayoutType.Bus2Plus1, Array.Empty<string>());
        AddIfNew("CKR-704", TransportMode.Bus, "Kamil Koç", "ANK", "CKR", "AŞTİ Otogarı", "Çankırı Otogarı", tomorrow, new(14, 0), TimeSpan.FromMinutes(115), 290m, 50m, SeatLayoutType.Bus2Plus1, Array.Empty<string>());

        AddIfNew("HAS-801", TransportMode.Bus, "Has Turizm", "ANK", "HTY", "AŞTİ Otogarı", "Hatay Otogarı", tomorrow, new(19, 30), TimeSpan.FromHours(9), 1150m, 150m, SeatLayoutType.Bus2Plus1, Array.Empty<string>());
        AddIfNew("SEC-802", TransportMode.Bus, "Seç Turizm", "IST", "GZT", "Esenler Otogarı", "Gaziantep Otogarı", tomorrow, new(17, 30), TimeSpan.FromHours(15), 1490m, 200m, SeatLayoutType.Bus2Plus1, new[] { "1A" });
        AddIfNew("BEN-803", TransportMode.Bus, "Ben Turizm", "ANK", "GZT", "AŞTİ Otogarı", "Gaziantep Otogarı", tomorrow, new(20, 0), TimeSpan.FromHours(9), 1090m, 150m, SeatLayoutType.Bus2Plus1, Array.Empty<string>());
        AddIfNew("ASA-804", TransportMode.Bus, "As Adana Seyahat", "ANK", "ADA", "AŞTİ Otogarı", "Adana Otogarı", tomorrow, new(16, 0), TimeSpan.FromMinutes(390), 820m, 120m, SeatLayoutType.Bus2Plus1, Array.Empty<string>());
        AddIfNew("SUH-805", TransportMode.Bus, "Süha Turizm", "ANK", "ASR", "AŞTİ Otogarı", "Kayseri Otogarı", tomorrow, new(12, 0), TimeSpan.FromMinutes(270), 590m, 90m, SeatLayoutType.Bus2Plus1, Array.Empty<string>());
        AddIfNew("KNT-806", TransportMode.Bus, "Kontur Turizm", "KNY", "AYT", "Konya Otogarı", "Antalya Otogarı", tomorrow, new(11, 30), TimeSpan.FromMinutes(285), 540m, 80m, SeatLayoutType.Bus2Plus1, Array.Empty<string>());

        AddIfNew("OZD-901", TransportMode.Bus, "Öz Diyarbakır Seyahat", "ANK", "DIY", "AŞTİ Otogarı", "Diyarbakır Otogarı", tomorrow, new(18, 30), TimeSpan.FromHours(13), 1320m, 180m, SeatLayoutType.Bus2Plus1, Array.Empty<string>());
        AddIfNew("STR-902", TransportMode.Bus, "Star Diyarbakır", "IST", "DIY", "Esenler Otogarı", "Diyarbakır Otogarı", tomorrow, new(15, 0), TimeSpan.FromHours(19), 1750m, 220m, SeatLayoutType.Bus2Plus1, Array.Empty<string>());
        AddIfNew("AST-903", TransportMode.Bus, "Astor Seyahat", "ANK", "GNY", "AŞTİ Otogarı", "Şanlıurfa Otogarı", tomorrow, new(21, 0), TimeSpan.FromHours(11), 1190m, 150m, SeatLayoutType.Bus2Plus1, Array.Empty<string>());
        AddIfNew("VAN-904", TransportMode.Bus, "Best Van Turizm", "ANK", "VAN", "AŞTİ Otogarı", "Van Otogarı", tomorrow, new(16, 45), TimeSpan.FromHours(17), 1690m, 210m, SeatLayoutType.Bus2Plus1, Array.Empty<string>());
        AddIfNew("ESD-905", TransportMode.Bus, "Esadaş Turizm", "ANK", "EZR", "AŞTİ Otogarı", "Erzurum Otogarı", tomorrow, new(19, 0), TimeSpan.FromHours(12), 1250m, 160m, SeatLayoutType.Bus2Plus1, Array.Empty<string>());
        AddIfNew("ISP-906", TransportMode.Bus, "Isparta Petrol Turizm", "IZM", "ISP", "İzmir Otogarı", "Isparta Otogarı", tomorrow, new(10, 30), TimeSpan.FromMinutes(345), 680m, 100m, SeatLayoutType.Bus2Plus1, Array.Empty<string>());
        AddIfNew("TK-907", TransportMode.Flight, "Türk Hava Yolları", "IST", "DIY", "İstanbul Havalimanı (IST)", "Diyarbakır Havalimanı (DIY)", tomorrow, new(15, 45), TimeSpan.FromMinutes(115), 2750m, 1450m, SeatLayoutType.Flight3Plus3, new[] { "1A" });
        AddIfNew("VF-908", TransportMode.Flight, "AJet", "ANK", "ADA", "Esenboğa (ESB)", "Çukurova Havalimanı (ADA)", tomorrow, new(13, 15), TimeSpan.FromMinutes(65), 1820m, 850m, SeatLayoutType.Flight3Plus3, Array.Empty<string>());
        AddIfNew("REG-909", TransportMode.Train, "TCDD Bölgesel", "IZM", "DNZ", "Basmane Garı", "Denizli Garı", tomorrow, new(10, 15), TimeSpan.FromMinutes(280), 260m, 0m, SeatLayoutType.Train2Plus2, Array.Empty<string>());

        // Bugün ve yarın: Kocaeli ↔ Çankırı örnek otobüs seferleri
        AddIfNew("EFE-711", TransportMode.Bus, "Efe Tur", "KCL", "CKR", "İzmit Otogarı", "Çankırı Otogarı", baseDate, new(18, 0), TimeSpan.FromMinutes(280), 650m, 100m, SeatLayoutType.Bus2Plus1, new[] { "1A", "2B" });
        AddIfNew("KML-R711", TransportMode.Bus, "Kamil Koç", "CKR", "KCL", "Çankırı Otogarı", "İzmit Otogarı", baseDate, new(20, 30), TimeSpan.FromMinutes(285), 670m, 100m, SeatLayoutType.Bus2Plus1, new[] { "1A" });
        AddIfNew("EFE-712", TransportMode.Bus, "Efe Tur", "KCL", "CKR", "İzmit Otogarı", "Çankırı Otogarı", tomorrow, new(9, 30), TimeSpan.FromMinutes(270), 640m, 100m, SeatLayoutType.Bus2Plus1, new[] { "1A", "3C" });
        AddIfNew("KML-713", TransportMode.Bus, "Kamil Koç", "KCL", "CKR", "İzmit Otogarı", "Çankırı Otogarı", tomorrow, new(14, 15), TimeSpan.FromMinutes(285), 680m, 110m, SeatLayoutType.Bus2Plus1, new[] { "2B" });
        AddIfNew("EFE-R712", TransportMode.Bus, "Efe Tur", "CKR", "KCL", "Çankırı Otogarı", "İzmit Otogarı", tomorrow, new(16, 30), TimeSpan.FromMinutes(275), 640m, 100m, SeatLayoutType.Bus2Plus1, new[] { "1B" });
        AddIfNew("MTR-R713", TransportMode.Bus, "Metro Turizm", "CKR", "KCL", "Çankırı Otogarı", "İzmit Otogarı", tomorrow, new(19, 0), TimeSpan.FromMinutes(300), 590m, 0m, SeatLayoutType.Bus2Plus2, Array.Empty<string>());

        if (candidates.Count > 0)
        {
            await _context.Trips.AddRangeAsync(candidates, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

    private Trip BuildTrip(
        string tripCode,
        TransportMode mode,
        int companyId,
        int originCityId,
        int destinationCityId,
        string departureTerminal,
        string arrivalTerminal,
        DateOnly localDate,
        TimeOnly localTime,
        TimeSpan duration,
        decimal basePrice,
        decimal businessSurcharge,
        SeatLayoutType layoutType,
        string[] preBookedSeatNumbers)
    {
        var departureUtc = TurkeyTimeHelper.ToUtc(localDate, localTime);
        var arrivalUtc = departureUtc.Add(duration);

        var seats = _seatLayoutGenerator.GenerateSeats(layoutType).ToList();
        var bookedSet = new HashSet<string>(preBookedSeatNumbers, StringComparer.OrdinalIgnoreCase);

        foreach (var seat in seats)
        {
            if (bookedSet.Contains(seat.SeatNumber))
            {
                seat.IsBooked = true;
            }
        }

        var bookedCount = seats.Count(s => s.IsBooked);

        return new Trip
        {
            TripCode = tripCode,
            TransportMode = mode,
            CompanyId = companyId,
            OriginCityId = originCityId,
            DestinationCityId = destinationCityId,
            DepartureTerminal = departureTerminal,
            ArrivalTerminal = arrivalTerminal,
            DepartureTimeUtc = departureUtc,
            ArrivalTimeUtc = arrivalUtc,
            BasePrice = basePrice,
            BusinessSurcharge = businessSurcharge,
            SeatLayoutType = layoutType,
            TotalSeats = seats.Count,
            AvailableSeats = seats.Count - bookedCount,
            IsActive = true,
            Seats = seats
        };
    }

    private static bool IsPlaceholder(string? value) =>
        string.IsNullOrWhiteSpace(value)
        || value.StartsWith("YEREL_ORTAM", StringComparison.OrdinalIgnoreCase)
        || value.StartsWith("BURAYA_", StringComparison.OrdinalIgnoreCase);
}
