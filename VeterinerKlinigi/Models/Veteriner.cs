using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Models;

public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    // Veterinerin sisteme giriş yapacağı Identity hesabı
    public string? UserId { get; set; }
    public IdentityUser? User { get; set; }

    // Çoktan çoğa ilişkiler (ara tabloyu EF Core kendisi oluşturur)
    public ICollection<Uzmanlik> Uzmanliklar { get; set; } = new List<Uzmanlik>();
    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();

    public ICollection<VeterinerMusaitlik> Musaitlikler { get; set; } = new List<VeterinerMusaitlik>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}