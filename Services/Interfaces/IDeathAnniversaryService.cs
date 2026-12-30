using GiaPhaWeb.DTOs;

namespace GiaPhaWeb.Services.Interfaces;

/// <summary>
/// Nghiệp vụ tra cứu ngày giỗ Âm lịch của các thành viên đã mất.
/// Mọi ngày giỗ đều được quy đổi ra Dương lịch thông qua <see cref="Helpers.LunarCalendarHelper"/>.
/// </summary>
public interface IDeathAnniversaryService
{
    /// <summary>
    /// Danh sách ngày giỗ rơi vào khoảng từ <paramref name="fromDate"/> đến hết <paramref name="withinDays"/> ngày sau,
    /// sắp xếp theo ngày Dương lịch gần nhất.
    /// </summary>
    Task<List<DeathAnniversaryOccurrenceDto>> GetUpcomingAsync(
        DateTime fromDate,
        int withinDays = 30,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Ngày giỗ gần nhất sắp tới (kể cả hôm nay) tính từ <paramref name="fromDate"/>; null nếu không có dữ liệu.
    /// </summary>
    Task<DeathAnniversaryOccurrenceDto?> GetNextUpcomingAsync(
        DateTime fromDate,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lịch giỗ theo 12 tháng Âm lịch trong năm Dương lịch <paramref name="solarYear"/>.
    /// </summary>
    Task<DeathAnniversaryYearDto> GetYearCalendarAsync(
        int solarYear,
        DateTime? today = null,
        int upcomingWindowDays = 30,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Các ngày giỗ còn đúng một trong các mốc <paramref name="daysBefore"/> ngày nữa (mặc định 3 và 7 ngày),
    /// dùng cho tác vụ nhắc lịch tự động hằng ngày.
    /// </summary>
    Task<List<DeathAnniversaryOccurrenceDto>> GetRemindersDueAsync(
        DateTime today,
        IEnumerable<int> daysBefore,
        CancellationToken cancellationToken = default);
}
