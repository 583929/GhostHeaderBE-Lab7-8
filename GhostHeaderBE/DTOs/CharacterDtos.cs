using System.ComponentModel.DataAnnotations;

namespace GameApi.DTOs;

// Request dùng class + thuộc tính (không dùng record có tham số) để các attribute validation có hiệu lực.

/// <summary>GET /api/classes – chỉ số cấp 1 và lượng tăng mỗi cấp.</summary>
public sealed record CharacterClassResponse(
    int Id,
    string Name,
    int BaseHp,
    int BaseAttack,
    int BaseDefense,
    int HpPerLevel,
    int AttackPerLevel,
    int DefensePerLevel);

public sealed class CreateCharacterRequest
{
    [Required(ErrorMessage = "Tên nhân vật là bắt buộc.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Tên nhân vật phải từ 2 đến 50 ký tự.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hãy chọn lớp nhân vật.")]
    public int? ClassId { get; set; }
}

/// <summary>PUT /api/characters/{id}: chỉ đổi tên. Level, Hp… gửi kèm sẽ bị bỏ qua.</summary>
public sealed class RenameCharacterRequest
{
    [Required(ErrorMessage = "Tên nhân vật là bắt buộc.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Tên nhân vật phải từ 2 đến 50 ký tự.")]
    public string Name { get; set; } = string.Empty;
}

/// <summary>
/// Nhân vật trả cho web và Unity. Dùng className (không dùng chữ class vì là từ khóa C#,
/// Unity đọc JSON này bằng JsonUtility).
/// </summary>
public sealed record CharacterResponse(
    int Id,
    string Name,
    int ClassId,
    string ClassName,
    int Level,
    int Hp,
    int Attack,
    int Defense,
    int AccountId);
