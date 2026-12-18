using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

[ApiController]
[Route("api/veterinerler")]
[AllowAnonymous]
public class VeterinerlerApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IRandevuService _randevu;

    public VeterinerlerApiController(ApplicationDbContext db, IRandevuService randevu)
    {
        _db = db;
        _randevu = randevu;
    }

    // GET api/veterinerler?hizmetId=1&uzmanlik=Cerrahi&klinikId=1
    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> Listele(int? hizmetId, string? uzmanlik, int? klinikId)
    {
        var sorgu = _db.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .AsNoTracking()
            .AsQueryable();

        if (hizmetId != null)
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId.Value));
        if (!string.IsNullOrWhiteSpace(uzmanlik))
            sorgu = sorgu.Where(v => v.Uzmanliklar.Any(u => u.Ad.Contains(uzmanlik)));
        if (klinikId != null)
            sorgu = sorgu.Where(v => v.KlinikId == klinikId.Value);

        var liste = await sorgu.OrderBy(v => v.AdSoyad).ToListAsync();
        return Ok(liste.Select(v => v.ToDto()).ToList());
    }

    // GET api/veterinerler/3
    [HttpGet("{id:int}")]
    public async Task<ActionResult<VeterinerDto>> Getir(int id)
    {
        var vet = await _db.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == id);
        if (vet == null) return NotFound(new ApiHataDto("Veteriner bulunamadı."));
        return Ok(vet.ToDto());
    }

    // GET api/veterinerler/musait?hizmetId=1&tarih=2026-12-21
    // Belirli bir tarihte belirli bir hizmet için müsait veterinerler (RandevuService kullanır)
    [HttpGet("musait")]
    public async Task<ActionResult<List<MusaitVeterinerDto>>> Musait(int hizmetId, DateTime? tarih)
    {
        if (tarih == null)
            return BadRequest(new ApiHataDto("tarih parametresi zorunludur (yyyy-MM-dd)."));
        if (tarih.Value.Date < DateTime.Today)
            return BadRequest(new ApiHataDto("Geçmiş bir tarih sorgulanamaz."));
        if (!await _db.Hizmetler.AnyAsync(h => h.Id == hizmetId))
            return NotFound(new ApiHataDto("Hizmet bulunamadı."));

        var slotlar = await _randevu.UygunSaatleriGetirAsync(hizmetId, tarih.Value);

        var sonuc = slotlar
            .GroupBy(s => new { s.VeterinerId, s.VeterinerAdi })
            .Select(g => new MusaitVeterinerDto(
                g.Key.VeterinerId,
                g.Key.VeterinerAdi,
                g.Count(),
                g.Select(s => new UygunSaatDto(s.Baslangic, s.Bitis)).ToList()))
            .ToList();

        return Ok(sonuc);
    }
}