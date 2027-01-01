using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SahneBilet.Application.Constants;
using SahneBilet.Application.DTOs.TicketOrders;
using SahneBilet.Application.Interfaces.Services;
using SahneBilet.Domain.Exceptions;

namespace SahneBilet.API.Controllers;

[ApiController]
[Route("api/ticket-orders")]
[Authorize]
public sealed class TicketOrdersController : ControllerBase
{
    private readonly ITicketOrderService _ticketOrderService;

    public TicketOrdersController(ITicketOrderService ticketOrderService)
    {
        _ticketOrderService = ticketOrderService;
    }

    /// <summary>
    /// Tek yön veya gidiş-dönüş seçili koltuklar için sunucu taraflı fiyat hesabıyla PNR oluşturur.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(TicketOrderResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TicketOrderResponseDto>> Purchase(
        [FromBody] PurchaseTicketRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var created = await _ticketOrderService.PurchaseTicketAsync(userId, request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>
    /// Giriş yapmış kullanıcının PNR bilet geçmişini döndürür.
    /// </summary>
    [HttpGet("my")]
    [ProducesResponseType(typeof(IReadOnlyList<TicketOrderResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TicketOrderResponseDto>>> GetMyOrders(CancellationToken cancellationToken) =>
        Ok(await _ticketOrderService.GetMyOrdersAsync(GetCurrentUserId(), cancellationToken));

    /// <summary>
    /// Yönetici için tüm bilet siparişlerini döndürür.
    /// </summary>
    [HttpGet]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType(typeof(IReadOnlyList<TicketOrderResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TicketOrderResponseDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await _ticketOrderService.GetAllOrdersAsync(cancellationToken));

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(TicketOrderResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketOrderResponseDto>> GetById(int id, CancellationToken cancellationToken) =>
        Ok(await _ticketOrderService.GetByIdAsync(id, GetCurrentUserId(), User.IsInRole(RoleNames.Admin), cancellationToken));

    /// <summary>
    /// Bilet siparişini iptal eder ve kilitli koltukları tekrar satışa açar.
    /// </summary>
    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(typeof(TicketOrderResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TicketOrderResponseDto>> Cancel(int id, CancellationToken cancellationToken) =>
        Ok(await _ticketOrderService.CancelOrderAsync(id, GetCurrentUserId(), User.IsInRole(RoleNames.Admin), cancellationToken));

    private string GetCurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedDomainException("Geçersiz oturum bilgisi.");
}
