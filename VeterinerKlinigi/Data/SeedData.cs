using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

// Uygulama ilk çalıştığında roller, admin hesabı ve örnek verileri oluşturur.
public static class SeedData
{
    public const string AdminRol = "Admin";
    public const string VeterinerRol = "Veteriner";
    public const string UyeRol = "Uye";

    // Ödevde istenen admin hesabı
    public const string AdminEposta = "b241210054@sakarya.edu.tr";
    public const string AdminSifre = "sau";

    public static async Task InitializeAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();

        // Veritabanı yoksa oluşturur, bekleyen migration varsa uygular
        await db.Database.MigrateAsync();

        // 1) Roller
        foreach (var rol in new[] { AdminRol, VeterinerRol, UyeRol })
        {
            if (!await roleManager.RoleExistsAsync(rol))
                await roleManager.CreateAsync(new IdentityRole(rol));
        }

        // 2) Admin hesabı
        var admin = await userManager.FindByEmailAsync(AdminEposta);
        if (admin == null)
        {
            admin = new IdentityUser
            {
                UserName = AdminEposta,
                Email = AdminEposta,
                EmailConfirmed = true
            };
            // "sau" varsayılan şifre kuralını sağlamadığı için CreateAsync(user, sifre) yerine
            // şifre özetini kendimiz üretip yazıyoruz.
            admin.PasswordHash = userManager.PasswordHasher.HashPassword(admin, AdminSifre);
            await userManager.CreateAsync(admin);
        }
        if (!await userManager.IsInRoleAsync(admin, AdminRol))
            await userManager.AddToRoleAsync(admin, AdminRol);

        // 3) Örnek klinik
        if (!await db.Klinikler.AnyAsync())
        {
            db.Klinikler.Add(new Klinik
            {
                Ad = "Pati Veteriner Kliniği",
                Adres = "Serdivan, Sakarya",
                Telefon = "0264 000 00 00",
                AcilisSaati = new TimeSpan(9, 0, 0),
                KapanisSaati = new TimeSpan(18, 0, 0)
            });
            await db.SaveChangesAsync();
        }

        // 4) Uzmanlık alanları
        if (!await db.Uzmanliklar.AnyAsync())
        {
            db.Uzmanliklar.AddRange(
                new Uzmanlik { Ad = "Küçük Hayvan" },
                new Uzmanlik { Ad = "Egzotik Hayvan" },
                new Uzmanlik { Ad = "Cerrahi" },
                new Uzmanlik { Ad = "Dermatoloji" });
            await db.SaveChangesAsync();
        }

        // 5) Örnek hizmetler (ücretler örnektir)
        if (!await db.Hizmetler.AnyAsync())
        {
            var klinik = await db.Klinikler.FirstAsync();
            db.Hizmetler.AddRange(
                new Hizmet { Ad = "Muayene", SureDakika = 30, Ucret = 500, KlinikId = klinik.Id },
                new Hizmet { Ad = "Aşı", SureDakika = 15, Ucret = 300, KlinikId = klinik.Id },
                new Hizmet { Ad = "Kısırlaştırma", SureDakika = 90, Ucret = 2500, KlinikId = klinik.Id },
                new Hizmet { Ad = "Diş Temizliği", SureDakika = 60, Ucret = 1200, KlinikId = klinik.Id },
                new Hizmet { Ad = "Tıraş ve Bakım", SureDakika = 45, Ucret = 600, KlinikId = klinik.Id });
            await db.SaveChangesAsync();
        }
    }
}