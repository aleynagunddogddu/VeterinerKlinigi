using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Models;

// Randevu alma sayfasının verisi: seçimler + bulunan uygun saatler
public class RandevuOlusturViewModel
{
    public int? EvcilHayvanId { get; set; }
    public int? HizmetId { get; set; }
    public DateTime? Tarih { get; set; }

    public List<EvcilHayvan> Hayvanlar { get; set; } = new();
    public List<Hizmet> Hizmetler { get; set; } = new();

    // null: henüz arama yapılmadı, boş liste: uygun saat yok
    public List<UygunSlot>? Slotlar { get; set; }
    public string? Uyari { get; set; }
}