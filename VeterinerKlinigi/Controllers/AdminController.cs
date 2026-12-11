using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

// Sadece Admin rolündeki kullanıcılar bu controller'a girebilir
[Authorize(Roles = SeedData.AdminRol)]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _db;

    public AdminController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var model = new AdminPanelViewModel
        {
            KlinikSayisi = await _db.Klinikler.CountAsync(),
            HizmetSayisi = await _db.Hizmetler.CountAsync(),
            VeterinerSayisi = await _db.Veterinerler.CountAsync(),
            EvcilHayvanSayisi = await _db.EvcilHayvanlar.CountAsync(),
            BekleyenRandevuSayisi = await _db.Randevular
                .CountAsync(r => r.Durum == RandevuDurumu.Bekliyor)
        };
        return View(model);
    }
}