namespace GameApi.Services;

/// <summary>
/// Mọi cột thời gian lưu giờ UTC. Đọc từ MySQL, DateTime không mang múi giờ (Kind = Unspecified) nên
/// JSON thiếu chữ Z và trình duyệt hiểu nhầm thành giờ máy (lệch 7 tiếng). Đánh dấu lại là UTC khi
/// chuyển sang DTO để JSON có dạng "2026-12-04T05:30:00Z".
/// </summary>
public static class Utc
{
    public static DateTime Mark(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);

    public static DateTime? Mark(DateTime? value) =>
        value.HasValue ? (DateTime?)DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : null;
}
