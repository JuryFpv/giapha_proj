using GiaPhaWeb.DTOs;
using GiaPhaWeb.Helpers;
using GiaPhaWeb.Options;
using GiaPhaWeb.Services.Interfaces;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace GiaPhaWeb.Pages;

public class DeathAnniversariesModel : PageModel
{
    /// <summary>Cửa sổ hiển thị "Sắp tới": từ hôm nay đến hết 30 ngày sau.</summary>
    public const int DefaultUpcomingWindowDays = 30;

    public const int MinCalendarYear = 2000;
    public const int MaxCalendarYear = 2100;

    private readonly IDeathAnniversaryService _anniversaryService;
    private readonly NotificationOptions _notificationOptions;

    public DeathAnniversariesModel(
        IDeathAnniversaryService anniversaryService,
        IOptions<NotificationOptions> notificationOptions)
    {
        _anniversaryService = anniversaryService;
        _notificationOptions = notificationOptions.Value;
    }

    public int UpcomingWindowDays => DefaultUpcomingWindowDays;

    public DateTime Today { get; private set; }
    public string TodayWeekday { get; private set; } = string.Empty;
    public string TodayLunarText { get; private set; } = string.Empty;
    public string TodayCanChi { get; private set; } = string.Empty;
    public int CurrentYear { get; private set; }

    public int Year { get; private set; }
    public List<DeathAnniversaryOccurrenceDto> Upcoming { get; private set; } = new();
    public DeathAnniversaryOccurrenceDto? NextUpcoming { get; private set; }
    public DeathAnniversaryYearDto Calendar { get; private set; } = new();

    public bool ReminderEnabled { get; private set; }
    public int ReminderHour { get; private set; }
    public string ReminderDaysText { get; private set; } = string.Empty;
    public bool IsAdmin { get; private set; }
    public bool EmailEnabled { get; private set; }
    public bool TelegramEnabled { get; private set; }

    public string TodaySolarText => $"{TodayWeekday}, {Today:dd/MM/yyyy}";

    public async Task OnGetAsync(int? year)
    {
        Today = DateTime.Today;
        CurrentYear = Today.Year;

        TodayWeekday = LunarCalendarHelper.GetVietnameseWeekday(Today);
        var lunar = LunarCalendarHelper.ConvertSolarToLunar(Today);
        TodayLunarText = $"{lunar.Day}/{lunar.Month}{(lunar.IsLeap ? " nhuận" : string.Empty)}";
        TodayCanChi = LunarCalendarHelper.GetCanChi(lunar.Year);

        Year = year.HasValue && year.Value >= MinCalendarYear && year.Value <= MaxCalendarYear
            ? year.Value
            : CurrentYear;

        var reminder = _notificationOptions.Reminder;
        ReminderEnabled = reminder.Enabled;
        ReminderHour = Math.Clamp(reminder.RunAtHour, 0, 23);
        var daysBefore = reminder.DaysBefore
            .Where(day => day > 0)
            .Distinct()
            .OrderBy(day => day)
            .ToList();
        ReminderDaysText = daysBefore.Count == 0
            ? "không có mốc nhắc"
            : string.Join(" và ", daysBefore) + " ngày";

        IsAdmin = User.Identity?.IsAuthenticated == true && User.IsInRole("Admin");
        EmailEnabled = _notificationOptions.Email.Enabled;
        TelegramEnabled = _notificationOptions.Telegram.Enabled;

        Upcoming = await _anniversaryService.GetUpcomingAsync(Today, UpcomingWindowDays);
        if (Upcoming.Count == 0)
        {
            // Không có ngày giỗ trong 30 ngày tới: gợi ý ngày giỗ gần nhất tiếp theo để người xem tiện theo dõi
            NextUpcoming = await _anniversaryService.GetNextUpcomingAsync(Today);
        }

        Calendar = await _anniversaryService.GetYearCalendarAsync(Year, Today, UpcomingWindowDays);
    }
}
