using GameApi.DTOs;
using GameApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace GameApi.Controllers;

// Công khai: trang chủ hiện bảng giá mà không cần đăng nhập.
[ApiController]
[Route("api/topup-packages")]
public sealed class TopupPackagesController(TopupService topupService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<TopupPackageResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetActive() => Ok(await topupService.GetActivePackagesAsync());
}
