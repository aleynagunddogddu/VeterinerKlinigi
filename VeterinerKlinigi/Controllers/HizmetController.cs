using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = SeedData.AdminRol)]
public class HizmetController : Controller
{
    private readonly ApplicationDbContext _db;

    public HizmetController(ApplicationDbContext db)
    {
        _db = db;
    }

    // Formlardaki klinik açılır listesini doldurur
    private async Task KlinikleriYukle(int? seciliId = null)
    {
        var klinikler = await _db.Klinikler.AsNoTracking().OrderBy(k => k.Ad).ToListAsync();
        ViewBag.KlinikId = new SelectList(klinikler, "Id", "Ad", seciliId);
    }

    // Listele (Read)
    public async Task<IActionResult> Index()
    {
        var hizmetler = await _db.Hizmetler
            .Include(h => h.Klinik)
            .AsNoTracking()
            .OrderBy(h => h.Ad)
            .ToListAsync();
        return View(hizmetler);
    }

    // Ekle (Create)
    public async Task<IActionResult> Create()
    {
        await KlinikleriYukle();
        return View(new Hizmet { SureDakika = 30 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad,Aciklama,SureDakika,Ucret,KlinikId")] Hizmet hizmet)
    {
        if (!await _db.Klinikler.AnyAsync(k => k.Id == hizmet.KlinikId))
            ModelState.AddModelError(nameof(Hizmet.KlinikId), "Geçerli bir klinik seçiniz.");

        if (!ModelState.IsValid)
        {
            await KlinikleriYukle(hizmet.KlinikId);
            return View(hizmet);
        }

        _db.Hizmetler.Add(hizmet);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Hizmet eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // Düzenle (Update)
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null) return NotFound();

        await KlinikleriYukle(hizmet.KlinikId);
        return View(hizmet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Aciklama,SureDakika,Ucret,KlinikId")] Hizmet hizmet)
    {
        if (id != hizmet.Id) return NotFound();

        if (!await _db.Klinikler.AnyAsync(k => k.Id == hizmet.KlinikId))
            ModelState.AddModelError(nameof(Hizmet.KlinikId), "Geçerli bir klinik seçiniz.");

        if (!ModelState.IsValid)
        {
            await KlinikleriYukle(hizmet.KlinikId);
            return View(hizmet);
        }

        try
        {
            _db.Update(hizmet);
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _db.Hizmetler.AnyAsync(h => h.Id == id)) return NotFound();
            throw;
        }

        TempData["Basari"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // Sil (Delete)
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var hizmet = await _db.Hizmetler
            .Include(h => h.Klinik)
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet == null) return NotFound();
        return View(hizmet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet != null)
        {
            _db.Hizmetler.Remove(hizmet);
            try
            {
                await _db.SaveChangesAsync();
                TempData["Basari"] = "Hizmet silindi.";
            }
            catch (DbUpdateException)
            {
                // Bu hizmetle alınmış randevu varsa silinemez (Restrict)
                TempData["Hata"] = "Bu hizmete bağlı randevular olduğu için silinemez.";
            }
        }
        return RedirectToAction(nameof(Index));
    }
}