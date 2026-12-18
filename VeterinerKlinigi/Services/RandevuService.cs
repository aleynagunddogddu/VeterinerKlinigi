using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

// Uygun bir saat dilimi (uygun_saatler sonucu)
public record UygunSlot(int VeterinerId, string VeterinerAdi, DateTime Baslangic, DateTime Bitis);

// Servis işlemlerinin sonucu: başarılı mı, hata mesajı, bulunamadı mı
public class RandevuSonuc
{
    public bool Basarili { get; init; }
    public string? Hata { get; init; }
    public bool Bulunamadi { get; init; }
    public Randevu? Randevu { get; init; }

    public static RandevuSonuc Tamam(Randevu randevu) => new() { Basarili = true, Randevu = randevu };
    public static RandevuSonuc Hatali(string hata) => new() { Hata = hata };
    public static RandevuSonuc BulunamadiSonucu() => new() { Bulunamadi = true, Hata = "Kayıt bulunamadı." };
}

public interface IRandevuService
{
    Task<List<UygunSlot>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih, int? veterinerId = null);
    Task<RandevuSonuc> OlusturAsync(int evcilHayvanId, int hizmetId, int veterinerId, DateTime baslangic, string kullaniciId, bool admin);
    Task<List<Randevu>> ListeleAsync(string kullaniciId, bool admin, bool veteriner);
    Task<Randevu?> GetirAsync(int id, string kullaniciId, bool admin, bool veteriner);
    Task<RandevuSonuc> DurumDegistirAsync(int id, RandevuDurumu yeniDurum, string kullaniciId, bool admin, bool veteriner);
    Task<RandevuSonuc> MuayeneNotuKaydetAsync(int id, string? muayeneNotu, string kullaniciId, bool admin, bool veteriner);
}

// MVC, REST API ve MCP sunucusu aynı iş kurallarını bu sınıftan kullanır.
public class RandevuService : IRandevuService
{
    // Çakışma hesabında sadece bu durumlar saati doldurur (reddedilen/iptal edilen saat boşalır)
    private static readonly RandevuDurumu[] AktifDurumlar = { RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi };
    private const int AdimDakika = 30; // uygun saatler 30 dakikalık adımlarla listelenir

    private readonly ApplicationDbContext _db;

    public RandevuService(ApplicationDbContext db)
    {
        _db = db;
    }

    // İki zaman aralığı çakışır mı? (A.baş < B.bit ve A.bit > B.baş)
    private static bool Cakisir(Randevu mevcut, DateTime baslangic, DateTime bitis)
        => mevcut.Baslangic < bitis && mevcut.Bitis > baslangic;

    // Kullanıcının görebildiği randevular: Admin hepsi, Veteriner kendi hastaları, Üye kendi hayvanlarınınkiler
    private IQueryable<Randevu> Erisilebilir(string kullaniciId, bool admin, bool veteriner)
    {
        var sorgu = _db.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .AsQueryable();

        if (admin) return sorgu;
        if (veteriner) return sorgu.Where(r => r.Veteriner!.UserId == kullaniciId);
        return sorgu.Where(r => r.EvcilHayvan!.SahipId == kullaniciId);
    }

    public async Task<List<Randevu>> ListeleAsync(string kullaniciId, bool admin, bool veteriner)
    {
        return await Erisilebilir(kullaniciId, admin, veteriner)
            .AsNoTracking()
            .OrderByDescending(r => r.Baslangic)
            .ToListAsync();
    }

    public async Task<Randevu?> GetirAsync(int id, string kullaniciId, bool admin, bool veteriner)
    {
        return await Erisilebilir(kullaniciId, admin, veteriner)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    // Seçilen hizmet ve gün için, tüm uygun veteriner/saat kombinasyonlarını döndürür
    public async Task<List<UygunSlot>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih, int? veterinerId = null)
    {
        var sonuc = new List<UygunSlot>();

        var hizmet = await _db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet == null) return sonuc;

        var klinik = await _db.Klinikler.AsNoTracking().FirstOrDefaultAsync(k => k.Id == hizmet.KlinikId);
        if (klinik == null) return sonuc;

        var gun = tarih.Date;
        if (gun < DateTime.Today) return sonuc;
        var gunSonu = gun.AddDays(1);

