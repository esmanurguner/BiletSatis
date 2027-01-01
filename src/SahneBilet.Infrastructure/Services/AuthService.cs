using Microsoft.AspNetCore.Identity;
using SahneBilet.Application.Constants;
using SahneBilet.Application.DTOs.Auth;
using SahneBilet.Application.Interfaces.Services;
using SahneBilet.Domain.Exceptions;
using SahneBilet.Infrastructure.Identity;

namespace SahneBilet.Infrastructure.Services;

public sealed class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly IJwtTokenGenerator _tokenGenerator;
    private readonly TimeProvider _timeProvider;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IJwtTokenGenerator tokenGenerator,
        TimeProvider timeProvider)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _tokenGenerator = tokenGenerator;
        _timeProvider = timeProvider;
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterRequestDto request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var existingUser = await _userManager.FindByEmailAsync(normalizedEmail);
        if (existingUser is not null)
        {
            throw new ConflictException("Bu e-posta adresi ile daha önce kayıt olunmuş.");
        }

        if (!await _roleManager.RoleExistsAsync(RoleNames.User))
        {
            var roleResult = await _roleManager.CreateAsync(new IdentityRole(RoleNames.User));
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException("Kullanıcı rolü oluşturulamadı.");
            }
        }

        var user = new ApplicationUser
        {
            FullName = request.FullName.Trim(),
            UserName = normalizedEmail,
            Email = normalizedEmail,
            EmailConfirmed = true,
            CreatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            var errors = string.Join(" ", createResult.Errors.Select(e => e.Description));
            throw new BusinessValidationException(errors);
        }

        var addRoleResult = await _userManager.AddToRoleAsync(user, RoleNames.User);
        if (!addRoleResult.Succeeded)
        {
            throw new InvalidOperationException("Kullanıcıya varsayılan rol atanamadı.");
        }

        IReadOnlyList<string> roles = new[] { RoleNames.User };
        var (token, expiresAtUtc) = _tokenGenerator.GenerateToken(user, roles);

        return new AuthResponseDto
        {
            Token = token,
            ExpiresAtUtc = expiresAtUtc,
            User = new UserProfileDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                Roles = roles
            }
        };
    }

    public async Task<AuthResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _userManager.FindByEmailAsync(normalizedEmail);

        if (user is null)
        {
            throw new UnauthorizedDomainException("E-posta veya şifre hatalı.");
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            throw new UnauthorizedDomainException("Çok fazla başarısız giriş denemesi. Hesabınız geçici olarak kilitlendi.");
        }

        if (!await _userManager.CheckPasswordAsync(user, request.Password))
        {
            await _userManager.AccessFailedAsync(user);
            throw new UnauthorizedDomainException("E-posta veya şifre hatalı.");
        }

        await _userManager.ResetAccessFailedCountAsync(user);

        var roles = (await _userManager.GetRolesAsync(user)).ToList();
        var (token, expiresAtUtc) = _tokenGenerator.GenerateToken(user, roles);

        return new AuthResponseDto
        {
            Token = token,
            ExpiresAtUtc = expiresAtUtc,
            User = new UserProfileDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                Roles = roles
            }
        };
    }

    public async Task<UserProfileDto> GetCurrentUserAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId)
            ?? throw new NotFoundException("Kullanıcı profili bulunamadı.");

        var roles = (await _userManager.GetRolesAsync(user)).ToList();

        return new UserProfileDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            Roles = roles
        };
    }
}
