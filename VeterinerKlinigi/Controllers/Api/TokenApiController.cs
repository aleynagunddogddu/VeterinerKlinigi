using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Dtos;

namespace VeterinerKlinigi.Controllers.Api;

public class TokenIstekDto
{
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
    public string Eposta { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    public string Sifre { get; set; } = string.Empty;
}

// MCP istemcileri tarayıcı çerezi kullanamaz. Kullanıcı e-posta + şifre ile buradan
// bir erişim token'ı alır, MCP isteklerinde "Authorization: Bearer <token>" olarak gönderir.
[ApiController]
[Route("api/token")]
[AllowAnonymous]
public class TokenApiController : ControllerBase
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;

    public TokenApiController(UserManager<IdentityUser> userManager, SignInManager<IdentityUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    // POST api/token   gövde: { "eposta": "...", "sifre": "..." }
    [HttpPost]
    public async Task<IActionResult> Al([FromBody] TokenIstekDto dto)
    {
        var user = await _userManager.FindByEmailAsync(dto.Eposta);
        if (user == null)
            return Unauthorized(new ApiHataDto("E-posta veya şifre hatalı."));

        // Yanlış şifre denemeleri sayılır, çok deneme olursa hesap geçici kilitlenir
        var sonuc = await _signInManager.CheckPasswordSignInAsync(user, dto.Sifre, lockoutOnFailure: true);
        if (!sonuc.Succeeded)
            return Unauthorized(new ApiHataDto("E-posta veya şifre hatalı."));

        // Kullanıcının kimliği ve rolleri token'ın içine konur
        var principal = await _signInManager.CreateUserPrincipalAsync(user);

        // Bearer token şeması cevabı { tokenType, accessToken, expiresIn, refreshToken } olarak yazar
        return SignIn(principal, IdentityConstants.BearerScheme);
    }
}