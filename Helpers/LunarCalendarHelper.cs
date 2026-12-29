using System.Globalization;

namespace GiaPhaWeb.Helpers;

public static class LunarCalendarHelper
{
    private static readonly ChineseLunisolarCalendar LunarCal = new();

    /// <summary>
    /// Quy đổi ngày giỗ Âm lịch sang ngày Dương lịch trong một năm Dương lịch cụ thể.
    /// </summary>
    public static DateTime? GetSolarDateForAnniversary(int lunarDay, int lunarMonth, bool isLeapMonth, int targetSolarYear)
    {
        if (lunarDay is < 1 or > 30 || lunarMonth is < 1 or > 12)
            return null;

        // Năm âm lịch thường trùng hoặc lùi 1 năm so với năm dương lịch (nếu giỗ rơi vào tháng Chạp)
        int[] candidateLunarYears = { targetSolarYear, targetSolarYear - 1 };

        foreach (int lunarYear in candidateLunarYears)
        {
            if (lunarYear < LunarCal.MinSupportedDateTime.Year || lunarYear > LunarCal.MaxSupportedDateTime.Year)
                continue;

            int leapMonth = LunarCal.GetLeapMonth(lunarYear); // Trả về 0 nếu không nhuận, hoặc tháng nhuận (1..13)
            int actualMonth = lunarMonth;

            // Điều chỉnh chỉ số tháng của ChineseLunisolarCalendar (vì calendar này đánh số tháng 1..13)
            if (leapMonth > 0)
            {
                if (isLeapMonth && leapMonth == lunarMonth + 1)
                {
                    actualMonth = leapMonth;
                }
                else if (lunarMonth >= leapMonth)
                {
                    actualMonth = lunarMonth + 1;
                }
            }

            // Nếu tháng âm lịch năm đó thiếu (chỉ có 29 ngày) mà ngày giỗ là 30 -> tự động lùi về 29
            int maxDaysInMonth = LunarCal.GetDaysInMonth(lunarYear, actualMonth);
            int actualDay = Math.Min(lunarDay, maxDaysInMonth);

            DateTime solarDate = LunarCal.ToDateTime(lunarYear, actualMonth, actualDay, 0, 0, 0, 0);

            if (solarDate.Year == targetSolarYear)
            {
                return solarDate;
            }
        }

        return null;
    }

    /// <summary>
    /// Chuyển đổi một ngày Dương lịch bất kỳ sang chuỗi ngày Âm lịch (VD: "15/07 Âm lịch")
    /// </summary>
    public static (int Day, int Month, int Year, bool IsLeap) ConvertSolarToLunar(DateTime solarDate)
    {
        int lunarYear = LunarCal.GetYear(solarDate);
        int rawMonth = LunarCal.GetMonth(solarDate);
        int lunarDay = LunarCal.GetDayOfMonth(solarDate);
        int leapMonth = LunarCal.GetLeapMonth(lunarYear);

        bool isLeap = false;
        int actualMonth = rawMonth;

        if (leapMonth > 0)
        {
            if (rawMonth == leapMonth)
            {
                isLeap = true;
                actualMonth = rawMonth - 1;
            }
            else if (rawMonth > leapMonth)
            {
                actualMonth = rawMonth - 1;
            }
        }

        return (lunarDay, actualMonth, lunarYear, isLeap);
    }

    /// <summary>
    /// Tính số ngày còn lại từ hôm nay đến ngày giỗ tiếp theo
    /// </summary>
    public static (DateTime NextSolarDate, int DaysRemaining)? GetNextAnniversary(int lunarDay, int lunarMonth, bool isLeapMonth)
    {
        DateTime today = DateTime.Today;
        var thisYearDate = GetSolarDateForAnniversary(lunarDay, lunarMonth, isLeapMonth, today.Year);

        if (thisYearDate.HasValue && thisYearDate.Value >= today)
        {
            return (thisYearDate.Value, (thisYearDate.Value - today).Days);
        }

        var nextYearDate = GetSolarDateForAnniversary(lunarDay, lunarMonth, isLeapMonth, today.Year + 1);
        if (nextYearDate.HasValue)
        {
            return (nextYearDate.Value, (nextYearDate.Value - today).Days);
        }

        return null;
    }
}
