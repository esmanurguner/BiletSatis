using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SahneBilet.Application.Constants;
using SahneBilet.Application.DTOs.Cities;
using SahneBilet.Application.Interfaces.Services;

namespace SahneBilet.API.Controllers;

[ApiController]
[Route("api/cities")]
public sealed class CitiesController : ControllerBase
{
    private readonly ICityService _cityService;

    public CitiesController(ICityService cityService)
    {
        _cityService = cityService;
    }

    /// <summary>
    /// Sefer aramalarında seçilebilen şehir listesini döndürür.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<CityDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CityDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await _cityService.GetAllAsync(cancellationToken));

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(CityDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CityDto>> GetById(int id, CancellationToken cancellationToken) =>
        Ok(await _cityService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType(typeof(CityDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<CityDto>> Create(
        [FromBody] CreateCityRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await _cityService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType(typeof(CityDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<CityDto>> Update(
        int id,
        [FromBody] UpdateCityRequestDto request,
        CancellationToken cancellationToken) =>
        Ok(await _cityService.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _cityService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
