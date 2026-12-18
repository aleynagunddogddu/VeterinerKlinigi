using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers.Api;

[ApiController]
[Route("api/evcilhayvanlar")]
[Authorize(Roles = $"{SeedData.UyeRol},{SeedData.AdminRol}")]
public class EvcilHayvanlarApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public EvcilHayvanlarApiController(ApplicationDbContext db)
    {
        _db = db;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // Üye sadece kendi hayvanlarını, Admin hepsini görür
    private IQueryable<EvcilHayvan> ErisilebilenHayvanlar()
    {
        var sorgu = _db.EvcilHayvanlar.AsQueryable();
        if (!User.IsInRole(SeedData.AdminRol))
            sorgu = sorgu.Where(h => h.SahipId == KullaniciId);
        return sorgu;
    }

    // GET api/evcilhayvanlar?tur=Kedi
    [HttpGet]
    public async Task<ActionResult<List<EvcilHayvanDto>>> Listele(string? tur)
    {
        var sorgu = ErisilebilenHayvanlar().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(tur))
            sorgu = sorgu.Where(h => h.Tur == tur);

        var liste = await sorgu.OrderBy(h => h.Ad).ToListAsync();
        return Ok(liste.Select(h => h.ToDto()).ToList());
    }

    // GET api/evcilhayvanlar/1/asilar  -> aşı geçmişi + yaklaşan dozlar
    [HttpGet("{id:int}/asilar")]
    public async Task<ActionResult<AsiGecmisiDto>> Asilar(int id)
    {
        var hayvan = await ErisilebilenHayvanlar()
            .Include(h => h.AsiKayitlari)
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound(new ApiHataDto("Evcil hayvan bulunamadı."));

        var bugun = DateTime.Today;

        var gecmis = hayvan.AsiKayitlari
            .OrderByDescending(a => a.YapildigiTarih)
            .Select(a => a.ToDto())
            .ToList();

        var yaklasan = hayvan.AsiKayitlari
            .Where(a => a.SonrakiDozTarihi != null && a.SonrakiDozTarihi.Value.Date >= bugun)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(a => a.ToDto())
            .ToList();

        return Ok(new AsiGecmisiDto(hayvan.Id, hayvan.Ad, gecmis, yaklasan));
    }
}