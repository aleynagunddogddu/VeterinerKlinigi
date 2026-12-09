using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class Klinik : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Klinik adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Klinik Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres zorunludur.")]
    [StringLength(250, ErrorMessage = "Adres en fazla 250 karakter olabilir.")]
    public string Adres { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon zorunludur.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    public string Telefon { get; set; } = string.Empty;

    [DataType(DataType.Time)]
    [Display(Name = "Açılış Saati")]
    public TimeSpan AcilisSaati { get; set; } = new TimeSpan(9, 0, 0);

    [DataType(DataType.Time)]
    [Display(Name = "Kapanış Saati")]
    public TimeSpan KapanisSaati { get; set; } = new TimeSpan(18, 0, 0);

    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();

    // Sunucu tarafı özel doğrulama: kapanış, açılıştan sonra olmalı
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (KapanisSaati <= AcilisSaati)
        {
            yield return new ValidationResult(
                "Kapanış saati açılış saatinden sonra olmalıdır.",
                new[] { nameof(KapanisSaati) });
        }
    }
}