using DaftarMan.Data;
using DaftarMan.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace DaftarMan.Services;

public record LabPerson(string Id, string Username, string Name, string Role, string? ManagerId);
public record LabStep(string Role, string Instruction, bool Done);
public record LabPage(List<LabStep> Steps, WorkItem Work, List<WorkItem> Samples);
public class AcceptanceLab(AppDb db, UserManager<Person> users, AcceptanceLabMode mode, UnifiedOffice office)
{
    public static readonly LabPerson[] People = [
        new("lab-owner", "lab.owner", "مدیر اصلی آزمایشی", "Admin", null),
        new("lab-manager", "lab.manager", "مدیر واحد آزمایشی", "Manager", "lab-owner"),
        new("lab-expert", "lab.expert", "کارشناس اول آزمایشی", "Employee", "lab-manager"),
        new("lab-other", "lab.other", "کارشناس دوم آزمایشی", "Employee", "lab-manager")
    ];
    private void Guard() { if (!mode.Enabled) throw new InvalidOperationException("محیط آزمایش فعال نیست."); }
    public async Task Initialize()
    {
        Guard();
        foreach (var p in People) {
            if (await users.FindByIdAsync(p.Id) != null) continue;
            var user = new Person { Id=p.Id, UserName=p.Username, DisplayName=p.Name, Department="واحد آزمایشی", ManagerId=p.ManagerId };
            var result=await users.CreateAsync(user); // Only local lab switching can sign in these passwordless accounts.
            if (!result.Succeeded) throw new InvalidOperationException(string.Join(" / ",result.Errors.Select(x=>x.Description)));
            var role=await users.AddToRoleAsync(user,p.Role);
            if (!role.Succeeded) throw new InvalidOperationException("نقش آزمایشی ساخته نشد.");
        }
        if (!await db.ActivityDetails.AnyAsync(x=>x.SourceKey=="lab:chain")) await Seed();
    }
    async Task Seed()
    {
        var chain=new WorkItem { Title="آزمایش پذیرش: بررسی پروندهٔ نمونه", Description="این پرونده کاملاً ساختگی است. مدیر واحد آن را به کارشناس اول ارجاع دهد؛ کارشناس نتیجه را ثبت کند؛ مدیر یک‌بار برای اصلاح برگرداند و سپس تأیید کند؛ مدیر اصلی تأیید نهایی کند.", OwnerId="lab-owner", AssigneeId="lab-manager", HolderId="lab-manager", DueDate=Persian.Today.AddDays(3), Priority=2 };
        chain.Events.Add(new WorkEvent { ActorId="lab-owner",Action="create",Note="ارجاع اولیه برای سناریوی آزمایش" });
        chain.Stages.Add(new WorkStage { PersonId="lab-manager" });
        var secret=new WorkItem { Title="آزمایش محرمانگی: یادداشت شخصی مدیر", Description="این یادداشت ساختگی فقط باید برای مدیر اصلی دیده شود.", OwnerId="lab-owner", AssigneeId="lab-owner", HolderId="lab-owner", IsPrivate=true, DueDate=Persian.Today.AddDays(2) };
        var late=new WorkItem { Title="آزمایش گزارش: کار عقب‌افتادهٔ نمونه", OwnerId="lab-manager", AssigneeId="lab-other", HolderId="lab-other", DueDate=Persian.Today.AddDays(-2), Priority=3 };
        late.Stages.Add(new WorkStage { PersonId="lab-other" });
        db.WorkItems.AddRange(chain,secret,late); await db.SaveChangesAsync();
        db.Referrals.AddRange(new Referral { WorkItemId=chain.Id, FromId="lab-owner",ToId="lab-manager" },new Referral { WorkItemId=late.Id,FromId="lab-manager",ToId="lab-other" });
        foreach(var (work,key) in new[]{(chain,"chain"),(secret,"private"),(late,"late")}) db.ActivityDetails.Add(new ActivityDetail { WorkItemId=work.Id,SourceKey="lab:"+key,Json=new System.Text.Json.Nodes.JsonObject { ["type"]="task",["date"]=work.DueDate.ToString("yyyy-MM-dd"),["status"]="active",["priority"]=work.Priority==3?"urgent":"normal",["topicIds"]=new System.Text.Json.Nodes.JsonArray("general") }.ToJsonString() });
        await db.SaveChangesAsync(); await office.Migrate();
    }
    public async Task ResetSamples()
    {
        Guard();
        await using var transaction=await db.Database.BeginTransactionAsync();
        var details=await db.ActivityDetails.Where(x=>x.SourceKey.StartsWith("lab:")).ToListAsync();
        var ids=details.Select(x=>x.WorkItemId).ToList();
        // Preserve user-created lab activities, including any children of a sample.
        foreach(var child in await db.WorkItems.Where(x=>x.ParentId!=null && ids.Contains(x.ParentId.Value)).ToListAsync()) { child.ParentId=null;child.Version++; }
        db.Referrals.RemoveRange(await db.Referrals.Where(x=>ids.Contains(x.WorkItemId)).ToListAsync());
        db.ActivityDetails.RemoveRange(details);
        db.WorkItems.RemoveRange(await db.WorkItems.Where(x=>ids.Contains(x.Id)).ToListAsync());
        await db.SaveChangesAsync(); await transaction.CommitAsync();
        // Seed outside the transaction: UnifiedOffice owns its own migration transaction.
        await Seed();
    }
    public async Task<LabPage> Page()
    {
        Guard();
        var id=await db.ActivityDetails.Where(x=>x.SourceKey=="lab:chain").Select(x=>x.WorkItemId).SingleAsync();
        var work=await db.WorkItems.Include(x=>x.Events).SingleAsync(x=>x.Id==id);
        var events=work.Events;
        var samples=await db.WorkItems.Where(x=>db.ActivityDetails.Any(d=>d.WorkItemId==x.Id&&d.SourceKey.StartsWith("lab:"))).ToListAsync();
        return new LabPage([
            new("مدیر واحد","کار نمونه را باز کنید و به کارشناس اول ارجاع دهید.",events.Any(x=>x.Action=="delegate")),
            new("کارشناس اول","نتیجه‌ای بنویسید و برای تأیید بفرستید.",events.Any(x=>x.ActorId=="lab-expert"&&x.Action=="submit")),
            new("مدیر واحد","با نوشتن علت، کار را برای اصلاح برگردانید.",events.Any(x=>x.ActorId=="lab-manager"&&x.Action=="return")),
            new("کارشناس اول","نتیجهٔ اصلاح‌شده را دوباره ارسال کنید.",events.Count(x=>x.ActorId=="lab-expert"&&x.Action=="submit")>=2),
            new("مدیر واحد","نتیجه را تأیید کنید تا به مدیر اصلی برگردد.",events.Any(x=>x.ActorId=="lab-manager"&&x.Action=="approve")),
            new("مدیر اصلی","امتیاز بدهید و تأیید نهایی کنید.",work.Status==WorkStatus.Completed&&events.Any(x=>x.ActorId=="lab-owner"&&x.Action=="approve"))
        ],work,samples);
    }
}
