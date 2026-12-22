using System.Globalization;
using DaftarMan.Models;
namespace DaftarMan.Services;
public static class Persian
{
    public static DateTime Today => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Asia/Tehran")).Date;
    public static string Date(DateTime d) { var p = new PersianCalendar(); return $"{p.GetYear(d):0000}/{p.GetMonth(d):00}/{p.GetDayOfMonth(d):00}"; }
    public static string Time(DateTime d) => Date(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(d, DateTimeKind.Utc), TimeZoneInfo.FindSystemTimeZoneById("Asia/Tehran"))) + " " + TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(d, DateTimeKind.Utc), TimeZoneInfo.FindSystemTimeZoneById("Asia/Tehran")).ToString("HH:mm");
    public static DateTime Parse(string s)
    {
        s = (s ?? "").Trim();
        for (var i = 0; i < 10; i++) s = s.Replace((char)('۰' + i), (char)('0' + i)).Replace((char)('٠' + i), (char)('0' + i));
        var a = s.Split('/');
        if (a.Length != 3 || !int.TryParse(a[0], out var y) || !int.TryParse(a[1], out var m) || !int.TryParse(a[2], out var d) || y < 1300 || y > 1600) throw new FormatException("تاریخ را به شکل ۱۴۰۵/۰۷/۲۱ وارد کنید.");
        return new PersianCalendar().ToDateTime(y, m, d, 0, 0, 0, 0);
    }
    public static string Status(WorkStatus s) => s switch { WorkStatus.Assigned => "ارجاع‌شده", WorkStatus.InProgress => "در حال انجام", WorkStatus.Review => "در انتظار تأیید", _ => "تکمیل‌شده" };
    public static string Action(string s) => s switch { "create" => "ثبت کار", "start" => "شروع", "delegate" => "ارجاع", "submit" => "ثبت نتیجه", "approve" => "تأیید", "return" => "برگشت", "log" => "ثبت زمان", "file" => "پیوست", "import" => "انتقال اطلاعات", "edit" => "ویرایش فعالیت", "restore" => "بازیابی", "trash" => "سطل بازیافت", "catalog" => "ادغام اطلاعات پایه", "cancel" => "لغو فعالیت", _ => s };
}