        // Bu hizmeti veren veterinerler (isteğe bağlı olarak tek veteriner)
        var veterinerler = await _db.Veterinerler
            .Include(v => v.Musaitlikler)
            .AsNoTracking()
            .Where(v => v.KlinikId == hizmet.KlinikId
                        && v.Hizmetler.Any(h => h.Id == hizmetId)
                        && (veterinerId == null || v.Id == veterinerId))
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        // O günün randevuları: durum ve saat karşılaştırmalarını bellekte yapıyoruz
        var gunRandevulari = await _db.Randevular
            .AsNoTracking()
            .Where(r => r.Baslangic >= gun && r.Baslangic < gunSonu)
            .ToListAsync();
        var aktif = gunRandevulari.Where(r => AktifDurumlar.Contains(r.Durum)).ToList();

        var sure = TimeSpan.FromMinutes(hizmet.SureDakika);
        var adim = TimeSpan.FromMinutes(AdimDakika);

        foreach (var vet in veterinerler)
        {
            var vetRandevulari = aktif.Where(r => r.VeterinerId == vet.Id).ToList();

            var musaitlikler = vet.Musaitlikler
                .Where(m => m.Gun == gun.DayOfWeek)
                .OrderBy(m => m.BaslangicSaati);

            foreach (var m in musaitlikler)
            {
                // Müsaitlik aralığı klinik çalışma saatleriyle kesiştirilir
                var bas = m.BaslangicSaati < klinik.AcilisSaati ? klinik.AcilisSaati : m.BaslangicSaati;
                var bit = m.BitisSaati > klinik.KapanisSaati ? klinik.KapanisSaati : m.BitisSaati;

                for (var t = bas; t + sure <= bit; t += adim)
                {
                    var b = gun + t;
                    var e = b + sure;

                    if (b <= DateTime.Now) continue; // geçmiş saat
                    if (vetRandevulari.Any(r => Cakisir(r, b, e))) continue; // dolu

                    sonuc.Add(new UygunSlot(vet.Id, vet.AdSoyad, b, e));
                }
            }
        }

