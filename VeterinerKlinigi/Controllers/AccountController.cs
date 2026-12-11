using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;

    public AccountController(UserManager<IdentityUser> userManager,
                             SignInManager<IdentityUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    [HttpGet]
    public IActionResult Register() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(KayitViewModel model)
    {
        // Sunucu tarafı doğrulama (tarayıcı doğrulaması atlatılsa bile burada yakalanır)
        if (!ModelState.IsValid)
            return View(model);

        var user = new IdentityUser
        {
            UserName = model.Eposta,
            Email = model.Eposta,
            EmailConfirmed = true
        };

        var result = await _userManager.CreateAsync(user, model.Sifre);
        if (result.Succeeded)
        {
            // Kayıt olan herkes "Uye" (hayvan sahibi) rolünü alır
            await _userManager.AddToRoleAsync(user, SeedData.UyeRol);
            await _signInManager.SignInAsync(user, isPersistent: false);
            return RedirectToAction("Index", "Home");
        }

        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error.Description);

        return View(model);
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(GirisViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
            return View(model);

        // lockoutOnFailure: arka arkaya hatalı denemelerde hesap geçici olarak kilitlenir
        var result = await _signInManager.PasswordSignInAsync(
            model.Eposta, model.Sifre, model.BeniHatirla, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            // Açık yönlendirme (open redirect) saldırısına karşı: sadece sitemizin içindeki adreslere izin ver
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }

        if (result.IsLockedOut)
            ModelState.AddModelError(string.Empty, "Çok fazla hatalı deneme yaptınız. Lütfen birkaç dakika sonra tekrar deneyin.");
        else
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccessDenied() => View();
}