using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = SeedData.AdminRol)]
public class VeterinerController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<IdentityUser> _userManager;

    public VeterinerController(ApplicationDbContext db, UserManager<IdentityUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    // Formlardaki klinik listesi ile uzmanlık/hizmet onay kutularını hazırlar
    private async Task SecenekleriYukle(int? seciliKlinikId = null)
    {
        var klinikler = await _db.Klinikler.AsNoTracking().OrderBy(k => k.Ad).ToListAsync();
        ViewBag.Klinikler = new SelectList(klinikler, "Id", "Ad", seciliKlinikId);
        ViewBag.Uzmanliklar = await _db.Uzmanliklar.AsNoTracking().OrderBy(u => u.Ad).ToListAsync();
        ViewBag.Hizmetler = await _db.Hizmetler.Include(h => h.Klinik).AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
    }

    // Listele (Read)
    public async Task<IActionResult> Index()
    {
        var veterinerler = await _db.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.User)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .AsNoTracking()
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();
        return View(veterinerler);
    }

    // Ekle (Create)
    public async Task<IActionResult> Create()
    {
        await SecenekleriYukle();
        var ilkKlinik = await _db.Klinikler.AsNoTracking().OrderBy(k => k.Id).FirstOrDefaultAsync();
        return View(new VeterinerCreateViewModel { KlinikId = ilkKlinik?.Id ?? 0 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinerCreateViewModel model)
    {
        if (!await _db.Klinikler.AnyAsync(k => k.Id == model.KlinikId))
            ModelState.AddModelError(nameof(model.KlinikId), "Geçerli bir klinik seçiniz.");

        if (!ModelState.IsValid)
        {
            await SecenekleriYukle(model.KlinikId);
            return View(model);
        }

        // 1) Veterinerin giriş hesabını oluştur ve "Veteriner" rolünü ver
        var user = new IdentityUser
        {
            UserName = model.Eposta,
            Email = model.Eposta,
            EmailConfirmed = true
        };
        var sonuc = await _userManager.CreateAsync(user, model.Sifre);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Description);
            await SecenekleriYukle(model.KlinikId);
            return View(model);
        }
        await _userManager.AddToRoleAsync(user, SeedData.VeterinerRol);

        // 2) Veteriner kaydını oluştur (hizmetler sadece seçilen kliniğe ait olanlarla sınırlı)
        var veteriner = new Veteriner
        {
            AdSoyad = model.AdSoyad,
            KlinikId = model.KlinikId,
            UserId = user.Id
        };
        var uzmanliklar = await _db.Uzmanliklar.Where(u => model.UzmanlikIdleri.Contains(u.Id)).ToListAsync();
        var hizmetler = await _db.Hizmetler
            .Where(h => model.HizmetIdleri.Contains(h.Id) && h.KlinikId == model.KlinikId)
            .ToListAsync();
        foreach (var u in uzmanliklar) veteriner.Uzmanliklar.Add(u);
        foreach (var h in hizmetler) veteriner.Hizmetler.Add(h);

        _db.Veterinerler.Add(veteriner);
        await _db.SaveChangesAsync();

        TempData["Basari"] = "Veteriner eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // Düzenle (Update)
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var veteriner = await _db.Veterinerler
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();

        var model = new VeterinerFormViewModel
        {
            Id = veteriner.Id,
            AdSoyad = veteriner.AdSoyad,
            KlinikId = veteriner.KlinikId,
            UzmanlikIdleri = veteriner.Uzmanliklar.Select(u => u.Id).ToList(),
            HizmetIdleri = veteriner.Hizmetler.Select(h => h.Id).ToList()
        };
        await SecenekleriYukle(veteriner.KlinikId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinerFormViewModel model)
    {
        if (id != model.Id) return NotFound();

        if (!await _db.Klinikler.AnyAsync(k => k.Id == model.KlinikId))
            ModelState.AddModelError(nameof(model.KlinikId), "Geçerli bir klinik seçiniz.");

        if (!ModelState.IsValid)
        {
            await SecenekleriYukle(model.KlinikId);
            return View(model);
        }

        var veteriner = await _db.Veterinerler
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();

        veteriner.AdSoyad = model.AdSoyad;
        veteriner.KlinikId = model.KlinikId;

        var uzmanliklar = await _db.Uzmanliklar.Where(u => model.UzmanlikIdleri.Contains(u.Id)).ToListAsync();
        var hizmetler = await _db.Hizmetler
            .Where(h => model.HizmetIdleri.Contains(h.Id) && h.KlinikId == model.KlinikId)
            .ToListAsync();

        veteriner.Uzmanliklar.Clear();
        foreach (var u in uzmanliklar) veteriner.Uzmanliklar.Add(u);
        veteriner.Hizmetler.Clear();
        foreach (var h in hizmetler) veteriner.Hizmetler.Add(h);

        await _db.SaveChangesAsync();
        TempData["Basari"] = "Veteriner güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // Sil (Delete)
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var veteriner = await _db.Veterinerler
            .Include(v => v.Klinik)
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();
        return View(veteriner);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var veteriner = await _db.Veterinerler.FindAsync(id);
        if (veteriner == null) return RedirectToAction(nameof(Index));

        if (await _db.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            TempData["Hata"] = "Bu veterinerin randevuları olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var userId = veteriner.UserId;
        _db.Veterinerler.Remove(veteriner);
        await _db.SaveChangesAsync();

        // Veterinerin giriş hesabını da kaldır
        if (userId != null)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user != null) await _userManager.DeleteAsync(user);
        }

        TempData["Basari"] = "Veteriner silindi.";
        return RedirectToAction(nameof(Index));
    }
}