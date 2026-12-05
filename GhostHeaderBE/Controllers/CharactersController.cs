using GameApi.DTOs;
using GameApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameApi.Controllers;

[ApiController]
[Authorize]
[Route("api/characters")]
public sealed class CharactersController(CharacterService characterService) : GameControllerBase
{
    private const string NotFoundMessage = "Không tìm thấy nhân vật của bạn";

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CharacterResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMine()
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        return Ok(await characterService.GetMineAsync(accountId));
    }

    // Body: name (2–50 ký tự) và classId. Cấp 1, chỉ số tính theo lớp.
    [HttpPost]
    [ProducesResponseType<CharacterResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Create(CreateCharacterRequest request)
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        return ToActionResult(await characterService.CreateAsync(accountId, request), StatusCodes.Status201Created);
    }

    // Chỉ đổi tên. Cấp chỉ tăng qua API thăng cấp – không tin số liệu từ máy người chơi.
    [HttpPut("{id:int}")]
    [ProducesResponseType<CharacterResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Rename(int id, RenameCharacterRequest request)
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        var character = await characterService.RenameAsync(accountId, id, request);
        return character is null
            ? NotFound(new { message = NotFoundMessage })
            : Ok(character);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        var deleted = await characterService.DeleteAsync(accountId, id);
        return deleted
            ? NoContent()
            : NotFound(new { message = NotFoundMessage });
    }

    // POST (không phải PUT): mỗi lần gọi là một hành động, gọi 2 lần thì lên 2 cấp. Không có body.
    [HttpPost("{id:int}/level-up")]
    [ProducesResponseType<CharacterResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> LevelUp(int id)
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        return ToActionResult(await characterService.LevelUpAsync(accountId, id));
    }
}
