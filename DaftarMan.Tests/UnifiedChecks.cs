using System.Text.Json.Nodes;
using DaftarMan.Data;
using DaftarMan.Models;
using DaftarMan.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
public static class UnifiedChecks
{
 public static async Task Run(Action<bool,string> check)
 {
  using var conn=new SqliteConnection("Data Source=:memory:");await conn.OpenAsync();using var db=new AppDb(new DbContextOptionsBuilder<AppDb>().UseSqlite(conn).Options);await db.Database.EnsureCreatedAsync();
  db.Users.AddRange(new Person{Id="owner",UserName="owner",DisplayName="Owner"},new Person{Id="other",UserName="other",DisplayName="Other"});db.Roles.Add(new IdentityRole{Id="admin-role",Name="Admin"});db.UserRoles.Add(new IdentityUserRole<string>{UserId="owner",RoleId="admin-role"});
  var source="""{"items":[{"id":"task-old","type":"task","title":"Imported task","desc":"Original description","date":"2026-10-13","priority":"urgent","status":"waiting","projectId":"project1","stageId":"stage1","checklist":[{"id":"c1","text":"Original checklist","done":false}],"nextAction":"Call back"},{"id":"meeting-old","type":"event","title":"Imported meeting","date":"2026-10-14","time":"11:00","status":"active","priority":"normal"}],"deletedLog":[{"id":"deleted-old","type":"task","title":"Old deleted task","date":"2026-10-13","status":"active"}],"specials":[{"id":"special-old","title":"Legacy special","due":"1405/07/22"}],"projects":[{"id":"project1","name":"Original project","start":"1405/07/21","due":"1405/07/25","stages":[{"id":"stage1","name":"Original stage","done":false}]}],"people":[{"id":"person1","name":"Original person"}],"organs":[{"id":"organ1","name":"Original organ"}],"settings":{"topics":[{"id":"task","name":"کار","active":true}]}}""";
  db.DeskDocuments.Add(new DeskDocument{OwnerId="owner",Json=new JsonObject{["workDeskV6"]=source}.ToJsonString()});var existing=new WorkItem{Title="Existing organizational task",OwnerId="owner",AssigneeId="owner",HolderId="owner",DueDate=Persian.Today};db.WorkItems.Add(existing);db.CalendarEvents.Add(new CalendarEvent{Title="Shared old calendar",OwnerId="owner",Start=Persian.Today,End=Persian.Today,AllDay=true});await db.SaveChangesAsync();
  var office=new UnifiedOffice(db);await office.Migrate();var count=await db.WorkItems.CountAsync();check(count==6,"v11 merges tasks, legacy specials and calendar into canonical records");await office.Migrate();check(await db.WorkItems.CountAsync()==count,"v11 migration is idempotent");
  var deleted=await db.ActivityDetails.SingleAsync(x=>x.SourceKey=="v10:owner:deleted-old");check(UnifiedOffice.Flag(UnifiedOffice.Object(deleted.Json),"deleted"),"v10 deleted history remains recoverable in recycle bin");
  var detail=await db.ActivityDetails.SingleAsync(x=>x.SourceKey=="v10:owner:task-old");var metadata=UnifiedOffice.Object(detail.Json);check(UnifiedOffice.Text(metadata,"nextAction")=="Call back"&&UnifiedOffice.Array(metadata,"checklist").Count==1,"v11 migration preserves checklist and next action");
  var catalog=UnifiedOffice.Object((await db.OfficeCatalogs.SingleAsync()).Json);check(UnifiedOffice.Text((JsonObject)UnifiedOffice.Array(catalog,"projects")[0]!,"start")=="2026-10-13","legacy project Jalali dates converted without dropping values");
  var migrated=await db.WorkItems.Where(x=>db.ActivityDetails.Any(d=>d.WorkItemId==x.Id&&d.SourceKey.StartsWith("v10:"))).ToListAsync();check(migrated.All(x=>x.IsPrivate),"imported personal backup remains private");
  var stranger=new Workflow(db).Visible("other",false);check(await stranger.AnyAsync(x=>x.Title=="Shared old calendar"),"shared meetings remain visible in unified calendar");check(!await stranger.AnyAsync(x=>x.Title.StartsWith("Imported")),"another account cannot read imported private activities");
  check(await db.DeskDocuments.AnyAsync(x=>x.Json.Contains("Original description")),"original v10 source archive preserved");
 }
}
