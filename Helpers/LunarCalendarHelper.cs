using System.Globalization;

namespace GiaPhaWeb.Helpers;

/// <summary>
/// Tiện ích tính ngày giỗ Âm lịch bằng <see cref="ChineseLunisolarCalendar"/>.
/// Hỗ trợ năm nhuận (tháng nhuận), tháng thiếu (29 ngày) và quy đổi hai chiều Dương lịch &lt;-&gt; Âm lịch.
/// </summary>
public static class LunarCalendarHelper
{
    private static readonly ChineseLunisolarCalendar LunarCal = new();

    private static readonly string[] LunarMonthNames =
    {
        string.Empty,
        "Tháng Giêng", "Tháng Hai", "Tháng Ba", "Tháng Tư", "Tháng Năm", "Tháng Sáu",
        "Tháng Bảy", "Tháng Tám", "Tháng Chín", "Tháng Mười", "Tháng Mười Một", "Tháng Chạp"
    };

    private static readonly string[] WeekdayNames =
    {
        "Chủ nhật", "Thứ Hai", "Thứ Ba", "Thứ Tư", "Thứ Năm", "Thứ Sáu", "Thứ Bảy"
    };

    private static readonly string[] CanNames =
    {
        "Giáp", "Ất", "Bính", "Đinh", "Mậu", "Kỷ", "Canh", "Tân", "Nhâm", "Quý"
    };

    private static readonly string[] ChiNames =
    {
        "Tý", "Sửu", "Dần", "Mão", "Thìn", "Tỵ", "Ngọ", "Mùi", "Thân", "Dậu", "Tuất", "Hợi"
    };

    private static bool IsValidLunarDate(int lunarDay, int lunarMonth)
        => lunarDay is >= 1 and <= 30 && lunarMonth is >= 1 and <= 12;

    private static bool IsSupportedLunarYear(int lunarYear)
        => lunarYear >= LunarCal.MinSupportedDateTime.Year
           && lunarYear <= LunarCal.MaxSupportedDateTime.Year - 1;

