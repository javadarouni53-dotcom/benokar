using System.Security.Claims;
using System.Text;
using DaftarMan.Controllers;
using DaftarMan.Data;
using DaftarMan.Models;
using DaftarMan.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;

public static class CalendarChecks
{
 public static async Task Run(AppDb db, Action<bool,string> check)
 {
  CalendarController Controller(string user,bool admin=false){
   var ctx=new DefaultHttpContext();ctx.User=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,user),new Claim(ClaimTypes.Role,admin?"Admin":"Employee")},"test"));
   return new CalendarController(db){ControllerContext=new ControllerContext{HttpContext=ctx},TempData=new TempDataDictionary(ctx,new MemoryTempData())};
  }
  check(OfficeCalendar.Digits("1405/07/21")=="۱۴۰۵/۰۷/۲۱","calendar Persian digits");
  check(OfficeCalendar.Lunar(Persian.Parse("1405/07/21"))=="۲ جمادی‌الاول","Iranian lunar date anchor");
  check(OfficeCalendar.Holiday(Persian.Parse("1405/04/04")).Contains("عاشورا"),"moving holiday included");
  check(OfficeCalendar.Holiday(Persian.Parse("1405/07/24")).Contains("جمعه"),"Friday is holiday");
  check(Persian.Parse("1403/12/30").AddDays(1)==Persian.Parse("1404/01/01"),"Persian leap year boundary");
  var owner=Controller("owner");
  db.CalendarEvents.Add(new CalendarEvent{Title="Private calendar secret",OwnerId="owner",Start=Persian.Parse("1405/07/21"),End=Persian.Parse("1405/07/22"),AllDay=true,IsPrivate=true});await db.SaveChangesAsync();
  var secret=await db.CalendarEvents.SingleAsync();var stranger=Controller("stranger",true);
  check(!await stranger.Visible().AnyAsync(),"admin cannot read another person's private archived event");
  check(await owner.Save(new CalendarInput{Title="Old form"}) is ObjectResult{StatusCode:410},"old calendar form cannot create a second source of activity data");
  var shared=new CalendarEvent{Title="Shared calendar",OwnerId="owner",Start=secret.Start,End=secret.End,AllDay=true};db.CalendarEvents.Add(shared);await db.SaveChangesAsync();
  var view=Controller("owner").Index(1405,7);check(view is RedirectToActionResult redirect && redirect.ControllerName=="Activities","calendar opens unified activity view");
  var ics=(FileContentResult)await stranger.Export();var content=Encoding.UTF8.GetString(ics.FileContents);
  check(!content.Contains("Private calendar secret")&&content.Contains("DTEND;VALUE=DATE:20261015"),"ICS respects privacy and exclusive all-day end");
  secret.Description=new string('ش',160);await db.SaveChangesAsync();
  var ownExport=(FileContentResult)await Controller("owner").Export();
  check(Encoding.UTF8.GetString(ownExport.FileContents).Split("\r\n").All(l=>Encoding.UTF8.GetByteCount(l)<=75),"ICS UTF-8 lines folded to 75 octets");
  check(await owner.Delete(shared.Id,shared.Version) is ObjectResult{StatusCode:410},"old delete route requires unified interface");
 }
 private class MemoryTempData:ITempDataProvider {
  public IDictionary<string,object> LoadTempData(HttpContext context)=>new Dictionary<string,object>();
  public void SaveTempData(HttpContext context,IDictionary<string,object> values){}
 }
}
