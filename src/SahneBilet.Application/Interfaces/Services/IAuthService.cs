using SahneBilet.Application.DTOs.Auth;

namespace SahneBilet.Application.Interfaces.Services;

public interface IAuthService
{
    Task<AuthResponseDto> RegisterAsync(RegisterRequestDto request, CancellationToken cancellationToken = default);
    Task<AuthResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default);
    Task<UserProfileDto> GetCurrentUserAsync(string userId, CancellationToken cancellationToken = default);
}
