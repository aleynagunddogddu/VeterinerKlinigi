using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = $"{SeedData.UyeRol},{SeedData.AdminRol}")]
public class AsiKaydiController : Controller
{
    private readonly ApplicationDbContext _db;

    public AsiKaydiController(ApplicationDbContext db)
    {
        _db = db;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // Kullanıcının erişebildiği hayvanlar (Üye: kendi, Admin: hepsi)
    private IQueryable<EvcilHayvan> ErisilebilenHayvanlar()
    {
        var sorgu = _db.EvcilHayvanlar.AsQueryable();
        if (!User.IsInRole(SeedData.AdminRol))
            sorgu = sorgu.Where(h => h.SahipId == KullaniciId);
        return sorgu;
    }

    // Kullanıcının erişebildiği aşı kayıtları: sahibi üzerinden filtrelenir
    private IQueryable<AsiKaydi> ErisilebilenAsilar()
    {
        var sorgu = _db.AsiKayitlari.Include(a => a.EvcilHayvan).AsQueryable();
        if (!User.IsInRole(SeedData.AdminRol))
            sorgu = sorgu.Where(a => a.EvcilHayvan!.SahipId == KullaniciId);
        return sorgu;
    }

    // Ekle
    public async Task<IActionResult> Create(int evcilHayvanId)
    {
        var hayvan = await ErisilebilenHayvanlar().AsNoTracking().FirstOrDefaultAsync(h => h.Id == evcilHayvanId);
        if (hayvan == null) return NotFound();

        ViewBag.HayvanAdi = hayvan.Ad;
        return View(new AsiKaydi { EvcilHayvanId = hayvan.Id, YapildigiTarih = DateTime.Today });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("EvcilHayvanId,AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi asi)
    {
        var hayvan = await ErisilebilenHayvanlar().AsNoTracking().FirstOrDefaultAsync(h => h.Id == asi.EvcilHayvanId);
        if (hayvan == null) return NotFound();

        if (!ModelState.IsValid)
        {
            ViewBag.HayvanAdi = hayvan.Ad;
            return View(asi);
        }

        _db.AsiKayitlari.Add(asi);
        await _db.SaveChangesAsync();

        TempData["Basari"] = "Aşı kaydı eklendi.";
        return RedirectToAction("Details", "EvcilHayvan", new { id = asi.EvcilHayvanId });
    }

    // Düzenle
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var asi = await ErisilebilenAsilar().AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
        if (asi == null) return NotFound();

        ViewBag.HayvanAdi = asi.EvcilHayvan?.Ad;
        return View(asi);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id, [Bind("Id,AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi model)
    {
        if (id != model.Id) return NotFound();

        var asi = await ErisilebilenAsilar().FirstOrDefaultAsync(a => a.Id == id);
        if (asi == null) return NotFound();

        if (!ModelState.IsValid)
        {
            ViewBag.HayvanAdi = asi.EvcilHayvan?.Ad;
            return View(model);
        }

        asi.AsiAdi = model.AsiAdi;
        asi.YapildigiTarih = model.YapildigiTarih;
        asi.SonrakiDozTarihi = model.SonrakiDozTarihi;
        await _db.SaveChangesAsync();

        TempData["Basari"] = "Aşı kaydı güncellendi.";
        return RedirectToAction("Details", "EvcilHayvan", new { id = asi.EvcilHayvanId });
    }

    // Sil
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var asi = await ErisilebilenAsilar().AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
        if (asi == null) return NotFound();

        return View(asi);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var asi = await ErisilebilenAsilar().FirstOrDefaultAsync(a => a.Id == id);
        if (asi == null) return NotFound();

        var hayvanId = asi.EvcilHayvanId;
        _db.AsiKayitlari.Remove(asi);
        await _db.SaveChangesAsync();

        TempData["Basari"] = "Aşı kaydı silindi.";
        return RedirectToAction("Details", "EvcilHayvan", new { id = hayvanId });
    }
}