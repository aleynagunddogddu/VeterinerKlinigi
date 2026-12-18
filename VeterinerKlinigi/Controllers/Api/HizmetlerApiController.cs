using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;

namespace VeterinerKlinigi.Controllers.Api;

[ApiController]
[Route("api/hizmetler")]
[AllowAnonymous]
public class HizmetlerApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public HizmetlerApiController(ApplicationDbContext db)
    {
        _db = db;
    }

    // GET api/hizmetler?ara=aşı&maxSure=60&maxUcret=1000
    [HttpGet]
    public async Task<ActionResult<List<HizmetDto>>> Listele(string? ara, int? maxSure, decimal? maxUcret)
    {
        if (maxSure is <= 0 || maxUcret is < 0)
            return BadRequest(new ApiHataDto("Filtre değerleri pozitif olmalıdır."));

        // LINQ ile filtreleme (veritabanında)
        var sorgu = _db.Hizmetler.Include(h => h.Klinik).AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(ara))
            sorgu = sorgu.Where(h => h.Ad.Contains(ara));
        if (maxSure != null)
            sorgu = sorgu.Where(h => h.SureDakika <= maxSure.Value);

        var liste = await sorgu.OrderBy(h => h.Ad).ToListAsync();

        // SQLite decimal karşılaştırmayı desteklemediği için ücret filtresi bellekte
        if (maxUcret != null)
            liste = liste.Where(h => h.Ucret <= maxUcret.Value).ToList();

        return Ok(liste.Select(h => h.ToDto()).ToList());
    }

    // GET api/hizmetler/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<HizmetDto>> Getir(int id)
    {
        var hizmet = await _db.Hizmetler.Include(h => h.Klinik).AsNoTracking().FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet == null) return NotFound(new ApiHataDto("Hizmet bulunamadı."));
        return Ok(hizmet.ToDto());
    }
}