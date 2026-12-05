using GameApi.DTOs;
using GameApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameApi.Controllers;

[ApiController]
[Authorize]
[Route("api/accounts")]
public sealed class AccountsController(AccountService accountService) : GameControllerBase
{
    private const string AccountNotFoundMessage = "Không tìm thấy tài khoản";

    [HttpGet("me")]
    [ProducesResponseType<AccountMeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMe()
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        var account = await accountService.GetMeAsync(accountId);
        return account is null
            ? NotFound(new { message = AccountNotFoundMessage })
            : Ok(account);
    }

    [HttpPut("me/password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        var result = await accountService.ChangePasswordAsync(accountId, request);
        switch (result)
        {
            case ChangePasswordResult.Changed:
                return NoContent();
            case ChangePasswordResult.WrongCurrentPassword:
                return BadRequest(new { message = "Mật khẩu hiện tại không đúng" });
            default:
                return NotFound(new { message = AccountNotFoundMessage });
        }
    }
}
