using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = $"{SeedData.UyeRol},{SeedData.AdminRol}")]
public class EvcilHayvanController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IWebHostEnvironment _env;

    private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaxFotoBoyutu = 2 * 1024 * 1024; // 2 MB

    public EvcilHayvanController(ApplicationDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // YETKİ KONTROLÜNÜN KALBİ: Üye sadece kendi hayvanlarını görür, Admin hepsini.
    // Tüm sorgular buradan geçtiği için URL'deki id'yi değiştirmek başkasının verisini açmaz (404 döner).
    private IQueryable<EvcilHayvan> ErisilebilenHayvanlar()
    {
        var sorgu = _db.EvcilHayvanlar.AsQueryable();
        if (!User.IsInRole(SeedData.AdminRol))
            sorgu = sorgu.Where(h => h.SahipId == KullaniciId);
        return sorgu;
    }

    // Fotoğraf kontrolü: uzantı ve boyut
    private static string? FotoHatasi(IFormFile? foto)
    {
        if (foto == null || foto.Length == 0) return null;
        var uzanti = Path.GetExtension(foto.FileName).ToLowerInvariant();
        if (!IzinliUzantilar.Contains(uzanti))
            return "Sadece .jpg, .jpeg, .png veya .webp yükleyebilirsiniz.";
        if (foto.Length > MaxFotoBoyutu)
            return "Fotoğraf en fazla 2 MB olabilir.";
        return null;
    }

    private async Task<string> FotoKaydet(IFormFile foto)
    {
        var klasor = Path.Combine(_env.WebRootPath, "uploads", "hayvanlar");
        Directory.CreateDirectory(klasor);
        // Dosya adını biz üretiyoruz (kullanıcının verdiği ad kullanılmaz)
        var dosyaAdi = Guid.NewGuid().ToString("N") + Path.GetExtension(foto.FileName).ToLowerInvariant();
        await using var akis = new FileStream(Path.Combine(klasor, dosyaAdi), FileMode.Create);
        await foto.CopyToAsync(akis);
        return "/uploads/hayvanlar/" + dosyaAdi;
    }

    private void FotoSil(string? yol)
    {
        if (string.IsNullOrEmpty(yol)) return;
        var tamYol = Path.Combine(_env.WebRootPath, yol.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (System.IO.File.Exists(tamYol)) System.IO.File.Delete(tamYol);
    }

    // Listele
    public async Task<IActionResult> Index()
    {
        var liste = await ErisilebilenHayvanlar()
            .Include(h => h.Sahip)
            .AsNoTracking()
            .OrderBy(h => h.Ad)
            .ToListAsync();
        return View(liste);
    }

    // Detay (aşı geçmişiyle birlikte)
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var hayvan = await ErisilebilenHayvanlar()
            .Include(h => h.Sahip)
            .Include(h => h.AsiKayitlari)
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();

        return View(hayvan);
    }

    // Ekle
    public IActionResult Create()
    {
        return View(new EvcilHayvan { DogumTarihi = DateTime.Today });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan hayvan, IFormFile? foto)
    {
        var fotoHata = FotoHatasi(foto);
        if (fotoHata != null) ModelState.AddModelError("foto", fotoHata);

        if (!ModelState.IsValid) return View(hayvan);

        hayvan.SahipId = KullaniciId; // sahip formdan değil, giriş yapan kullanıcıdan
        if (foto != null && foto.Length > 0)
            hayvan.FotoYolu = await FotoKaydet(foto);

        _db.EvcilHayvanlar.Add(hayvan);
        await _db.SaveChangesAsync();

        TempData["Basari"] = "Evcil hayvan eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // Düzenle
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var hayvan = await ErisilebilenHayvanlar().AsNoTracking().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();

        return View(hayvan);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id, [Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan model, IFormFile? foto)
    {
        if (id != model.Id) return NotFound();

        var hayvan = await ErisilebilenHayvanlar().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();

        var fotoHata = FotoHatasi(foto);
        if (fotoHata != null) ModelState.AddModelError("foto", fotoHata);

        if (!ModelState.IsValid)
        {
            model.FotoYolu = hayvan.FotoYolu;
            return View(model);
        }

        // Sadece izin verilen alanları kopyalıyoruz (SahipId asla değişmez)
        hayvan.Ad = model.Ad;
        hayvan.Tur = model.Tur;
        hayvan.Irk = model.Irk;
        hayvan.DogumTarihi = model.DogumTarihi;
        hayvan.Kilo = model.Kilo;

        string? eskiFoto = null;
        if (foto != null && foto.Length > 0)
        {
            eskiFoto = hayvan.FotoYolu;
            hayvan.FotoYolu = await FotoKaydet(foto);
        }

        await _db.SaveChangesAsync();
        FotoSil(eskiFoto);

        TempData["Basari"] = "Evcil hayvan güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // Sil
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var hayvan = await ErisilebilenHayvanlar().AsNoTracking().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();

        return View(hayvan);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hayvan = await ErisilebilenHayvanlar()
            .Include(h => h.AsiKayitlari)
            .Include(h => h.Randevular)
            .FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();

        if (hayvan.Randevular.Any())
        {
            TempData["Hata"] = "Bu hayvanın randevuları olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            _db.AsiKayitlari.RemoveRange(hayvan.AsiKayitlari);
            _db.EvcilHayvanlar.Remove(hayvan);
            await _db.SaveChangesAsync();
            FotoSil(hayvan.FotoYolu);
            TempData["Basari"] = "Evcil hayvan silindi.";
        }
        catch (DbUpdateException)
        {
            TempData["Hata"] = "Evcil hayvan silinemedi.";
        }

        return RedirectToAction(nameof(Index));
    }
}