using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

// Veteriner düzenleme formu
public class VeterinerFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }

    // Seçilen uzmanlık ve hizmetlerin Id'leri (onay kutularından gelir)
    public List<int> UzmanlikIdleri { get; set; } = new();
    public List<int> HizmetIdleri { get; set; } = new();
}

// Yeni veteriner formu: ayrıca giriş hesabı bilgileri ister
public class VeterinerCreateViewModel : VeterinerFormViewModel
{
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "Giriş E-postası")]
    public string Eposta { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = string.Empty;
}