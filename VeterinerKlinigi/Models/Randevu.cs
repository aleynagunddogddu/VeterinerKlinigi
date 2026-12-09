using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VeterinerKlinigi.Models;

public class Randevu
{
    public int Id { get; set; }

    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [DataType(DataType.DateTime)]
    [Display(Name = "Başlangıç")]
    public DateTime Baslangic { get; set; }

    // Aşağıdaki alanları kullanıcı değil servis katmanı doldurur (BindNever).
    // Süre ve ücret, randevu anındaki değerlerin kopyasıdır: hizmet fiyatı sonradan değişse de
    // eski randevunun ücreti değişmez.
    [BindNever]
    [Display(Name = "Bitiş")]
    public DateTime Bitis { get; set; }

    [BindNever]
    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; }

    [BindNever]
    [DataType(DataType.Currency)]
    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    [BindNever]
    [Display(Name = "Durum")]
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(2000, ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
    [Display(Name = "Muayene Notu")]
    public string? MuayeneNotu { get; set; }

    [BindNever]
    [Display(Name = "Oluşturulma")]
    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
}