namespace GiaPhaWeb.Options;

/// <summary>
/// Cấu hình cho dịch vụ thông báo và tác vụ nhắc lịch giỗ (section "Notifications" trong appsettings.json).
/// </summary>
public class NotificationOptions
{
    public const string SectionName = "Notifications";

    public ReminderOptions Reminder { get; set; } = new();
    public EmailOptions Email { get; set; } = new();
    public TelegramOptions Telegram { get; set; } = new();
}

public class ReminderOptions
{
    /// <summary>Bật/tắt BackgroundService nhắc lịch giỗ.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Giờ chạy trong ngày (0-23), mặc định 7 giờ sáng.</summary>
    public int RunAtHour { get; set; } = 7;

    /// <summary>Phút chạy (0-59), mặc định 0.</summary>
    public int RunAtMinute { get; set; } = 0;

    /// <summary>Các mốc nhắc trước ngày giỗ (tính theo số ngày), mặc định trước 3 ngày và 7 ngày.</summary>
    public List<int> DaysBefore { get; set; } = new() { 3, 7 };

    /// <summary>
    /// Quét ngay một lần khi ứng dụng khởi động (mặc định false).
    /// Dùng để kiểm thử tác vụ mà không phải chờ đến giờ chạy.
    /// </summary>
    public bool RunOnStartup { get; set; }
}

public class EmailOptions
{
    /// <summary>Khi false: không gửi thật mà chỉ ghi nội dung mẫu ra log.</summary>
    public bool Enabled { get; set; }

    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public bool UseStartTls { get; set; } = true;
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromAddress { get; set; } = string.Empty;
    public string FromName { get; set; } = "Gia phả dòng họ";
}

public class TelegramOptions
{
    /// <summary>Khi false: không gọi Telegram Bot API mà chỉ ghi nội dung mẫu ra log.</summary>
    public bool Enabled { get; set; }

    public string BotToken { get; set; } = string.Empty;

    /// <summary>
    /// Danh sách Chat ID nhận thông báo (Chat ID của Admin, thành viên hoặc nhóm gia đình).
    /// </summary>
    public List<string> ChatIds { get; set; } = new();
}
