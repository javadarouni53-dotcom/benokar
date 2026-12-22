using DaftarMan.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
namespace DaftarMan.Data;
public class AppDb(DbContextOptions<AppDb> options) : IdentityDbContext<Person>(options)
{
    public DbSet<WorkItem> WorkItems => Set<WorkItem>();
    public DbSet<Referral> Referrals => Set<Referral>();
    public DbSet<CalendarEvent> CalendarEvents => Set<CalendarEvent>();
    public DbSet<DeskDocument> DeskDocuments => Set<DeskDocument>();
    public DbSet<DeskFile> DeskFiles => Set<DeskFile>();
    public DbSet<ActivityDetail> ActivityDetails => Set<ActivityDetail>();
    public DbSet<OfficeCatalog> OfficeCatalogs => Set<OfficeCatalog>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<ActivityDetail>().HasIndex(x => x.SourceKey).IsUnique();
        b.Entity<OfficeCatalog>().Property(x => x.Version).IsConcurrencyToken();
        b.Entity<DeskDocument>().Property(x => x.Version).IsConcurrencyToken();
        b.Entity<DeskFile>().HasIndex(x => x.OwnerId);
        b.Entity<CalendarEvent>().Property(x => x.Version).IsConcurrencyToken();
        b.Entity<CalendarEvent>().HasIndex(x => x.Start);
        b.Entity<WorkItem>().Property(x => x.Version).IsConcurrencyToken();
        b.Entity<WorkItem>().HasIndex(x => x.HolderId);
        b.Entity<WorkItem>().HasIndex(x => x.OwnerId);
    }
}
