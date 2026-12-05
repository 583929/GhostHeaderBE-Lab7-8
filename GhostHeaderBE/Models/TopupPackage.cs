namespace GameApi.Models;

/// <summary>Bảng TopupPackages: gói nạp (giá VNĐ, Xu, Xu thưởng, còn bán hay không).</summary>
public sealed class TopupPackage
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int Price { get; set; }
    public int Xu { get; set; }
    public int BonusXu { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<TopupOrder> Orders { get; set; } = new List<TopupOrder>();
}
