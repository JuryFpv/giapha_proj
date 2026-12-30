namespace GiaPhaWeb.DTOs;

/// <summary>
/// Một ngày giỗ Âm lịch đã được quy đổi sang ngày Dương lịch của năm đang xét.
/// Chỉ chứa dữ liệu của người đã mất (họ tên, đời, ngày giỗ, nơi an nghỉ) - không có thông tin nhạy cảm.
/// </summary>
public class DeathAnniversaryOccurrenceDto
{
    public int PersonId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public int Generation { get; set; }

    public int LunarDay { get; set; }
    public int LunarMonth { get; set; }
    public bool IsLeapMonth { get; set; }

    /// <summary>Nhãn ngắn ngày Âm lịch, ví dụ "25/7" hoặc "15/6 nhuận".</summary>
    public string LunarDateText { get; set; } = string.Empty;

    /// <summary>Ngày Dương lịch tương ứng của ngày giỗ trong năm đang xét.</summary>
    public DateTime SolarDate { get; set; }

    /// <summary>Năm Âm lịch chứa ngày giỗ này (VD: 2026).</summary>
    public int LunarYear { get; set; }

    /// <summary>Tên Can Chi của năm Âm lịch chứa ngày giỗ (VD: "Bính Ngọ").</summary>
    public string LunarYearName { get; set; } = string.Empty;

    /// <summary>Tên thứ trong tuần tiếng Việt của <see cref="SolarDate"/>.</summary>
    public string WeekdayName { get; set; } = string.Empty;

    /// <summary>Số ngày còn lại tính từ ngày tham chiếu (âm nếu ngày giỗ đã qua).</summary>
    public int DaysRemaining { get; set; }

    /// <summary>True nếu ngày giỗ nằm trong cửa sổ nhắc tới (mặc định 30 ngày tới).</summary>
    public bool IsUpcoming { get; set; }

    public string? BurialPlace { get; set; }

    /// <summary>Ghi chú khi giỗ tháng nhuận được tính vào tháng thường (năm không có tháng nhuận đó).</summary>
    public string? LeapMonthNote { get; set; }

    public bool IsToday => DaysRemaining == 0;

    public string CountdownText => DaysRemaining switch
    {
        0 => "Hôm nay",
        1 => "Ngày mai",
        > 1 => $"Còn {DaysRemaining} ngày",
        _ => $"Đã qua {-DaysRemaining} ngày"
    };
}

/// <summary>Lịch giỗ của một tháng Âm lịch trong năm Dương lịch đang xem.</summary>
public class DeathAnniversaryMonthDto
{
    public int LunarMonth { get; set; }
    public string MonthName { get; set; } = string.Empty;
    public bool IsCurrentMonth { get; set; }
    public List<DeathAnniversaryOccurrenceDto> Items { get; set; } = new();
}

/// <summary>Lịch giỗ theo 12 tháng Âm lịch của một năm Dương lịch.</summary>
public class DeathAnniversaryYearDto
{
    public int Year { get; set; }
    public int TotalAnniversaries { get; set; }
    public List<DeathAnniversaryMonthDto> Months { get; set; } = new();
}
