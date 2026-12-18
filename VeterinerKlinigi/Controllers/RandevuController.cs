using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = $"{SeedData.UyeRol},{SeedData.AdminRol},{SeedData.VeterinerRol}")]
public class RandevuController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IRandevuService _randevu;

    public RandevuController(ApplicationDbContext db, IRandevuService randevu)
    {
        _db = db;
        _randevu = randevu;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool Admin => User.IsInRole(SeedData.AdminRol);
    private bool Vet => User.IsInRole(SeedData.VeterinerRol);

    // Randevularım (Üye: kendi, Veteriner: kendi hastaları, Admin: hepsi)
    public async Task<IActionResult> Index()
    {
        var liste = await _randevu.ListeleAsync(KullaniciId, Admin, Vet);
        return View(liste);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var randevu = await _randevu.GetirAsync(id.Value, KullaniciId, Admin, Vet);
        if (randevu == null) return NotFound();
        return View(randevu);
    }

    private async Task ListeleriDoldur(RandevuOlusturViewModel model)
    {
        var hayvanlar = _db.EvcilHayvanlar.AsNoTracking();
        if (!Admin) hayvanlar = hayvanlar.Where(h => h.SahipId == KullaniciId);
        model.Hayvanlar = await hayvanlar.OrderBy(h => h.Ad).ToListAsync();
        model.Hizmetler = await _db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
    }

    // Randevu al: 1) hayvan + hizmet + tarih seç  2) uygun saatler listelenir  3) saate tıkla
    [Authorize(Roles = $"{SeedData.UyeRol},{SeedData.AdminRol}")]
    public async Task<IActionResult> Create(int? evcilHayvanId, int? hizmetId, DateTime? tarih)
    {
        var model = new RandevuOlusturViewModel
        {
            EvcilHayvanId = evcilHayvanId,
            HizmetId = hizmetId,
            Tarih = tarih
        };
        await ListeleriDoldur(model);

        if (evcilHayvanId != null && hizmetId != null && tarih != null)
        {
            // Başkasının hayvanıyla arama yapılamaz
            if (!model.Hayvanlar.Any(h => h.Id == evcilHayvanId)) return NotFound();

            if (tarih.Value.Date < DateTime.Today)
                model.Uyari = "Geçmiş bir tarih seçemezsiniz.";
            else
                model.Slotlar = await _randevu.UygunSaatleriGetirAsync(hizmetId.Value, tarih.Value);
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{SeedData.UyeRol},{SeedData.AdminRol}")]
    public async Task<IActionResult> Create(int evcilHayvanId, int hizmetId, int veterinerId, DateTime baslangic)
    {
        var sonuc = await _randevu.OlusturAsync(evcilHayvanId, hizmetId, veterinerId, baslangic, KullaniciId, Admin);

        if (sonuc.Bulunamadi) return NotFound();

        if (!sonuc.Basarili)
        {
            TempData["Hata"] = sonuc.Hata;
            return RedirectToAction(nameof(Create), new
            {
                evcilHayvanId,
                hizmetId,
                tarih = baslangic.Date.ToString("yyyy-MM-dd")
            });
        }

        TempData["Basari"] = "Randevu talebiniz alındı. Onay bekleniyor.";
        return RedirectToAction(nameof(Index));
    }

    // Onayla / Reddet / Tamamla / İptal (yetki kuralları serviste)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DurumDegistir(int id, RandevuDurumu durum)
    {
        var sonuc = await _randevu.DurumDegistirAsync(id, durum, KullaniciId, Admin, Vet);
        if (sonuc.Bulunamadi) return NotFound();

        if (sonuc.Basarili) TempData["Basari"] = "Randevu durumu güncellendi.";
        else TempData["Hata"] = sonuc.Hata;

        return RedirectToAction(nameof(Index));
    }

    // Muayene notu (Veteriner/Admin)
    [Authorize(Roles = $"{SeedData.AdminRol},{SeedData.VeterinerRol}")]
    public async Task<IActionResult> Not(int? id)
    {
        if (id == null) return NotFound();
        var randevu = await _randevu.GetirAsync(id.Value, KullaniciId, Admin, Vet);
        if (randevu == null) return NotFound();
        return View(randevu);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{SeedData.AdminRol},{SeedData.VeterinerRol}")]
    public async Task<IActionResult> Not(int id, string? muayeneNotu)
    {
        var sonuc = await _randevu.MuayeneNotuKaydetAsync(id, muayeneNotu, KullaniciId, Admin, Vet);
        if (sonuc.Bulunamadi) return NotFound();

        if (!sonuc.Basarili)
        {
            TempData["Hata"] = sonuc.Hata;
            return RedirectToAction(nameof(Not), new { id });
        }

        TempData["Basari"] = "Muayene notu kaydedildi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // Sil (sadece Admin): randevuyu veritabanından kalıcı olarak siler
    [Authorize(Roles = SeedData.AdminRol)]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var randevu = await _randevu.GetirAsync(id.Value, KullaniciId, Admin, Vet);
        if (randevu == null) return NotFound();
        return View(randevu);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = SeedData.AdminRol)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var randevu = await _db.Randevular.FindAsync(id);
        if (randevu == null) return NotFound();

        _db.Randevular.Remove(randevu);
        await _db.SaveChangesAsync();

        TempData["Basari"] = "Randevu silindi.";
        return RedirectToAction(nameof(Index));
    }
}