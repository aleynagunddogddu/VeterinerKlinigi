# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci No:** B241210054
- **Ad Soyad:** Aleyna Gündoğdu
- **Ders Grubu:** 1.Öğretim - A Grubu
- **GitHub:** https://github.com/aleynagunddogddu/VeterinerKlinigi

## Proje Hakkında
ASP.NET Core MVC (.NET 10) ile geliştirilen bu uygulama; veteriner kliniğinin hizmetlerini,
hekimlerin uzmanlık alanlarını, evcil hayvanların aşı ve muayene geçmişini ve randevuları yönetir.
REST API ve yapay zekâ asistanlarının 
kullanabileceği bir MCP sunucusu içerir.

## Nasıl Çalıştırılır
1. .NET 10 SDK kurulu olmalıdır.
2. Depoyu klonlayın: `git clone https://github.com/aleynagunddogddu/VeterinerKlinigi.git`
3. Klasöre girin: `cd VeterinerKlinigi`
4. Uygulamayı çalıştırın: `dotnet run --project VeterinerKlinigi`
5. Terminalde yazan adresi (örn. `http://localhost:5136`) tarayıcıda açın.

Veritabanı (SQLite) ilk çalıştırmada otomatik oluşturulur ve örnek veriler eklenir.

**Admin hesabı:** `b241210054@sakarya.edu.tr` / `sau`

## Geliştirme Durumu
- [x] Veritabanı modelleri (Code First, migration)
- [x] Roller (Admin, Veteriner, Üye) ve admin hesabı
- [x] Üye kayıt ve giriş sayfaları
- [x] Klinik ve Hizmet CRUD (Admin)
- [ ] Veteriner, Evcil Hayvan, Aşı ve Randevu ekranları
- [ ] REST API
- [ ] MCP sunucusu
- [ ] 

- [ ] Hataları düzeltme
- [ ] Tasarımı değiştirme

## Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    KLINIK ||--o{ HIZMET : sunar
    KLINIK ||--o{ VETERINER : calistirir
    VETERINER }o--o{ UZMANLIK : sahiptir
    VETERINER }o--o{ HIZMET : verebilir
    VETERINER ||--o{ MUSAITLIK : tanimlar
    KULLANICI ||--o{ EVCIL_HAYVAN : sahiptir
    EVCIL_HAYVAN ||--o{ ASI_KAYDI : sahiptir
    EVCIL_HAYVAN ||--o{ RANDEVU : icin
    HIZMET ||--o{ RANDEVU : icin
    VETERINER ||--o{ RANDEVU : yapar
```

- Veteriner-Uzmanlık ve Veteriner-Hizmet ilişkileri çoktan çoğadır (ara tabloları EF Core oluşturur).
- Randevu kaydı, hizmetin süre ve ücretini randevu anındaki haliyle saklar.
- Randevusu olan evcil hayvan, hizmet ve veteriner silinemez (Restrict).

