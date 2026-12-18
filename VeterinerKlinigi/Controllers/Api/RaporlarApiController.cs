using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers.Api;

[ApiController]
[Route("api/raporlar")]
[Authorize(Roles = SeedData.AdminRol)]
public class RaporlarApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public RaporlarApiController(ApplicationDbContext db)
    {
        _db = db;
    }

    // GET api/raporlar/hizmetler?baslangic=2026-12-01&bitis=2026-12-31
    // Hizmet türüne göre randevu sayısı ve gelir (gelir = onaylanan + tamamlanan randevuların ücreti)
    [HttpGet("hizmetler")]
    public async Task<ActionResult<List<HizmetRaporDto>>> HizmetOzeti(DateTime? baslangic, DateTime? bitis)
    {
        if (baslangic != null && bitis != null && bitis.Value.Date < baslangic.Value.Date)
            return BadRequest(new ApiHataDto("bitis tarihi baslangic tarihinden önce olamaz."));

        var sorgu = _db.Randevular.Include(r => r.Hizmet).AsNoTracking().AsQueryable();

        if (baslangic != null)
        {
            var bas = baslangic.Value.Date;
            sorgu = sorgu.Where(r => r.Baslangic >= bas);
        }
        if (bitis != null)
        {
            var son = bitis.Value.Date.AddDays(1);
            sorgu = sorgu.Where(r => r.Baslangic < son);
        }

        var randevular = await sorgu.ToListAsync();

        // Gruplama ve decimal toplamı bellekte (SQLite decimal Sum desteklemez)
        var rapor = randevular
            .GroupBy(r => new { r.HizmetId, Ad = r.Hizmet?.Ad ?? "?" })
            .Select(g => new HizmetRaporDto(
                g.Key.HizmetId,
                g.Key.Ad,
                g.Count(),
                g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                g.Where(r => r.Durum is RandevuDurumu.Onaylandi or RandevuDurumu.Tamamlandi).Sum(r => r.Ucret)))
            .OrderByDescending(x => x.ToplamGelir)
            .ToList();

        return Ok(rapor);
    }
}