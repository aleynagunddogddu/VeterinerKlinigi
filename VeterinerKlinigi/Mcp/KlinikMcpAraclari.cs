using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Mcp;

// MCP araçları. Randevu işlemleri MVC ve REST API ile aynı RandevuService'i kullanır.
// Kullanıcı, isteğin içindeki token'dan belirlenir; her araç sadece o kullanıcının verisini döndürür.
[McpServerToolType]
public class KlinikMcpAraclari
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");
    private static readonly string[] TarihSaatFormatlari =
        { "yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss" };

    private readonly ApplicationDbContext _db;
    private readonly IRandevuService _randevu;
    private readonly IHttpContextAccessor _http;

    public KlinikMcpAraclari(ApplicationDbContext db, IRandevuService randevu, IHttpContextAccessor http)
    {
        _db = db;
        _randevu = randevu;
        _http = http;
    }

    // Token'dan gelen kullanıcı bilgileri
    private ClaimsPrincipal Kullanici => _http.HttpContext?.User ?? new ClaimsPrincipal();
    private string KullaniciId => Kullanici.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    private bool Admin => Kullanici.IsInRole(SeedData.AdminRol);
    private bool Vet => Kullanici.IsInRole(SeedData.VeterinerRol);

    private static object Hata(string mesaj) => new { hata = mesaj };

    private static object RandevuOzeti(Randevu r) => new
    {
        id = r.Id,
        hayvan = r.EvcilHayvan?.Ad,
        hizmet = r.Hizmet?.Ad,
        veteriner = r.Veteriner?.AdSoyad,
        baslangic = r.Baslangic.ToString("yyyy-MM-dd HH:mm"),
        bitis = r.Bitis.ToString("yyyy-MM-dd HH:mm"),
        ucret = r.Ucret,
        durum = r.Durum.ToString(),
        muayeneNotu = r.MuayeneNotu
    };

    // Kullanıcıya ait (Admin ise tüm) hayvanlar arasında ada göre arama
    private async Task<List<EvcilHayvan>> HayvanlariBul(string hayvanAdi, bool asilarlaBirlikte)
    {
        var sorgu = _db.EvcilHayvanlar.AsNoTracking().AsQueryable();
        if (asilarlaBirlikte) sorgu = sorgu.Include(h => h.AsiKayitlari);
        if (!Admin) sorgu = sorgu.Where(h => h.SahipId == KullaniciId);

        var hayvanlar = await sorgu.ToListAsync();
        return hayvanlar
            .Where(h => string.Compare(h.Ad.Trim(), hayvanAdi.Trim(), Tr, CompareOptions.IgnoreCase) == 0)
            .ToList();
    }

    [McpServerTool(Name = "hizmetleri_listele")]
    [Description("Kliniğin sunduğu hizmetleri id, süre (dakika) ve ücretleriyle listeler. Diğer araçlarda kullanılacak hizmetId buradan alınır.")]
    public async Task<object> HizmetleriListele()
    {
        var liste = await _db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
        return liste.Select(h => new { id = h.Id, ad = h.Ad, sureDakika = h.SureDakika, ucret = h.Ucret }).ToList();
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Belirli bir hizmet ve tarih için, o hizmeti veren veterinerlerin boş randevu saatlerini listeler.")]
    public async Task<object> UygunSaatler(
        [Description("Hizmetin id'si (hizmetleri_listele aracından alınır)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde. Örnek: 2026-12-21")] string tarih)
    {
        if (!DateTime.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return Hata("Tarih yyyy-MM-dd biçiminde olmalıdır. Örnek: 2026-12-21");
        if (gun.Date < DateTime.Today)
            return Hata("Geçmiş bir tarih sorgulanamaz.");

        var hizmet = await _db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet == null)
            return Hata("Hizmet bulunamadı. hizmetleri_listele aracıyla geçerli id'leri görebilirsiniz.");

        // MVC ve API ile aynı servis
        var slotlar = await _randevu.UygunSaatleriGetirAsync(hizmetId, gun);

        return new
        {
            hizmet = hizmet.Ad,
            tarih = gun.ToString("yyyy-MM-dd"),
            sureDakika = hizmet.SureDakika,
            veterinerler = slotlar
                .GroupBy(s => new { s.VeterinerId, s.VeterinerAdi })
                .Select(g => new
                {
                    veterinerId = g.Key.VeterinerId,
                    veterinerAdi = g.Key.VeterinerAdi,
                    uygunSaatler = g.Select(s => s.Baslangic.ToString("HH:mm")).ToList()
                })
                .ToList()
        };
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Kullanıcının evcil hayvanının aşı geçmişini ve yaklaşan aşı dozlarını getirir. Sadece kullanıcının kendi hayvanlarına erişilebilir.")]
    public async Task<object> AsiTakvimi(
        [Description("Evcil hayvanın adı. Örnek: Pamuk")] string hayvanAdi)
    {
        if (string.IsNullOrWhiteSpace(hayvanAdi))
            return Hata("Hayvan adı boş olamaz.");

        var hayvanlar = await HayvanlariBul(hayvanAdi, asilarlaBirlikte: true);
        if (!hayvanlar.Any())
            return Hata("Bu isimde size ait bir evcil hayvan bulunamadı.");

        var bugun = DateTime.Today;
        return hayvanlar.Select(h => new
        {
            hayvanId = h.Id,
            hayvan = h.Ad,
            tur = h.Tur,
            gecmis = h.AsiKayitlari
                .OrderByDescending(a => a.YapildigiTarih)
                .Select(a => new
                {
                    asi = a.AsiAdi,
                    yapildigiTarih = a.YapildigiTarih.ToString("yyyy-MM-dd"),
                    sonrakiDoz = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd")
                })
                .ToList(),
            yaklasanDozlar = h.AsiKayitlari
                .Where(a => a.SonrakiDozTarihi != null && a.SonrakiDozTarihi.Value.Date >= bugun)
                .OrderBy(a => a.SonrakiDozTarihi)
                .Select(a => new
                {
                    asi = a.AsiAdi,
                    tarih = a.SonrakiDozTarihi!.Value.ToString("yyyy-MM-dd"),
                    kalanGun = (a.SonrakiDozTarihi!.Value.Date - bugun).Days
                })
                .ToList()
        }).ToList();
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Kullanıcının evcil hayvanı için randevu oluşturur (yazma işlemi). Randevu 'Bekliyor' durumunda açılır. Önce uygun_saatler ile boş bir saat seçilmelidir.")]
    public async Task<object> RandevuOlustur(
        [Description("Evcil hayvanın adı. Örnek: Pamuk")] string hayvanAdi,
        [Description("Hizmetin id'si")] int hizmetId,
        [Description("Veterinerin id'si (uygun_saatler sonucundan)")] int veterinerId,
        [Description("Başlangıç tarihi ve saati, yyyy-MM-ddTHH:mm biçiminde. Örnek: 2026-12-21T15:00")] string baslangic)
    {
        if (Vet && !Admin)
            return Hata("Veterinerler bu araçla randevu oluşturamaz.");

        if (!DateTime.TryParseExact(baslangic, TarihSaatFormatlari, CultureInfo.InvariantCulture, DateTimeStyles.None, out var bas))
            return Hata("Başlangıç yyyy-MM-ddTHH:mm biçiminde olmalıdır. Örnek: 2026-12-21T15:00");

        var hayvanlar = await HayvanlariBul(hayvanAdi ?? string.Empty, asilarlaBirlikte: false);
        if (!hayvanlar.Any())
            return Hata("Bu isimde size ait bir evcil hayvan bulunamadı.");
        if (hayvanlar.Count > 1)
            return Hata("Bu isimde birden fazla hayvan var, lütfen web arayüzünden randevu alın.");

        // Tüm iş kuralları (müsaitlik, klinik saatleri, süre dahil çakışma, sahiplik) serviste
        var sonuc = await _randevu.OlusturAsync(
            hayvanlar[0].Id, hizmetId, veterinerId, bas, KullaniciId, Admin);

        if (sonuc.Bulunamadi) return Hata("Evcil hayvan bulunamadı.");
        if (!sonuc.Basarili) return Hata(sonuc.Hata ?? "Randevu oluşturulamadı.");

        var kayit = await _randevu.GetirAsync(sonuc.Randevu!.Id, KullaniciId, Admin, Vet);
        return new
        {
            mesaj = "Randevu oluşturuldu, klinik onayı bekleniyor.",
            randevu = kayit == null ? null : RandevuOzeti(kayit)
        };
    }

    [McpServerTool(Name = "randevularim")]
    [Description("Kullanıcının randevularını listeler. İsteğe bağlı olarak duruma göre filtreler.")]
    public async Task<object> Randevularim(
        [Description("İsteğe bağlı durum filtresi: Bekliyor, Onaylandi, Reddedildi, Tamamlandi, IptalEdildi")] string? durum = null)
    {
        IEnumerable<Randevu> liste = await _randevu.ListeleAsync(KullaniciId, Admin, Vet);

        if (!string.IsNullOrWhiteSpace(durum))
        {
            if (!Enum.TryParse<RandevuDurumu>(durum, ignoreCase: true, out var d))
                return Hata("Geçersiz durum. Geçerli değerler: Bekliyor, Onaylandi, Reddedildi, Tamamlandi, IptalEdildi");
            liste = liste.Where(r => r.Durum == d);
        }

        return liste.Select(RandevuOzeti).ToList();
    }
}