using System.Security.Claims;
using GameApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace GameApi.Controllers;

/// <summary>Phần dùng chung cho các controller cần đăng nhập.</summary>
public abstract class GameControllerBase : ControllerBase
{
    /// <summary>Id tài khoản luôn lấy từ token (claim NameIdentifier), không bao giờ nhận từ query / body.</summary>
    protected bool TryGetAccountId(out int accountId) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out accountId);

    /// <summary>Đổi kết quả nghiệp vụ thành mã HTTP. Lỗi luôn có dạng { "message": "..." }.</summary>
    protected IActionResult ToActionResult<T>(ServiceResult<T> result, int successStatusCode = StatusCodes.Status200OK)
    {
        switch (result.Status)
        {
            case ServiceStatus.Ok:
                return StatusCode(successStatusCode, result.Value);
            case ServiceStatus.BadRequest:
                return BadRequest(new { message = result.Message });
            case ServiceStatus.NotFound:
                return NotFound(new { message = result.Message });
            default:
                return Conflict(new { message = result.Message });
        }
    }
}