        return sonuc;
    }

    // Randevu oluşturur: tüm iş kuralları burada kontrol edilir
    public async Task<RandevuSonuc> OlusturAsync(
        int evcilHayvanId, int hizmetId, int veterinerId, DateTime baslangic, string kullaniciId, bool admin)
    {
        // 1) Hayvan bu kullanıcıya mı ait? (Admin hepsine erişir)
        var hayvan = await _db.EvcilHayvanlar.AsNoTracking().FirstOrDefaultAsync(h => h.Id == evcilHayvanId);
        if (hayvan == null || (!admin && hayvan.SahipId != kullaniciId))
            return RandevuSonuc.BulunamadiSonucu();

        var hizmet = await _db.Hizmetler.Include(h => h.Klinik).AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet == null) return RandevuSonuc.Hatali("Hizmet bulunamadı.");

        var vet = await _db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (vet == null) return RandevuSonuc.Hatali("Veteriner bulunamadı.");

        // 2) Veteriner bu hizmeti veriyor mu, aynı klinikte mi?
        if (!vet.Hizmetler.Any(h => h.Id == hizmetId))
            return RandevuSonuc.Hatali("Seçilen veteriner bu hizmeti vermiyor.");
        if (vet.KlinikId != hizmet.KlinikId)
            return RandevuSonuc.Hatali("Veteriner ve hizmet farklı kliniklere ait.");

        // 3) Zaman kontrolleri (saniyeleri at, geçmiş zamanı reddet)
        baslangic = baslangic.AddTicks(-(baslangic.Ticks % TimeSpan.TicksPerMinute));
        if (baslangic <= DateTime.Now)
            return RandevuSonuc.Hatali("Geçmiş bir zamana randevu alınamaz.");

        var bitis = baslangic.AddMinutes(hizmet.SureDakika); // hizmet süresi bitişi belirler
        if (bitis.Date != baslangic.Date)
            return RandevuSonuc.Hatali("Randevu aynı gün içinde bitmelidir.");

        // 4) Klinik çalışma saatleri
        var klinik = hizmet.Klinik;
        if (klinik != null && (baslangic.TimeOfDay < klinik.AcilisSaati || bitis.TimeOfDay > klinik.KapanisSaati))
        {
            return RandevuSonuc.Hatali(
                $"Randevu klinik çalışma saatleri içinde olmalıdır ({klinik.AcilisSaati:hh\\:mm} - {klinik.KapanisSaati:hh\\:mm}).");
        }

        // 5) Veterinerin o gün müsaitlik aralığı randevunun tamamını kapsıyor mu?
        var musait = vet.Musaitlikler.Any(m =>
            m.Gun == baslangic.DayOfWeek
            && m.BaslangicSaati <= baslangic.TimeOfDay
            && m.BitisSaati >= bitis.TimeOfDay);
        if (!musait)
            return RandevuSonuc.Hatali("Veteriner seçilen gün ve saat aralığında müsait değil.");

        // 6) Çakışma kontrolü: hem veteriner hem hayvan için, hizmet süresi dahil
        var gunBasi = baslangic.Date;
        var gunSonu = gunBasi.AddDays(1);
        var gunRandevulari = await _db.Randevular
            .AsNoTracking()
            .Where(r => r.Baslangic >= gunBasi && r.Baslangic < gunSonu
                        && (r.VeterinerId == veterinerId || r.EvcilHayvanId == evcilHayvanId))
            .ToListAsync();
        var aktif = gunRandevulari.Where(r => AktifDurumlar.Contains(r.Durum)).ToList();

        if (aktif.Any(r => r.VeterinerId == veterinerId && Cakisir(r, baslangic, bitis)))
            return RandevuSonuc.Hatali("Seçilen saatte veterinerin başka bir randevusu var.");
        if (aktif.Any(r => r.EvcilHayvanId == evcilHayvanId && Cakisir(r, baslangic, bitis)))
            return RandevuSonuc.Hatali("Bu evcil hayvanın aynı saat aralığında başka bir randevusu var.");

        // 7) Kaydet: süre ve ücret randevu anındaki değerlerin kopyasıdır
        var randevu = new Randevu
        {
            EvcilHayvanId = evcilHayvanId,
            HizmetId = hizmetId,
            VeterinerId = veterinerId,
            Baslangic = baslangic,
            Bitis = bitis,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor,
            OlusturmaTarihi = DateTime.Now
        };
        _db.Randevular.Add(randevu);
        await _db.SaveChangesAsync();

        return RandevuSonuc.Tamam(randevu);
    }

    // Onayla / Reddet / Tamamla / İptal Et
    public async Task<RandevuSonuc> DurumDegistirAsync(
        int id, RandevuDurumu yeniDurum, string kullaniciId, bool admin, bool veteriner)
    {
        var randevu = await Erisilebilir(kullaniciId, admin, veteriner).FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null) return RandevuSonuc.BulunamadiSonucu();

        // Üye sadece kendi randevusunu iptal edebilir
        if (!admin && !veteriner && yeniDurum != RandevuDurumu.IptalEdildi)
            return RandevuSonuc.Hatali("Üyeler yalnızca randevularını iptal edebilir.");

        // Geçerli durum geçişleri
        var gecerli = yeniDurum switch
        {
            RandevuDurumu.Onaylandi or RandevuDurumu.Reddedildi => randevu.Durum == RandevuDurumu.Bekliyor,
            RandevuDurumu.Tamamlandi => randevu.Durum == RandevuDurumu.Onaylandi,
            RandevuDurumu.IptalEdildi => randevu.Durum is RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi,
            _ => false
        };
        if (!gecerli)
            return RandevuSonuc.Hatali($"Bu randevu '{randevu.Durum}' durumundayken bu işlem yapılamaz.");

        randevu.Durum = yeniDurum;
        await _db.SaveChangesAsync();
        return RandevuSonuc.Tamam(randevu);
    }

    // Veteriner/Admin tamamlanmış randevuya muayene notu yazar
    public async Task<RandevuSonuc> MuayeneNotuKaydetAsync(
        int id, string? muayeneNotu, string kullaniciId, bool admin, bool veteriner)
    {
        if (!admin && !veteriner)
            return RandevuSonuc.Hatali("Muayene notunu yalnızca veteriner veya yönetici yazabilir.");

        var randevu = await Erisilebilir(kullaniciId, admin, veteriner).FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null) return RandevuSonuc.BulunamadiSonucu();

        if (randevu.Durum != RandevuDurumu.Tamamlandi)
            return RandevuSonuc.Hatali("Muayene notu yalnızca tamamlanan randevulara yazılabilir.");

        if (muayeneNotu != null && muayeneNotu.Length > 2000)
            return RandevuSonuc.Hatali("Muayene notu en fazla 2000 karakter olabilir.");

        randevu.MuayeneNotu = string.IsNullOrWhiteSpace(muayeneNotu) ? null : muayeneNotu.Trim();
        await _db.SaveChangesAsync();
        return RandevuSonuc.Tamam(randevu);
    }
}