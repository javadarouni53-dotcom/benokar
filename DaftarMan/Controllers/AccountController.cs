using System.ComponentModel.DataAnnotations;
using DaftarMan.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
namespace DaftarMan.Controllers;
public class LoginInput
{
    [Required] public string Username { get; set; } = "";
    [Required] public string Password { get; set; } = "";
}
public class AccountController(SignInManager<Person> signIn, UserManager<Person> users) : Controller
{
    [HttpGet] public IActionResult Login() => View(new LoginInput());
    [HttpPost] public async Task<IActionResult> Login(LoginInput input)
    {
        if (!ModelState.IsValid) return View(input);
        var result = await signIn.PasswordSignInAsync(input.Username, input.Password, false, true);
        if (result.Succeeded) return RedirectToAction("Index", "Activities");
        ModelState.AddModelError("", result.IsLockedOut ? "حساب موقتاً قفل شده؛ ۱۵ دقیقه بعد تلاش کنید." : "نام کاربری یا رمز صحیح نیست.");
        return View(input);
    }
    [Authorize, HttpPost] public async Task<IActionResult> Logout() { await signIn.SignOutAsync(); return RedirectToAction(nameof(Login)); }
    [Authorize, HttpGet] public IActionResult Password() => View();
    [Authorize, HttpPost] public async Task<IActionResult> Password(string currentPassword, string newPassword)
    {
        var person = (await users.GetUserAsync(User))!;
        var result = await users.ChangePasswordAsync(person, currentPassword ?? "", newPassword ?? "");
        if (!result.Succeeded) { foreach (var e in result.Errors) ModelState.AddModelError("", e.Description); return View(); }
        await signIn.RefreshSignInAsync(person); TempData["Success"] = "رمز تغییر کرد."; return RedirectToAction("Index", "Activities");
    }
    public IActionResult Denied() => StatusCode(403, "دسترسی مجاز نیست.");
    public IActionResult Error() => Problem("خطایی رخ داد. دوباره تلاش کنید یا با مدیر سامانه تماس بگیرید.");
}
