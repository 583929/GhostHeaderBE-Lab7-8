using GameApi.Data;
using GameApi.DTOs;
using Microsoft.EntityFrameworkCore;

namespace GameApi.Services;

public sealed class ClassService(AppDbContext db)
{
    /// <summary>GET /api/classes (công khai): 3 lớp kèm chỉ số, sắp theo Id.</summary>
    public async Task<IReadOnlyList<CharacterClassResponse>> GetAllAsync()
    {
        var classes = await db.CharacterClasses
            .AsNoTracking()
            .OrderBy(item => item.Id)
            .ToListAsync();

        return classes
            .Select(item => new CharacterClassResponse(
                item.Id,
                item.Name,
                item.BaseHp,
                item.BaseAttack,
                item.BaseDefense,
                item.HpPerLevel,
                item.AttackPerLevel,
                item.DefensePerLevel))
            .ToList();
    }
}
