using GameApi.Data;
using GameApi.DTOs;
using Microsoft.EntityFrameworkCore;

namespace GameApi.Services;

/// <summary>Quản lý tài khoản và nhân vật cho admin. Không có hàm nào sửa số dư hay vai trò.</summary>
public sealed class AdminService(AppDbContext db)
{
    public async Task<IReadOnlyList<AdminAccountResponse>> GetAccountsAsync()
    {
        var rows = await db.Accounts
            .AsNoTracking()
            .OrderBy(account => account.Id)
            .Select(account => new
            {
                account.Id,
                account.Username,
                RoleName = account.Role!.Name,
                account.AccountCode,
                account.Balance,
                CharacterCount = account.Characters.Count,
                account.CreatedAt
            })
            .ToListAsync();

        return rows
            .Select(row => new AdminAccountResponse(
                row.Id,
                row.Username,
                row.RoleName,
                row.AccountCode,
                row.Balance,
                row.CharacterCount,
                Utc.Mark(row.CreatedAt)))
            .ToList();
    }

    public async Task<IReadOnlyList<AdminCharacterResponse>> GetCharactersAsync()
    {
        var characters = await db.Characters
            .AsNoTracking()
            .Include(character => character.CharacterClass)
            .Include(character => character.Account)
            .OrderBy(character => character.Id)
            .ToListAsync();

        return characters
            .Select(character => new AdminCharacterResponse(
                character.Id,
                character.Name,
                character.ClassId,
                character.CharacterClass?.Name ?? string.Empty,
                character.Level,
                character.Hp,
                character.Attack,
                character.Defense,
                character.AccountId,
                character.Account?.Username ?? string.Empty))
            .ToList();
    }

    /// <summary>Xóa nhân vật của bất kỳ ai. Không có → false (404).</summary>
    public async Task<bool> DeleteCharacterAsync(int characterId)
    {
        var character = await db.Characters.FindAsync(characterId);
        if (character is null)
            return false;

        db.Characters.Remove(character);
        await db.SaveChangesAsync();
        return true;
    }
}
