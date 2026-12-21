using System.Data.Common;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using raharaha.Data;
using raharaha.Models;
using raharaha.ViewModels;
namespace raharaha.Controllers;
public class AccountController(RaharahaContext db, IPasswordHasher<Mpiasa> hasher, ILogger<AccountController> logger)  : Controller{
    private const string DbErrorMessage = "Misy olana ny serveur. Andramo indray rehefa afaka kelikely.";

    // EF sometimes wraps the database exception, so look through the inner ones
    private static bool IsDbError(Exception? e) =>
        e is DbException or DbUpdateException || (e?.InnerException is not null && IsDbError(e.InnerException));

    // ---------- REGISTER ----------
    [HttpGet]
    public IActionResult Register() => View(new RegisterViewModel());
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel input) {
        if (!ModelState.IsValid)
            return View(input);
        var pseudo = input.Pseudo.Trim().ToLowerInvariant();
        try {
            if (await db.Mpiasa_s.AnyAsync(u => u.Anarana == pseudo)) {
                ModelState.AddModelError(nameof(input.Pseudo), "Mitadiava anarana hafa.");
                return View(input);
            }
            var user = new Mpiasa { Anarana = pseudo };
            user.Password = hasher.HashPassword(user, input.Password); // saves the HASH
            db.Mpiasa_s.Add(user);
            await db.SaveChangesAsync();
        }
        // Two people took the same name at the same moment (needs the unique index)
        catch (DbUpdateException ex) when (ex.InnerException is MySqlException { ErrorCode: MySqlErrorCode.DuplicateKeyEntry }) {
            ModelState.AddModelError(nameof(input.Pseudo), "Mitadiava anarana hafa.");
            return View(input);
        }
        catch (Exception ex) when (IsDbError(ex)) {
            logger.LogError(ex, "Database error during registration");
            ModelState.AddModelError("", DbErrorMessage);
            return View(input);
        }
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
        Mpiasa? user;
        try {
            user = await db.Mpiasa_s.SingleOrDefaultAsync(u => u.Anarana == anarana);
        }
        catch (Exception ex) when (IsDbError(ex)) {
            logger.LogError(ex, "Database error during login");
            ModelState.AddModelError("", DbErrorMessage);
            return View(input);
        }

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
            try {
                await db.SaveChangesAsync();
            }
            catch (Exception ex) when (IsDbError(ex)) {
                // Not critical: the user can still sign in with the old hash
                logger.LogWarning(ex, "Could not upgrade the password hash");
            }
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