using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = SeedData.AdminRol)]
public class MusaitlikController : Controller
{
    private readonly ApplicationDbContext _db;

    public MusaitlikController(ApplicationDbContext db)
    {
        _db = db;
    }

    // Gün açılır listesi: Pazartesi'den Pazar'a, Türkçe isimlerle
    private static SelectList GunListesi()
    {
        var tr = CultureInfo.GetCultureInfo("tr-TR");
        var gunler = new[]
        {
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
            DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
        }.Select(g => new { Deger = (int)g, Ad = tr.DateTimeFormat.GetDayName(g) });
        return new SelectList(gunler, "Deger", "Ad");
    }

    // Bir veterinerin müsaitlik saatlerini listele
    public async Task<IActionResult> Index(int veterinerId)
    {
        var veteriner = await _db.Veterinerler.AsNoTracking().FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (veteriner == null) return NotFound();

        var liste = await _db.VeterinerMusaitlikleri
            .AsNoTracking()
            .Where(m => m.VeterinerId == veterinerId)
            .ToListAsync();

        // Sıralamayı bellekte yapıyoruz (SQLite saat alanlarında sıralamayı desteklemeyebilir)
        liste = liste
            .OrderBy(m => m.Gun == DayOfWeek.Sunday ? 7 : (int)m.Gun)
            .ThenBy(m => m.BaslangicSaati)
            .ToList();

        ViewBag.Veteriner = veteriner;
        return View(liste);
    }

    // Yeni saat aralığı ekle
    public async Task<IActionResult> Create(int veterinerId)
    {
        var veteriner = await _db.Veterinerler.AsNoTracking().FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (veteriner == null) return NotFound();

        ViewBag.Veteriner = veteriner;
        ViewBag.Gunler = GunListesi();
        return View(new VeterinerMusaitlik
        {
            VeterinerId = veterinerId,
            Gun = DayOfWeek.Monday,
            BaslangicSaati = new TimeSpan(9, 0, 0),
            BitisSaati = new TimeSpan(17, 0, 0)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("VeterinerId,Gun,BaslangicSaati,BitisSaati")] VeterinerMusaitlik musaitlik)
    {
        var veteriner = await _db.Veterinerler
            .Include(v => v.Klinik)
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == musaitlik.VeterinerId);
        if (veteriner == null) return NotFound();

        // Saatler, kliniğin çalışma saatleri içinde olmalı
        var klinik = veteriner.Klinik;
        if (klinik != null &&
            (musaitlik.BaslangicSaati < klinik.AcilisSaati || musaitlik.BitisSaati > klinik.KapanisSaati))
        {
            var acilis = klinik.AcilisSaati.ToString("hh\\:mm");
            var kapanis = klinik.KapanisSaati.ToString("hh\\:mm");
            ModelState.AddModelError(string.Empty,
                $"Saatler klinik çalışma saatleri ({acilis} - {kapanis}) içinde olmalıdır.");
        }

        // Aynı günde çakışan bir aralık var mı? (bellekte kontrol)
        var ayniGun = await _db.VeterinerMusaitlikleri
            .AsNoTracking()
            .Where(m => m.VeterinerId == musaitlik.VeterinerId && m.Gun == musaitlik.Gun)
            .ToListAsync();
        if (ayniGun.Any(m => musaitlik.BaslangicSaati < m.BitisSaati && musaitlik.BitisSaati > m.BaslangicSaati))
            ModelState.AddModelError(string.Empty, "Bu gün için girilen saat aralığı mevcut bir aralıkla çakışıyor.");

        if (!ModelState.IsValid)
        {
            ViewBag.Veteriner = veteriner;
            ViewBag.Gunler = GunListesi();
            return View(musaitlik);
        }

        _db.VeterinerMusaitlikleri.Add(musaitlik);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Müsaitlik saati eklendi.";
        return RedirectToAction(nameof(Index), new { veterinerId = musaitlik.VeterinerId });
    }

    // Sil
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var musaitlik = await _db.VeterinerMusaitlikleri.FindAsync(id);
        if (musaitlik == null) return NotFound();

        var veterinerId = musaitlik.VeterinerId;
        _db.VeterinerMusaitlikleri.Remove(musaitlik);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Müsaitlik saati silindi.";
        return RedirectToAction(nameof(Index), new { veterinerId });
    }
}