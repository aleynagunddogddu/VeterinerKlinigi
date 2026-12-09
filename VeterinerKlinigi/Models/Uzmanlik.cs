using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class Uzmanlik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Uzmanlık adı zorunludur.")]
    [StringLength(80, ErrorMessage = "Uzmanlık adı en fazla 80 karakter olabilir.")]
    [Display(Name = "Uzmanlık Alanı")]
    public string Ad { get; set; } = string.Empty;

    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}