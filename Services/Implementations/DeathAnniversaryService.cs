using GiaPhaWeb.Data;
using GiaPhaWeb.DTOs;
using GiaPhaWeb.Helpers;
using GiaPhaWeb.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GiaPhaWeb.Services.Implementations;

/// <summary>
/// Đọc danh sách người đã mất có thông tin ngày giỗ Âm lịch và quy đổi ra ngày Dương lịch
/// bằng <see cref="LunarCalendarHelper"/> (ChineseLunisolarCalendar).
/// </summary>
public class DeathAnniversaryService : IDeathAnniversaryService
{
    private readonly ApplicationDbContext _context;

    public DeathAnniversaryService(ApplicationDbContext context)
    {
        _context = context;
    }

    private sealed class DeceasedRow
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public int Generation { get; set; }
        public int LunarDay { get; set; }
        public int LunarMonth { get; set; }
        public bool IsLeapMonth { get; set; }
        public string? BurialPlace { get; set; }
    }

    private async Task<List<DeceasedRow>> LoadDeceasedAsync(CancellationToken cancellationToken)
    {
        // Chỉ lấy người đã mất có đủ ngày + tháng giỗ Âm lịch; không lấy các trường nhạy cảm.
        var raw = await _context.Persons.AsNoTracking()
            .Where(p => !p.IsAlive
                        && p.DeathDateLunarDay != null
                        && p.DeathDateLunarMonth != null)
            .OrderBy(p => p.Generation)
            .ThenBy(p => p.FullName)
            .Select(p => new
            {
                p.Id,
                p.FullName,
                p.Generation,
                LunarDay = p.DeathDateLunarDay!.Value,
                LunarMonth = p.DeathDateLunarMonth!.Value,
                p.IsLeapMonth,
                p.BurialPlace
            })
            .ToListAsync(cancellationToken);

        return raw.Select(p => new DeceasedRow
        {
            Id = p.Id,
            FullName = p.FullName,
            Generation = p.Generation,
            LunarDay = p.LunarDay,
            LunarMonth = p.LunarMonth,
            IsLeapMonth = p.IsLeapMonth,
            BurialPlace = p.BurialPlace
        }).ToList();
    }

    private static DeathAnniversaryOccurrenceDto BuildOccurrence(
        DeceasedRow person,
        DateTime solarDate,
        DateTime referenceDate,
        int upcomingWindowDays)
    {
        DateTime date = solarDate.Date;
        int daysRemaining = (date - referenceDate.Date).Days;
        int lunarYear = LunarCalendarHelper.GetLunarYear(date);
        string lunarYearName = LunarCalendarHelper.GetCanChi(lunarYear);

        string? leapNote = null;
        if (person.IsLeapMonth
            && person.LunarDay is >= 1 and <= 30
            && !LunarCalendarHelper.IsLeapMonthOccurrence(person.LunarMonth, date))
        {
            leapNote = $"Năm {lunarYearName} ({lunarYear}) không có tháng {person.LunarMonth} nhuận nên ngày giỗ được tính vào tháng {person.LunarMonth} thường.";
        }

        return new DeathAnniversaryOccurrenceDto
        {
            PersonId = person.Id,
            FullName = person.FullName,
            Generation = person.Generation,
            LunarDay = person.LunarDay,
            LunarMonth = person.LunarMonth,
            IsLeapMonth = person.IsLeapMonth,
            LunarDateText = LunarCalendarHelper.GetLunarDateText(person.LunarDay, person.LunarMonth, person.IsLeapMonth),
            SolarDate = date,
            LunarYear = lunarYear,
            LunarYearName = lunarYearName,
            WeekdayName = LunarCalendarHelper.GetVietnameseWeekday(date),
            DaysRemaining = daysRemaining,
            IsUpcoming = daysRemaining >= 0 && daysRemaining <= upcomingWindowDays,
            BurialPlace = person.BurialPlace,
            LeapMonthNote = leapNote
        };
    }

    public async Task<List<DeathAnniversaryOccurrenceDto>> GetUpcomingAsync(
        DateTime fromDate,
        int withinDays = 30,
        CancellationToken cancellationToken = default)
    {
        DateTime today = fromDate.Date;
        if (withinDays < 0)
            return new List<DeathAnniversaryOccurrenceDto>();

        var people = await LoadDeceasedAsync(cancellationToken);
        var result = new List<DeathAnniversaryOccurrenceDto>();

        foreach (var person in people)
        {
            var next = LunarCalendarHelper.GetNextAnniversary(
                person.LunarDay, person.LunarMonth, person.IsLeapMonth, today);

            if (next.HasValue && next.Value.DaysRemaining <= withinDays)
            {
                result.Add(BuildOccurrence(person, next.Value.NextSolarDate, today, withinDays));
            }
        }

        return result
            .OrderBy(x => x.SolarDate)
            .ThenBy(x => x.Generation)
            .ThenBy(x => x.FullName, StringComparer.CurrentCulture)
            .ToList();
    }

    public async Task<DeathAnniversaryOccurrenceDto?> GetNextUpcomingAsync(
        DateTime fromDate,
        CancellationToken cancellationToken = default)
    {
        DateTime today = fromDate.Date;
        var people = await LoadDeceasedAsync(cancellationToken);

        DeathAnniversaryOccurrenceDto? best = null;
        foreach (var person in people)
        {
            var next = LunarCalendarHelper.GetNextAnniversary(
                person.LunarDay, person.LunarMonth, person.IsLeapMonth, today);

            if (!next.HasValue)
                continue;

            var occurrence = BuildOccurrence(person, next.Value.NextSolarDate, today, 30);
            if (best == null
                || occurrence.SolarDate < best.SolarDate
                || (occurrence.SolarDate == best.SolarDate
                    && string.Compare(occurrence.FullName, best.FullName, StringComparison.CurrentCulture) < 0))
            {
                best = occurrence;
            }
        }

        return best;
    }

    public async Task<DeathAnniversaryYearDto> GetYearCalendarAsync(
        int solarYear,
        DateTime? today = null,
        int upcomingWindowDays = 30,
        CancellationToken cancellationToken = default)
    {
        DateTime reference = (today ?? DateTime.Today).Date;
        var people = await LoadDeceasedAsync(cancellationToken);

        var lunarReference = LunarCalendarHelper.ConvertSolarToLunar(reference);
        var months = Enumerable.Range(1, 12)
            .Select(month => new DeathAnniversaryMonthDto
            {
                LunarMonth = month,
                MonthName = LunarCalendarHelper.GetLunarMonthName(month),
                IsCurrentMonth = solarYear == reference.Year && month == lunarReference.Month
            })
            .ToList();

        foreach (var person in people)
        {
            // Năm Âm lịch ngắn hơn năm Dương lịch nên một ngày giỗ có thể rơi 2 lần vào cùng một năm Dương lịch
            // (ví dụ tháng 11/12 Âm lịch rơi vào đầu và cuối năm Dương lịch) -> lấy đủ mọi lần giỗ.
            var solarDates = LunarCalendarHelper.GetSolarDatesInSolarYear(
                person.LunarDay, person.LunarMonth, person.IsLeapMonth, solarYear);

            foreach (var solarDate in solarDates)
            {
                var occurrence = BuildOccurrence(person, solarDate, reference, upcomingWindowDays);
                months[person.LunarMonth - 1].Items.Add(occurrence);
            }
        }

        foreach (var month in months)
        {
            month.Items = month.Items
                .OrderBy(x => x.SolarDate)
                .ThenBy(x => x.Generation)
                .ThenBy(x => x.FullName, StringComparer.CurrentCulture)
                .ToList();
        }

        return new DeathAnniversaryYearDto
        {
            Year = solarYear,
            TotalAnniversaries = months.Sum(m => m.Items.Count),
            Months = months
        };
    }

    public async Task<List<DeathAnniversaryOccurrenceDto>> GetRemindersDueAsync(
        DateTime today,
        IEnumerable<int> daysBefore,
        CancellationToken cancellationToken = default)
    {
        DateTime reference = today.Date;
        var offsets = (daysBefore ?? Enumerable.Empty<int>())
            .Where(d => d > 0)
            .ToHashSet();

        if (offsets.Count == 0)
            return new List<DeathAnniversaryOccurrenceDto>();

        var people = await LoadDeceasedAsync(cancellationToken);
        var result = new List<DeathAnniversaryOccurrenceDto>();

        foreach (var person in people)
        {
            var next = LunarCalendarHelper.GetNextAnniversary(
                person.LunarDay, person.LunarMonth, person.IsLeapMonth, reference);

            if (next.HasValue && offsets.Contains(next.Value.DaysRemaining))
            {
                result.Add(BuildOccurrence(person, next.Value.NextSolarDate, reference, 30));
            }
        }

        return result
            .OrderBy(x => x.DaysRemaining)
            .ThenBy(x => x.SolarDate)
            .ThenBy(x => x.FullName, StringComparer.CurrentCulture)
            .ToList();
    }
}
