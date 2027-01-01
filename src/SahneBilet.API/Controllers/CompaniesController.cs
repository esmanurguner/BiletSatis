using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SahneBilet.Application.Constants;
using SahneBilet.Application.DTOs.Companies;
using SahneBilet.Application.Interfaces.Services;
using SahneBilet.Domain.Enums;

namespace SahneBilet.API.Controllers;

[ApiController]
[Route("api/companies")]
public sealed class CompaniesController : ControllerBase
{
    private readonly ICompanyService _companyService;

    public CompaniesController(ICompanyService companyService)
    {
        _companyService = companyService;
    }

    /// <summary>
    /// Otobüs, tren ve uçak firmalarını döndürür (opsiyonel ulaşım türü filtreli).
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<CompanyDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CompanyDto>>> GetAll(
        [FromQuery] TransportMode? transportMode,
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var allowInactive = includeInactive && User.IsInRole(RoleNames.Admin);
        return Ok(await _companyService.GetAllAsync(transportMode, allowInactive, cancellationToken));
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(CompanyDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<CompanyDto>> GetById(int id, CancellationToken cancellationToken) =>
        Ok(await _companyService.GetByIdAsync(id, User.IsInRole(RoleNames.Admin), cancellationToken));

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType(typeof(CompanyDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<CompanyDto>> Create(
        [FromBody] CreateCompanyRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await _companyService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType(typeof(CompanyDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<CompanyDto>> Update(
        int id,
        [FromBody] UpdateCompanyRequestDto request,
        CancellationToken cancellationToken) =>
        Ok(await _companyService.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _companyService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
