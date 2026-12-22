using System.Globalization;
namespace DaftarMan.Services;
public static class OfficeCalendar
{
    public static readonly string[] Months = ["فروردین","اردیبهشت","خرداد","تیر","مرداد","شهریور","مهر","آبان","آذر","دی","بهمن","اسفند"];
    public static readonly string[] LunarMonths = ["محرم","صفر","ربیع‌الاول","ربیع‌الثانی","جمادی‌الاول","جمادی‌الثانی","رجب","شعبان","رمضان","شوال","ذی‌القعده","ذی‌الحجه"];
    public static string Digits(object value) => string.Concat(Convert.ToString(value, CultureInfo.InvariantCulture)!.Select(c => c is >= '0' and <= '9' ? (char)('۰' + c - '0') : c));
    // Iranian lunar month starts for 1405, checked against the published three-calendar year sheet.
    private static readonly DateTime[] LunarStarts = [new(2026,3,21),new(2026,4,19),new(2026,5,18),new(2026,6,16),new(2026,7,16),new(2026,8,14),new(2026,9,13),new(2026,10,12),new(2026,11,11),new(2026,12,11),new(2027,1,10),new(2027,2,8),new(2027,3,10),new(2027,4,9)];
    public static string Lunar(DateTime date)
    {
        if (date >= LunarStarts[0] && date < LunarStarts[^1]) {
            var i = Array.FindLastIndex(LunarStarts, x => x <= date.Date);
            return Digits((date.Date-LunarStarts[i]).Days+1) + " " + LunarMonths[(i+9)%12];
        }
        var h = new HijriCalendar();
        return Digits(h.GetDayOfMonth(date)) + " " + LunarMonths[h.GetMonth(date)-1] + " ≈";
    }
    public static string Holiday(DateTime date)
    {
        var p = new PersianCalendar(); var m=p.GetMonth(date); var d=p.GetDayOfMonth(date);
        var fixedName = (m,d) switch { (1,1) or (1,2) or (1,3) or (1,4) => "نوروز", (1,12)=>"روز جمهوری اسلامی", (1,13)=>"روز طبیعت", (3,14)=>"رحلت امام خمینی", (3,15)=>"قیام ۱۵ خرداد", (11,22)=>"پیروزی انقلاب اسلامی", (12,29)=>"ملی شدن صنعت نفت", _=>"" };
        var lunar = p.GetYear(date)==1405 ? (m,d) switch { (1,1)=>"عید فطر", (1,2)=>"تعطیل عید فطر", (1,25)=>"شهادت امام صادق", (3,6)=>"عید قربان", (3,14)=>"عید غدیر", (4,3)=>"تاسوعا", (4,4)=>"عاشورا", (5,13)=>"اربعین", (5,21)=>"رحلت پیامبر و شهادت امام حسن", (5,22)=>"شهادت امام رضا", (5,30)=>"شهادت امام حسن عسکری", (6,8)=>"میلاد پیامبر و امام صادق", (8,22)=>"شهادت حضرت فاطمه", (10,2)=>"میلاد امام علی", (10,16)=>"مبعث پیامبر", (11,4)=>"نیمه شعبان", (12,9)=>"شهادت امام علی", (12,19)=>"عید فطر", (12,20)=>"تعطیل عید فطر", _=>"" } : "";
        return string.Join(" · ",new[]{fixedName,lunar,date.DayOfWeek==DayOfWeek.Friday?"جمعه":""}.Where(x=>x!=""));
    }
}
