using GameApi.DTOs;
using GameApi.Models;
using GameApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameApi.Controllers;

// Gắn vai trò ở MỨC LỚP để mọi action quản trị đều được bảo vệ, không sót action nào.
// Không token → 401; token Player → 403. Chữ "Admin" phải trùng đúng tên trong bảng Roles.
[ApiController]
[Authorize(Roles = AppRoles.Admin)]
[Route("api/admin")]
public sealed class AdminController(TopupService topupService, AdminService adminService) : GameControllerBase
{
    // status không bắt buộc. Truyền giá trị không có trong enum → ASP.NET tự trả 400.
    [HttpGet("topups")]
    [ProducesResponseType<IReadOnlyList<AdminTopupOrderResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetTopups([FromQuery] TopupStatus? status) =>
        Ok(await topupService.GetOrdersForAdminAsync(status));

    [HttpPut("topups/{id:int}/approve")]
    [ProducesResponseType<AdminTopupOrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Approve(int id)
    {
        if (!TryGetAccountId(out var adminId))
            return Unauthorized();

        return ToActionResult(await topupService.ApproveAsync(adminId, id));
    }

    [HttpPut("topups/{id:int}/reject")]
    [ProducesResponseType<AdminTopupOrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Reject(int id, RejectTopupRequest request)
    {
        if (!TryGetAccountId(out var adminId))
            return Unauthorized();

        return ToActionResult(await topupService.RejectAsync(adminId, id, request.Note));
    }

    [HttpGet("accounts")]
    [ProducesResponseType<IReadOnlyList<AdminAccountResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAccounts() => Ok(await adminService.GetAccountsAsync());

    [HttpGet("characters")]
    [ProducesResponseType<IReadOnlyList<AdminCharacterResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetCharacters() => Ok(await adminService.GetCharactersAsync());

    [HttpDelete("characters/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCharacter(int id)
    {
        var deleted = await adminService.DeleteCharacterAsync(id);
        return deleted
            ? NoContent()
            : NotFound(new { message = "Không tìm thấy nhân vật" });
    }
}
