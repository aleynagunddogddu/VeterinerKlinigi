using System.ComponentModel.DataAnnotations;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Dtos;

// DTO: API'nin dışarıya verdiği veri şekli. Veritabanı modelini (ör. SahipId) doğrudan dışarı açmayız.

public record HizmetDto(int Id, string Ad, string? Aciklama, int SureDakika, decimal Ucret, string? KlinikAdi);

public record VeterinerDto(int Id, string AdSoyad, string? KlinikAdi, List<string> Uzmanliklar, List<string> Hizmetler);

public record UygunSaatDto(DateTime Baslangic, DateTime Bitis);

public record MusaitVeterinerDto(int VeterinerId, string VeterinerAdi, int UygunSaatSayisi, List<UygunSaatDto> UygunSaatler);

public record EvcilHayvanDto(int Id, string Ad, string Tur, string Irk, DateTime DogumTarihi, decimal Kilo);

public record AsiDto(int Id, string AsiAdi, DateTime YapildigiTarih, DateTime? SonrakiDozTarihi);

public record AsiGecmisiDto(int EvcilHayvanId, string HayvanAdi, List<AsiDto> Gecmis, List<AsiDto> YaklasanDozlar);

public record RandevuDto(
    int Id, int EvcilHayvanId, string? HayvanAdi, int HizmetId, string? HizmetAdi,
    int VeterinerId, string? VeterinerAdi, DateTime Baslangic, DateTime Bitis,
    int SureDakika, decimal Ucret, RandevuDurumu Durum, string? MuayeneNotu);

public record HizmetRaporDto(int HizmetId, string HizmetAdi, int RandevuSayisi, int TamamlananSayisi, decimal ToplamGelir);

public record ApiHataDto(string Hata);

// POST /api/randevular gövdesi
public class RandevuOlusturDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir evcil hayvan seçiniz.")]
    public int EvcilHayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hizmet seçiniz.")]
    public int HizmetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner seçiniz.")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Başlangıç zamanı zorunludur.")]
    public DateTime? Baslangic { get; set; }
}

// PATCH /api/randevular/{id}/durum gövdesi
public class DurumGuncelleDto
{
    [Required(ErrorMessage = "Durum zorunludur.")]
    public RandevuDurumu? Durum { get; set; }
}

// Model -> DTO dönüşümleri
public static class DtoDonusturucu
{
    public static HizmetDto ToDto(this Hizmet h) =>
        new(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret, h.Klinik?.Ad);

    public static EvcilHayvanDto ToDto(this EvcilHayvan h) =>
        new(h.Id, h.Ad, h.Tur, h.Irk, h.DogumTarihi, h.Kilo);

    public static AsiDto ToDto(this AsiKaydi a) =>
        new(a.Id, a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi);

    public static VeterinerDto ToDto(this Veteriner v) =>
        new(v.Id, v.AdSoyad, v.Klinik?.Ad,
            v.Uzmanliklar.Select(u => u.Ad).OrderBy(x => x).ToList(),
            v.Hizmetler.Select(h => h.Ad).OrderBy(x => x).ToList());

    public static RandevuDto ToDto(this Randevu r) =>
        new(r.Id, r.EvcilHayvanId, r.EvcilHayvan?.Ad, r.HizmetId, r.Hizmet?.Ad,
            r.VeterinerId, r.Veteriner?.AdSoyad, r.Baslangic, r.Bitis,
            r.SureDakika, r.Ucret, r.Durum, r.MuayeneNotu);
}