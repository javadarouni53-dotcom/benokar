using DaftarMan.Services;
using DaftarMan.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
namespace DaftarMan.Controllers;
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public class LabController(AcceptanceLabMode mode,AcceptanceLab lab,UserManager<Person> users,SignInManager<Person> signIn):Controller
{
    [HttpGet] public async Task<IActionResult> Index() => mode.Enabled ? View(await lab.Page()) : NotFound();
    [HttpPost] public async Task<IActionResult> Switch(string personId,string? destination)
    {
        if(!mode.Enabled)return NotFound();
        if(!AcceptanceLab.People.Any(x=>x.Id==personId))return BadRequest();
        var user=await users.FindByIdAsync(personId);if(user==null)return NotFound();
        await signIn.SignOutAsync();await signIn.SignInAsync(user,false);
        TempData["Success"]="نقش فعال: "+user.DisplayName;
        return !string.IsNullOrEmpty(destination)&&Url.IsLocalUrl(destination)?LocalRedirect(destination):RedirectToAction(nameof(Index));
    }
    [HttpPost] public async Task<IActionResult> Reset(string confirmation)
    {
        if(!mode.Enabled)return NotFound();
        if(confirmation!="reset-samples")return BadRequest();
        await lab.ResetSamples();TempData["Success"]="سه کار نمونه از ابتدا ساخته شدند. فعالیت‌های دیگری که ساخته‌اید حفظ شدند.";
        return RedirectToAction(nameof(Index));
    }
}
