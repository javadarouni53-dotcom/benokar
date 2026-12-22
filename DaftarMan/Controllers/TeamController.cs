using System.ComponentModel.DataAnnotations;
using DaftarMan.Data;
using DaftarMan.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace DaftarMan.Controllers;
public class PersonInput
{
    [Required, MaxLength(100)] public string DisplayName { get; set; } = "";
    [Required, MaxLength(80)] public string Username { get; set; } = "";
    [Required, MinLength(10)] public string Password { get; set; } = "";
    [MaxLength(100)] public string Department { get; set; } = "";
    public string? ManagerId { get; set; }
    public string Role { get; set; } = "Employee";
}
[Authorize(Roles = "Admin")]
public class TeamController(AppDb db, UserManager<Person> users) : Controller
{
    public IActionResult Index() => Redirect("/Activities?view=catalog&category=team");
    [HttpPost] public async Task<IActionResult> Create(PersonInput input)
    {
        if (!new[] { "Admin", "Manager", "Employee" }.Contains(input.Role)) ModelState.AddModelError("", "نقش نامعتبر است.");
        if (!string.IsNullOrEmpty(input.ManagerId) && !await db.Users.AnyAsync(p => p.Id == input.ManagerId)) ModelState.AddModelError("", "مدیر معتبر نیست.");
        if (!ModelState.IsValid) { TempData["Error"] = "اطلاعات کاربر کامل نیست؛ رمز حداقل ۱۰ حرف و شامل حروف بزرگ، کوچک، عدد و علامت باشد."; return RedirectToAction(nameof(Index)); }
        var p = new Person { UserName = input.Username, DisplayName = input.DisplayName, Department = input.Department, ManagerId = string.IsNullOrEmpty(input.ManagerId) ? null : input.ManagerId };
        var result = await users.CreateAsync(p, input.Password);
        if (result.Succeeded) { await users.AddToRoleAsync(p, input.Role); TempData["Success"] = "همکار اضافه شد."; }
        else TempData["Error"] = string.Join(" / ", result.Errors.Select(e => e.Description));
        return RedirectToAction(nameof(Index));
    }
}
