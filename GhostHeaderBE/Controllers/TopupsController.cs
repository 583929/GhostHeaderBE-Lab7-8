using GameApi.DTOs;
using GameApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameApi.Controllers;

// Nạp tiền phía người chơi (demo – không có ngân hàng thật). Xu chỉ được cộng khi admin duyệt.
[ApiController]
[Authorize]
[Route("api/topups")]
public sealed class TopupsController(TopupService topupService) : GameControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<TopupOrderResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMine()
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        return Ok(await topupService.GetMyOrdersAsync(accountId));
    }

    [HttpPost]
    [ProducesResponseType<TopupOrderResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreateTopupRequest request)
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        return ToActionResult(await topupService.CreateOrderAsync(accountId, request.PackageId!.Value), StatusCodes.Status201Created);
    }

    [HttpPut("{id:int}/cancel")]
    [ProducesResponseType<TopupOrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(int id)
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        return ToActionResult(await topupService.CancelOrderAsync(accountId, id));
    }
}
