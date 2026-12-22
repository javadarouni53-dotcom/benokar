using DaftarMan.Data;
using DaftarMan.Models;
using Microsoft.EntityFrameworkCore;
namespace DaftarMan.Services;
public class Workflow(AppDb db)
{
    public IQueryable<WorkItem> Visible(string uid, bool admin) => db.WorkItems.Where(w =>
        w.IsPrivate ? w.OwnerId == uid : admin || db.ActivityDetails.Any(d => d.WorkItemId == w.Id && d.Json.Contains("\"type\":\"event\"")) || w.OwnerId == uid || w.AssigneeId == uid || w.HolderId == uid ||
        db.Referrals.Any(r => r.WorkItemId == w.Id && (r.FromId == uid || r.ToId == uid)) ||
        db.WorkItems.Any(p => p.Id == w.ParentId && (p.OwnerId == uid || p.AssigneeId == uid || p.HolderId == uid ||
            !p.IsPrivate && db.ActivityDetails.Any(d => d.WorkItemId == p.Id && d.Json.Contains("\"type\":\"event\"")))));

    public async Task Act(WorkItem w, string uid, string action, string note, string? target, int minutes, int? quality)
    {
        if (w.HolderId != uid || w.Status == WorkStatus.Completed) throw new InvalidOperationException("این کار اکنون نزد شما نیست.");
        var next = uid; var kind = "اجرا";
        switch (action) {
            case "start":
                if (w.Status != WorkStatus.Assigned) throw new InvalidOperationException("کار قبلاً شروع شده است.");
                w.Status = WorkStatus.InProgress; break;
            case "delegate":
                if (w.IsPrivate || w.Status == WorkStatus.Review || string.IsNullOrEmpty(target) || target == uid) throw new InvalidOperationException("ارجاع مجاز نیست.");
                if (!await db.Users.AnyAsync(p => p.Id == target && p.ManagerId == uid)) throw new InvalidOperationException("فقط به همکار زیرمجموعهٔ خود ارجاع دهید.");
                if (target == w.OwnerId || await db.Referrals.AnyAsync(r => r.WorkItemId == w.Id && r.Pending && r.FromId == target)) throw new InvalidOperationException("ارجاع نباید در زنجیرهٔ کار چرخه ایجاد کند.");
                db.Referrals.Add(new Referral { WorkItemId = w.Id, FromId = uid, ToId = target });
                w.AssigneeId = target; next = target; w.Status = WorkStatus.Assigned; break;
            case "submit":
                if (w.Status == WorkStatus.Review || string.IsNullOrWhiteSpace(note)) throw new InvalidOperationException("نتیجهٔ کار را بنویسید.");
                var parent = await db.Referrals.Where(r => r.WorkItemId == w.Id && r.Pending && r.ToId == uid).OrderByDescending(r => r.Id).FirstOrDefaultAsync();
                if (parent == null) w.Status = WorkStatus.Completed;
                else { next = parent.FromId; w.Status = WorkStatus.Review; kind = "بررسی"; } break;
            case "approve":
                if (w.Status != WorkStatus.Review) throw new InvalidOperationException("کار در انتظار تأیید نیست.");
                var incoming = await db.Referrals.Where(r => r.WorkItemId == w.Id && r.Pending && r.FromId == uid).OrderByDescending(r => r.Id).FirstAsync();
                incoming.Pending = false;
                var upstream = await db.Referrals.Where(r => r.WorkItemId == w.Id && r.Pending && r.ToId == uid).OrderByDescending(r => r.Id).FirstOrDefaultAsync();
                if (upstream == null) { w.Status = WorkStatus.Completed; w.Quality = quality; }
                else { next = upstream.FromId; kind = "بررسی"; } break;
            case "return":
                if (w.Status != WorkStatus.Review || string.IsNullOrWhiteSpace(note)) throw new InvalidOperationException("علت برگشت را بنویسید.");
                var child = await db.Referrals.Where(r => r.WorkItemId == w.Id && r.Pending && r.FromId == uid).OrderByDescending(r => r.Id).FirstAsync();
                next = child.ToId; w.AssigneeId = next; w.Status = WorkStatus.Assigned; break;
            case "log":
                if (minutes < 1 || minutes > 1440) throw new InvalidOperationException("زمان باید بین ۱ تا ۱۴۴۰ دقیقه باشد."); break;
            default: throw new InvalidOperationException("عملیات نامعتبر است.");
        }
        if (action != "log" && action != "start") {
            foreach (var stage in w.Stages.Where(s => s.EndedAt == null)) stage.EndedAt = DateTime.UtcNow;
            if (w.Status != WorkStatus.Completed) w.Stages.Add(new WorkStage { PersonId = next, Kind = kind });
        }
        w.HolderId = next; w.Version++;
        w.Events.Add(new WorkEvent { ActorId = uid, Action = action, Note = note, Minutes = action == "log" ? minutes : 0 });
        await db.SaveChangesAsync();
    }
}
