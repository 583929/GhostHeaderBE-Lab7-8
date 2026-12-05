using GameApi.DTOs;
using GameApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace GameApi.Controllers;

// Công khai: web và Unity dùng API này để vẽ ô chọn lớp (không ghi cứng tên lớp ở client).
[ApiController]
[Route("api/classes")]
public sealed class ClassesController(ClassService classService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CharacterClassResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll() => Ok(await classService.GetAllAsync());
}
