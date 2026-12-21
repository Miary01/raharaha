using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using raharaha.Data;
using raharaha.Models;
using raharaha.ViewModels;
namespace raharaha.Controllers;
public class AccountController(RaharahaContext db, IPasswordHasher<Mpiasa> hasher)  : Controller{
    // ---------- REGISTER ----------
    [HttpGet]
    public IActionResult Register() => View(new RegisterViewModel());
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel input) {
        if (!ModelState.IsValid)
            return View(input);
        var pseudo = input.Pseudo.Trim().ToLowerInvariant();
        if (await db.Mpiasa_s.AnyAsync(u => u.Anarana == pseudo))        {
            ModelState.AddModelError(nameof(input.Pseudo), "Mitadiava anarana hafa.");
            return View(input);
        }
        var user = new Mpiasa { Anarana = pseudo };
        user.Password = hasher.HashPassword(user, input.Password); // saves the HASH
        db.Mpiasa_s.Add(user);
        await db.SaveChangesAsync();
        return RedirectToAction("Login");
    }

    // ---------- LOGIN ----------
    [HttpGet]
    public IActionResult Login(string? returnUrl = null) {
        ViewBag.ReturnUrl = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel input, string? returnUrl = null)  {
        ViewBag.ReturnUrl = returnUrl;
        if (!ModelState.IsValid)
            return View(input);

        var anarana = input.Anarana.Trim().ToLowerInvariant();
        var user = await db.Mpiasa_s.SingleOrDefaultAsync(u => u.Anarana == anarana);

        var result = user is null
            ? PasswordVerificationResult.Failed
            : hasher.VerifyHashedPassword(user, user.Password, input.Password);

        if (user is null || result == PasswordVerificationResult.Failed){
            // Same message whether the name or the password is wrong
            ModelState.AddModelError("", "Ty mety ny anarana na ny mot de passe.");
            return View(input);
        }
        // Upgrade the hash if ASP.NET says it is outdated
        if (result == PasswordVerificationResult.SuccessRehashNeeded){
            user.Password = hasher.HashPassword(user, input.Password);
            await db.SaveChangesAsync();
        }
        // 1. The login cookie: this is what makes the user "signed in"
        Claim[] claims = [new(ClaimTypes.NameIdentifier, user.Id.ToString()),new(ClaimTypes.Name, user.Anarana) ];
        var identity = new ClaimsIdentity(
            claims, CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));

        // 2. The session: small data kept on the server
        HttpContext.Session.Clear();
        HttpContext.Session.SetString("Anarana", user.Anarana);
        HttpContext.Session.SetInt32("MpiasaId", user.Id);

        return Url.IsLocalUrl(returnUrl)          // only redirect inside your site
            ? LocalRedirect(returnUrl)
            : RedirectToAction("Index", "Home");
    }
    // ---------- LOGOUT ----------
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        HttpContext.Session.Clear();
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Login");
    }
}