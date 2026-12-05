namespace GameApi.Models;

public sealed class Character
{
    public int Id { get; set; }
    public required string Name { get; set; }

    /// <summary>Khóa ngoại tới CharacterClasses (thay cho cột chuỗi Class của ASM 1).</summary>
    public int ClassId { get; set; }
    public CharacterClass? CharacterClass { get; set; }

    // Cấp và chỉ số do server tính (CharacterService.CalculateStats), người chơi không gửi lên được.
    public int Level { get; set; } = 1;
    public int Hp { get; set; }
    public int Attack { get; set; }
    public int Defense { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int AccountId { get; set; }
    public Account? Account { get; set; }
}
