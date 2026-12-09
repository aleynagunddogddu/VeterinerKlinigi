using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

public class ApplicationDbContext : IdentityDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Uzmanlik> Uzmanliklar => Set<Uzmanlik>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<VeterinerMusaitlik> VeterinerMusaitlikleri => Set<VeterinerMusaitlik>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Para ve kilo alanlarının hassasiyeti
        builder.Entity<Hizmet>().Property(h => h.Ucret).HasPrecision(18, 2);
        builder.Entity<Randevu>().Property(r => r.Ucret).HasPrecision(18, 2);
        builder.Entity<EvcilHayvan>().Property(e => e.Kilo).HasPrecision(6, 2);

        // Silme davranışı Restrict: bağlı kayıtlar varken ana kayıt silinemez,
        // böylece randevu geçmişi yanlışlıkla kaybolmaz.
        builder.Entity<Hizmet>()
            .HasOne(h => h.Klinik).WithMany(k => k.Hizmetler)
            .HasForeignKey(h => h.KlinikId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Veteriner>()
            .HasOne(v => v.Klinik).WithMany(k => k.Veterinerler)
            .HasForeignKey(v => v.KlinikId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Veteriner>()
            .HasOne(v => v.User).WithMany()
            .HasForeignKey(v => v.UserId).OnDelete(DeleteBehavior.SetNull);

        builder.Entity<EvcilHayvan>()
            .HasOne(e => e.Sahip).WithMany()
            .HasForeignKey(e => e.SahipId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(r => r.EvcilHayvan).WithMany(e => e.Randevular)
            .HasForeignKey(r => r.EvcilHayvanId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(r => r.Hizmet).WithMany(h => h.Randevular)
            .HasForeignKey(r => r.HizmetId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(r => r.Veteriner).WithMany(v => v.Randevular)
            .HasForeignKey(r => r.VeterinerId).OnDelete(DeleteBehavior.Restrict);

        // Çakışma kontrolü "bu veterinerin bu saatteki randevuları" sorgusuyla yapılacak, hızlı olsun
        builder.Entity<Randevu>().HasIndex(r => new { r.VeterinerId, r.Baslangic });
    }
}