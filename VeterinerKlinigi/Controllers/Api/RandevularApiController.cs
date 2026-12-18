using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

[ApiController]
[Route("api/randevular")]
[Authorize(Roles = $"{SeedData.UyeRol},{SeedData.AdminRol},{SeedData.VeterinerRol}")]
public class RandevularApiController : ControllerBase
{
    private readonly IRandevuService _randevu;

    public RandevularApiController(IRandevuService randevu)
    {
        _randevu = randevu;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool Admin => User.IsInRole(SeedData.AdminRol);
    private bool Vet => User.IsInRole(SeedData.VeterinerRol);

    // GET api/randevular?durum=Bekliyor&baslangic=2026-12-01&bitis=2026-12-31
    [HttpGet]
    public async Task<ActionResult<List<RandevuDto>>> Listele(
        RandevuDurumu? durum, DateTime? baslangic, DateTime? bitis, int? evcilHayvanId)
    {
        if (baslangic != null && bitis != null && bitis.Value.Date < baslangic.Value.Date)
            return BadRequest(new ApiHataDto("bitis tarihi baslangic tarihinden önce olamaz."));

        // Yetki filtresi serviste: kullanıcı sadece görebildiği randevuları alır
        IEnumerable<Randevu> liste = await _randevu.ListeleAsync(KullaniciId, Admin, Vet);

        // LINQ ile ek filtreler
        if (durum != null)
            liste = liste.Where(r => r.Durum == durum.Value);
        if (evcilHayvanId != null)
            liste = liste.Where(r => r.EvcilHayvanId == evcilHayvanId.Value);
        if (baslangic != null)
            liste = liste.Where(r => r.Baslangic >= baslangic.Value.Date);
        if (bitis != null)
            liste = liste.Where(r => r.Baslangic < bitis.Value.Date.AddDays(1));

        return Ok(liste.Select(r => r.ToDto()).ToList());
    }

    // GET api/randevular/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var randevu = await _randevu.GetirAsync(id, KullaniciId, Admin, Vet);
        if (randevu == null) return NotFound(new ApiHataDto("Randevu bulunamadı."));
        return Ok(randevu.ToDto());
    }

    // POST api/randevular   -> 201 Created / 400 Bad Request / 404 Not Found
    [HttpPost]
    [Authorize(Roles = $"{SeedData.UyeRol},{SeedData.AdminRol}")]
    public async Task<ActionResult<RandevuDto>> Olustur([FromBody] RandevuOlusturDto dto)
    {
        // [ApiController] model doğrulaması başarısızsa otomatik 400 döner
        var sonuc = await _randevu.OlusturAsync(
            dto.EvcilHayvanId, dto.HizmetId, dto.VeterinerId, dto.Baslangic!.Value, KullaniciId, Admin);

        if (sonuc.Bulunamadi) return NotFound(new ApiHataDto("Evcil hayvan bulunamadı."));
        if (!sonuc.Basarili) return BadRequest(new ApiHataDto(sonuc.Hata!));

        var kayit = await _randevu.GetirAsync(sonuc.Randevu!.Id, KullaniciId, Admin, Vet);
        return CreatedAtAction(nameof(Getir), new { id = kayit!.Id }, kayit.ToDto());
    }

    // PATCH api/randevular/5/durum   gövde: { "durum": "Onaylandi" }
    [HttpPatch("{id:int}/durum")]
    public async Task<ActionResult<RandevuDto>> DurumGuncelle(int id, [FromBody] DurumGuncelleDto dto)
    {
        var sonuc = await _randevu.DurumDegistirAsync(id, dto.Durum!.Value, KullaniciId, Admin, Vet);

        if (sonuc.Bulunamadi) return NotFound(new ApiHataDto("Randevu bulunamadı."));
        if (!sonuc.Basarili) return BadRequest(new ApiHataDto(sonuc.Hata!));

        var kayit = await _randevu.GetirAsync(id, KullaniciId, Admin, Vet);
        return Ok(kayit!.ToDto());
    }
}