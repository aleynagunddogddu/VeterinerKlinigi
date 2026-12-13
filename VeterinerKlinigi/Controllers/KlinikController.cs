using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = SeedData.AdminRol)]
public class KlinikController : Controller
{
    private readonly ApplicationDbContext _db;

    public KlinikController(ApplicationDbContext db)
    {
        _db = db;
    }

    // Listele (Read)
    public async Task<IActionResult> Index()
    {
        var klinikler = await _db.Klinikler.AsNoTracking().OrderBy(k => k.Ad).ToListAsync();
        return View(klinikler);
    }

    // Ekle (Create)
    public IActionResult Create() => View(new Klinik());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad,Adres,Telefon,AcilisSaati,KapanisSaati")] Klinik klinik)
    {
        if (!ModelState.IsValid)
            return View(klinik);

        _db.Klinikler.Add(klinik);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Klinik eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // Düzenle (Update)
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var klinik = await _db.Klinikler.FindAsync(id);
        if (klinik == null) return NotFound();
        return View(klinik);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Adres,Telefon,AcilisSaati,KapanisSaati")] Klinik klinik)
    {
        if (id != klinik.Id) return NotFound();
        if (!ModelState.IsValid)
            return View(klinik);

        try
        {
            _db.Update(klinik);
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _db.Klinikler.AnyAsync(k => k.Id == id)) return NotFound();
            throw;
        }

        TempData["Basari"] = "Klinik güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // Sil (Delete)
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var klinik = await _db.Klinikler.AsNoTracking().FirstOrDefaultAsync(k => k.Id == id);
        if (klinik == null) return NotFound();
        return View(klinik);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var klinik = await _db.Klinikler.FindAsync(id);
        if (klinik != null)
        {
            _db.Klinikler.Remove(klinik);
            try
            {
                await _db.SaveChangesAsync();
                TempData["Basari"] = "Klinik silindi.";
            }
            catch (DbUpdateException)
            {
                // Bağlı hizmet/veteriner varsa veritabanı silmeye izin vermez (Restrict)
                TempData["Hata"] = "Bu kliniğe bağlı hizmet veya veteriner kayıtları olduğu için silinemez.";
            }
        }
        return RedirectToAction(nameof(Index));
    }
}