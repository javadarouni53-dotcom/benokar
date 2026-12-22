using System.Security.Claims;
using System.Text.Json;
using DaftarMan.Data;
using DaftarMan.Models;
using DaftarMan.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace DaftarMan.Controllers;
public record DeskSave(int Version,Dictionary<string,string> Values);
[Authorize,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public class DeskController(AppDb db,AppStorage storage):Controller
{
 string Uid=>User.FindFirstValue(ClaimTypes.NameIdentifier)!;
 static readonly string[] Allowed=["workDeskV6","workDeskV5","workDeskV4","workDeskV3","workDeskFontScaleV7","daftarManWorkspaceV9","daftarManCardModeV9"];
 public IActionResult Index()=>RedirectToAction("Index","Activities");
 [HttpPost] public IActionResult Save([FromBody]DeskSave input)=>StatusCode(410,"نسخهٔ جدید فعال شده است. صفحه را تازه کنید و فعالیت را در میز کار یکپارچه ثبت کنید.");
 [HttpPost,RequestSizeLimit(11_000_000)] public async Task<IActionResult> Upload(IFormFile file)
 {
  if(file==null||file.Length<1||file.Length>10_000_000)return BadRequest("حداکثر حجم پیوست ۱۰ مگابایت است.");
  if(await db.DeskFiles.CountAsync(f=>f.OwnerId==Uid)>=200)return BadRequest("حداکثر ۲۰۰ پیوست برای هر دفتر.");
  var item=new DeskFile{Id=Guid.NewGuid().ToString("N"),OwnerId=Uid,Name=Path.GetFileName(file.FileName),Size=file.Length};
  if(item.Name.Length>255)return BadRequest("نام فایل بیش از حد طولانی است.");
  var directory=storage.Folder("desk-files");Directory.CreateDirectory(directory);var path=Path.Combine(directory,item.Id);
  try{await using(var stream=System.IO.File.Create(path))await file.CopyToAsync(stream);db.DeskFiles.Add(item);await db.SaveChangesAsync();}catch{if(System.IO.File.Exists(path))System.IO.File.Delete(path);throw;}
  return Json(new{id=item.Id,name=item.Name,size=item.Size});
 }
 public async Task<IActionResult> Files()=>Json(await db.DeskFiles.Where(f=>f.OwnerId==Uid).Select(f=>new{id=f.Id,name=f.Name,size=f.Size}).ToListAsync());
 public async Task<IActionResult> File(string id)
 {
  var file=await db.DeskFiles.AsNoTracking().SingleOrDefaultAsync(f=>f.Id==id&&f.OwnerId==Uid);if(file==null)return NotFound();
  var path=Path.Combine(storage.Folder("desk-files"),file.Id);if(!System.IO.File.Exists(path))return NotFound();
  return PhysicalFile(path,"application/octet-stream",file.Name);
 }
}
