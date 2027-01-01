using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SahneBilet.Application.Constants;
using SahneBilet.Application.DTOs.Trips;
using SahneBilet.Application.Interfaces.Services;

namespace SahneBilet.API.Controllers;

[ApiController]
[Route("api/trips")]
public sealed class TripsController : ControllerBase
{
    private readonly ITripService _tripService;

    public TripsController(ITripService tripService)
    {
        _tripService = tripService;
    }

    /// <summary>
    /// Aktif ve yaklaşan seferleri güzergah, tarih, ulaşım türü ve firma bazlı filtreleyerek döndürür.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(TripSearchResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<TripSearchResultDto>> Search(
        [FromQuery] TripSearchQueryDto query,
        CancellationToken cancellationToken) =>
        Ok(await _tripService.SearchTripsAsync(query, cancellationToken));

    /// <summary>
    /// Admin görünümü için tüm seferleri (aktif/pasif) döndürür.
    /// </summary>
    [HttpGet("admin")]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType(typeof(IReadOnlyList<TripListItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TripListItemDto>>> GetAllAdmin(CancellationToken cancellationToken) =>
        Ok(await _tripService.GetAllForAdminAsync(cancellationToken));

    /// <summary>
    /// Sefer detayını ve sınıf bazlı koltuk fiyatlarıyla koltuk haritasını döndürür.
    /// </summary>
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(TripDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TripDetailDto>> GetById(int id, CancellationToken cancellationToken) =>
        Ok(await _tripService.GetByIdAsync(id, User.IsInRole(RoleNames.Admin), cancellationToken));

    /// <summary>
    /// Belirli bir sefere ait koltuk listesini ve fiyatlarını döndürür.
    /// </summary>
    [HttpGet("{id:int}/seats")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<TripSeatDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TripSeatDto>>> GetSeats(int id, CancellationToken cancellationToken) =>
        Ok(await _tripService.GetSeatsByTripIdAsync(id, User.IsInRole(RoleNames.Admin), cancellationToken));

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType(typeof(TripDetailDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<TripDetailDto>> Create(
        [FromBody] CreateTripRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await _tripService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Trip.Id }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType(typeof(TripDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<TripDetailDto>> Update(
        int id,
        [FromBody] UpdateTripRequestDto request,
        CancellationToken cancellationToken) =>
        Ok(await _tripService.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _tripService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
