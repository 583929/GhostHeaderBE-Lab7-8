using GameApi.Data;
using GameApi.DTOs;
using GameApi.Models;
using Microsoft.EntityFrameworkCore;

namespace GameApi.Services;

/// <summary>Bộ chỉ số tính từ lớp và cấp.</summary>
public readonly record struct CharacterStats(int Hp, int Attack, int Defense);

public sealed class CharacterService(AppDbContext db)
{
    public const int MaxLevel = 100;

    private const string NotFoundMessage = "Không tìm thấy nhân vật của bạn";
    private const string ClassNotFoundMessage = "Lớp nhân vật không tồn tại";
    private const string MaxLevelMessage = "Nhân vật đã đạt cấp tối đa (100)";

    /// <summary>
    /// Công thức Mục 4.4: chỉ số = gốc + (cấp − 1) × tăng mỗi cấp. Dùng chung cho tạo nhân vật và thăng cấp.
    /// Luôn tính lại từ công thức (không cộng dồn) nên chỉ số luôn khớp với cấp.
    /// </summary>
    public static CharacterStats CalculateStats(CharacterClass characterClass, int level)
    {
        var gainedLevels = level - 1;
        return new CharacterStats(
            characterClass.BaseHp + gainedLevels * characterClass.HpPerLevel,
            characterClass.BaseAttack + gainedLevels * characterClass.AttackPerLevel,
            characterClass.BaseDefense + gainedLevels * characterClass.DefensePerLevel);
    }

    /// <summary>Hàm chuyển Character → CharacterResponse dùng chung (cần Include CharacterClass để có className).</summary>
    public static CharacterResponse ToResponse(Character character) =>
        new(
            character.Id,
            character.Name,
            character.ClassId,
            character.CharacterClass?.Name ?? string.Empty,
            character.Level,
            character.Hp,
            character.Attack,
            character.Defense,
            character.AccountId);

    public async Task<IReadOnlyList<CharacterResponse>> GetMineAsync(int accountId)
    {
        var characters = await db.Characters
            .AsNoTracking()
            .Include(character => character.CharacterClass)
            .Where(character => character.AccountId == accountId)
            .OrderBy(character => character.Id)
            .ToListAsync();

        return characters.Select(ToResponse).ToList();
    }

    public async Task<ServiceResult<CharacterResponse>> CreateAsync(int accountId, CreateCharacterRequest request)
    {
        var characterClass = await db.CharacterClasses.SingleOrDefaultAsync(item => item.Id == request.ClassId);
        if (characterClass is null)
            return ServiceResult<CharacterResponse>.Fail(ServiceStatus.BadRequest, ClassNotFoundMessage);

        var stats = CalculateStats(characterClass, 1);
        var character = new Character
        {
            Name = request.Name,
            ClassId = characterClass.Id,
            CharacterClass = characterClass,
            Level = 1,
            Hp = stats.Hp,
            Attack = stats.Attack,
            Defense = stats.Defense,
            AccountId = accountId
        };
        db.Characters.Add(character);
        await db.SaveChangesAsync();

        return ServiceResult<CharacterResponse>.Ok(ToResponse(character));
    }

    /// <summary>PUT chỉ đổi tên; cấp và chỉ số giữ nguyên. Không phải của mình → null (404).</summary>
    public async Task<CharacterResponse?> RenameAsync(int accountId, int characterId, RenameCharacterRequest request)
    {
        var character = await db.Characters
            .Include(item => item.CharacterClass)
            .SingleOrDefaultAsync(item => item.Id == characterId && item.AccountId == accountId);
        if (character is null)
            return null;

        character.Name = request.Name;
        await db.SaveChangesAsync();
        return ToResponse(character);
    }

    /// <summary>Xóa nhân vật của mình. Không tìm thấy hoặc của người khác → false (404).</summary>
    public async Task<bool> DeleteAsync(int accountId, int characterId)
    {
        var character = await db.Characters.FindAsync(characterId);
        if (character is null || character.AccountId != accountId)
            return false;

        db.Characters.Remove(character);
        await db.SaveChangesAsync();
        return true;
    }

    /// <summary>POST /api/characters/{id}/level-up: cấp + 1 rồi tính lại Hp, Attack, Defense từ công thức.</summary>
    public async Task<ServiceResult<CharacterResponse>> LevelUpAsync(int accountId, int characterId)
    {
        var character = await db.Characters
            .Include(item => item.CharacterClass)
            .SingleOrDefaultAsync(item => item.Id == characterId && item.AccountId == accountId);
        if (character is null || character.CharacterClass is null)
            return ServiceResult<CharacterResponse>.Fail(ServiceStatus.NotFound, NotFoundMessage);

        if (character.Level >= MaxLevel)
            return ServiceResult<CharacterResponse>.Fail(ServiceStatus.Conflict, MaxLevelMessage);

        character.Level += 1;
        var stats = CalculateStats(character.CharacterClass, character.Level);
        character.Hp = stats.Hp;
        character.Attack = stats.Attack;
        character.Defense = stats.Defense;
        await db.SaveChangesAsync();

        return ServiceResult<CharacterResponse>.Ok(ToResponse(character));
    }
}