    /// <summary>
    /// Quy đổi một ngày Âm lịch (ngày, tháng, cờ tháng nhuận) thuộc đúng một <paramref name="lunarYear"/> ra Dương lịch.
    /// <para>
    /// - Tháng nhuận: nếu năm đó có đúng tháng nhuận trùng với tháng giỗ thì tính vào tháng nhuận;
    ///   ngược lại tính vào tháng thường cùng số.
    /// </para>
    /// <para>- Tháng thiếu (29 ngày) mà ngày giỗ là 30 thì tự động lùi về ngày 29.</para>
    /// </summary>
    public static DateTime? GetSolarDateForLunarYear(int lunarDay, int lunarMonth, bool isLeapMonth, int lunarYear)
    {
        if (!IsValidLunarDate(lunarDay, lunarMonth) || !IsSupportedLunarYear(lunarYear))
            return null;

        // Chỉ số tháng trong ChineseLunisolarCalendar: 0 nếu năm không nhuận, ngược lại là tháng nhuận (1..13)
        int leapMonthIndex = LunarCal.GetLeapMonth(lunarYear);
        int actualMonth = lunarMonth;

        if (leapMonthIndex > 0)
        {
            if (isLeapMonth && leapMonthIndex == lunarMonth + 1)
            {
                // Đúng tháng nhuận của năm nay
                actualMonth = leapMonthIndex;
            }
            else if (lunarMonth >= leapMonthIndex)
            {
                // Các tháng sau tháng nhuận bị lệch chỉ số +1 trong lịch
                actualMonth = lunarMonth + 1;
            }
        }

        if (actualMonth < 1 || actualMonth > LunarCal.GetMonthsInYear(lunarYear))
            return null;

        // Tháng thiếu chỉ có 29 ngày: ngày giỗ 30 tự động lùi về ngày 29
        int actualDay = Math.Min(lunarDay, LunarCal.GetDaysInMonth(lunarYear, actualMonth));

        try
        {
            return LunarCal.ToDateTime(lunarYear, actualMonth, actualDay, 0, 0, 0, 0);
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    /// <summary>
    /// Ngày Dương lịch của ngày giỗ trong năm Dương lịch <paramref name="targetSolarYear"/>.
    /// Ưu tiên lần giỗ thuộc năm Âm lịch trùng với năm Dương lịch đang xét; nếu lần giỗ đó rơi sang
    /// năm Dương lịch kế tiếp (tháng Chạp) thì lấy lần giỗ thuộc năm Âm lịch liền trước.
    /// </summary>
    /// <remarks>
    /// Do năm Âm lịch ngắn hơn năm Dương lịch (~354 ngày), một ngày giỗ Âm lịch có thể xuất hiện
    /// hai lần trong cùng một năm Dương lịch (ví dụ tháng 11/12 rơi vào đầu và cuối năm).
    /// Muốn lấy đầy đủ mọi lần giỗ trong năm Dương lịch, dùng <see cref="GetSolarDatesInSolarYear"/>.
    /// </remarks>
    public static DateTime? GetSolarDateForAnniversary(int lunarDay, int lunarMonth, bool isLeapMonth, int targetSolarYear)
    {
        if (!IsValidLunarDate(lunarDay, lunarMonth))
            return null;

        int[] candidateLunarYears = { targetSolarYear, targetSolarYear - 1 };

        foreach (int lunarYear in candidateLunarYears)
        {
            var solarDate = GetSolarDateForLunarYear(lunarDay, lunarMonth, isLeapMonth, lunarYear);
            if (solarDate.HasValue && solarDate.Value.Year == targetSolarYear)
                return solarDate;
        }

        return null;
    }

    /// <summary>
    /// Tất cả các lần giỗ Âm lịch rơi vào năm Dương lịch <paramref name="solarYear"/> (0, 1 hoặc 2 lần),
    /// sắp xếp theo ngày tăng dần.
    /// </summary>
    public static List<DateTime> GetSolarDatesInSolarYear(int lunarDay, int lunarMonth, bool isLeapMonth, int solarYear)
    {
        var results = new List<DateTime>();
        if (!IsValidLunarDate(lunarDay, lunarMonth))
            return results;

        for (int lunarYear = solarYear - 1; lunarYear <= solarYear + 1; lunarYear++)
        {
            var solarDate = GetSolarDateForLunarYear(lunarDay, lunarMonth, isLeapMonth, lunarYear);
            if (solarDate.HasValue && solarDate.Value.Year == solarYear)
                results.Add(solarDate.Value);
        }

        results.Sort();
        return results;
    }

    /// <summary>
    /// Chuyển đổi một ngày Dương lịch bất kỳ sang ngày Âm lịch tương ứng (tháng trả về từ 1 đến 12).
    /// </summary>
    public static (int Day, int Month, int Year, bool IsLeap) ConvertSolarToLunar(DateTime solarDate)
    {
        int lunarYear = LunarCal.GetYear(solarDate);
        int rawMonth = LunarCal.GetMonth(solarDate);
        int lunarDay = LunarCal.GetDayOfMonth(solarDate);
        int leapMonthIndex = LunarCal.GetLeapMonth(lunarYear);

        bool isLeap = false;
        int actualMonth = rawMonth;

        if (leapMonthIndex > 0)
        {
            if (rawMonth == leapMonthIndex)
            {
                isLeap = true;
                actualMonth = rawMonth - 1;
            }
            else if (rawMonth > leapMonthIndex)
            {
                actualMonth = rawMonth - 1;
            }
        }

        return (lunarDay, actualMonth, lunarYear, isLeap);
    }

    /// <summary>
    /// Năm Âm lịch của một ngày Dương lịch (trước Tết Nguyên đán vẫn thuộc năm Âm lịch liền trước).
    /// </summary>
    public static int GetLunarYear(DateTime solarDate) => LunarCal.GetYear(solarDate);

    /// <summary>
    /// Tính ngày giỗ sắp tới gần nhất kể từ ngày <paramref name="fromDate"/> (mặc định hôm nay).
    /// Nếu hôm nay đúng là ngày giỗ thì trả về hôm nay với số ngày còn lại = 0.
    /// Cách tính dựa trên năm Âm lịch nên không bỏ sót lần giỗ rơi vào đầu năm Dương lịch.
    /// </summary>
    public static (DateTime NextSolarDate, int DaysRemaining)? GetNextAnniversary(
        int lunarDay,
        int lunarMonth,
        bool isLeapMonth,
        DateTime? fromDate = null)
    {
        DateTime today = (fromDate ?? DateTime.Today).Date;
        if (!IsValidLunarDate(lunarDay, lunarMonth))
            return null;

        int startLunarYear = LunarCal.GetYear(today);

        // Một ngày giỗ Âm lịch lặp lại mỗi năm Âm lịch (~354 ngày), nên chỉ cần thử năm Âm lịch hiện tại và 2 năm kế tiếp
        for (int offset = 0; offset <= 2; offset++)
        {
            var solarDate = GetSolarDateForLunarYear(lunarDay, lunarMonth, isLeapMonth, startLunarYear + offset);
            if (solarDate.HasValue && solarDate.Value >= today)
                return (solarDate.Value, (solarDate.Value - today).Days);
        }

        return null;
    }

    /// <summary>
    /// Kiểm tra năm Âm lịch có tháng nhuận trùng với tháng Âm lịch đang xét hay không.
    /// </summary>
    public static bool HasLeapMonth(int lunarYear, int lunarMonth)
    {
        if (lunarMonth is < 1 or > 12 || !IsSupportedLunarYear(lunarYear))
            return false;

        int leapMonthIndex = LunarCal.GetLeapMonth(lunarYear);
        // GetLeapMonth trả về chỉ số tháng nhuận (1..13); tháng nhuận của tháng M có chỉ số M + 1
        return leapMonthIndex > 0 && leapMonthIndex == lunarMonth + 1;
    }

    /// <summary>
    /// Cho biết ngày Dương lịch đã quy đổi có rơi đúng vào tháng nhuận trùng với tháng giỗ hay không.
    /// </summary>
    public static bool IsLeapMonthOccurrence(int lunarMonth, DateTime solarDate)
        => HasLeapMonth(GetLunarYear(solarDate), lunarMonth);

    /// <summary>
    /// Nhãn ngắn ngày Âm lịch để hiển thị (VD: "25/7" hoặc "15/6 nhuận").
    /// </summary>
    public static string GetLunarDateText(int lunarDay, int lunarMonth, bool isLeapMonth)
        => $"{lunarDay}/{lunarMonth}" + (isLeapMonth ? " nhuận" : string.Empty);

    /// <summary>
    /// Tên tháng Âm lịch theo cách gọi truyền thống (Tháng Giêng ... Tháng Chạp).
    /// </summary>
    public static string GetLunarMonthName(int lunarMonth)
        => lunarMonth is >= 1 and <= 12 ? LunarMonthNames[lunarMonth] : $"Tháng {lunarMonth}";

    /// <summary>
    /// Tên thứ trong tuần bằng tiếng Việt (Thứ Hai ... Chủ nhật).
    /// </summary>
    public static string GetVietnameseWeekday(DateTime date)
        => WeekdayNames[(int)date.DayOfWeek];

    /// <summary>
    /// Tên Can Chi của năm Âm lịch (VD: 2026 -&gt; "Bính Ngọ").
    /// </summary>
    public static string GetCanChi(int lunarYear)
    {
        int canIndex = (lunarYear - 4) % 10;
        int chiIndex = (lunarYear - 4) % 12;
        if (canIndex < 0) canIndex += 10;
        if (chiIndex < 0) chiIndex += 12;
        return $"{CanNames[canIndex]} {ChiNames[chiIndex]}";
    }
}
