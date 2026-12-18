# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci No:** B241210054
- **Ad Soyad:** Aleyna Gündoğdu
- **Ders Grubu:** 1.Öğretim - A Grubu
- **GitHub:** https://github.com/aleynagunddogddu/VeterinerKlinigi

## Proje Hakkında
ASP.NET Core MVC (.NET 10) ile geliştirilen bu uygulama; veteriner kliniğinin hizmetlerini,
hekimlerin uzmanlık alanlarını ve çalışma saatlerini, evcil hayvanların aşı ve muayene geçmişini
ve randevuları yönetir. Sistem; web arayüzü, REST API ve yapay zekâ asistanlarının kullanabileceği
bir MCP sunucusu olmak üzere üç arayüz sunar. Üç arayüz de randevu kuralları için aynı servis
katmanını (`RandevuService`) kullanır.

### Öne Çıkan Özellikler
- **Roller:** Admin, Veteriner ve Üye. Her rol yalnızca yetkili olduğu sayfaları görür.
- **Klinik ve hizmet yönetimi:** Çalışma saatleri, hizmetlerin süresi ve ücreti.
- **Veteriner yönetimi:** Uzmanlık alanları, verebildiği hizmetler, haftalık müsaitlik saatleri.
  Admin yeni veteriner eklediğinde veterinerin giriş hesabı da oluşturulur.
- **Evcil hayvan ve aşı takibi:** Üye birden fazla hayvan ekleyebilir (tür, ırk, doğum tarihi,
  kilo, isteğe bağlı fotoğraf). Aşı kayıtlarında sonraki doz tarihi tutulur, yaklaşan dozlar işaretlenir.
- **Randevu sistemi:** Üye hayvan, hizmet ve tarih seçer; sistem müsait veteriner ve saatleri listeler.
  Çakışma kontrolü hizmet süresini hesaba katar. Randevu "Bekliyor" durumunda açılır,
  Admin veya ilgili veteriner onaylar/reddeder, tamamlanan randevuya muayene notu yazılır.
- **REST API:** DTO kullanır, LINQ ile filtreleme yapar, doğru HTTP durum kodlarını döndürür.
- **MCP sunucusu:** Token ile korunur, 5 araç sunar (biri veritabanına yazar).

### Kullanılan Teknolojiler
ASP.NET Core MVC (.NET 10), Entity Framework Core (Code First + Migration), SQLite,
ASP.NET Core Identity (roller, çerez ve bearer token girişi), Bootstrap 5,
jQuery Validation (istemci tarafı doğrulama), ModelContextProtocol.AspNetCore.

## Nasıl Çalıştırılır
1. .NET 10 SDK kurulu olmalıdır.
2. Depoyu klonlayın: `git clone https://github.com/aleynagunddogddu/VeterinerKlinigi.git`
3. Klasöre girin: `cd VeterinerKlinigi`
4. Uygulamayı çalıştırın: `dotnet run --project VeterinerKlinigi`
5. Terminalde yazan adresi (örn. `http://localhost:5136`) tarayıcıda açın.

Veritabanı (SQLite) ilk çalıştırmada otomatik oluşturulur; roller, admin hesabı, örnek klinik,
uzmanlıklar ve hizmetler eklenir.

**Admin hesabı:** `b241210054@sakarya.edu.tr` / `sau`

- **Üye hesabı:** "Üye Ol" sayfasından oluşturulur.
- **Veteriner hesabı:** Admin panelinde "Veterinerler → Yeni Veteriner" ile oluşturulur
  (e-posta ve şifre orada belirlenir).

## Geliştirme Durumu
- [x] Veritabanı modelleri (Code First, migration)
- [x] Roller (Admin, Veteriner, Üye) ve admin hesabı
- [x] Üye kayıt ve giriş sayfaları
- [x] Klinik ve Hizmet CRUD (Admin)
- [x] Veteriner, uzmanlık/hizmet ataması ve müsaitlik saatleri (Admin)
- [x] Evcil hayvan ve aşı kaydı CRUD (Üye), sahiplik kontrolü
- [x] Randevu sistemi (çakışma kontrolü, onay/red, muayene notu)
- [x] REST API (DTO, LINQ filtreleme, durum kodları)
- [x] MCP sunucusu (5 araç, token ile yetkilendirme)

## Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    KLINIK ||--o{ HIZMET : sunar
    KLINIK ||--o{ VETERINER : calistirir
    VETERINER }o--o{ UZMANLIK : sahiptir
    VETERINER }o--o{ HIZMET : verebilir
    VETERINER ||--o{ MUSAITLIK : tanimlar
    KULLANICI ||--o{ EVCIL_HAYVAN : sahiptir
    KULLANICI ||--o| VETERINER : giris_hesabi
    EVCIL_HAYVAN ||--o{ ASI_KAYDI : sahiptir
    EVCIL_HAYVAN ||--o{ RANDEVU : icin
    HIZMET ||--o{ RANDEVU : icin
    VETERINER ||--o{ RANDEVU : yapar

    KLINIK {
        int Id PK
        string Ad
        string Adres
        string Telefon
        time AcilisSaati
        time KapanisSaati
    }
    HIZMET {
        int Id PK
        string Ad
        int SureDakika
        decimal Ucret
        int KlinikId FK
    }
    UZMANLIK {
        int Id PK
        string Ad
    }
    VETERINER {
        int Id PK
        string AdSoyad
        int KlinikId FK
        string UserId FK
    }
    MUSAITLIK {
        int Id PK
        int VeterinerId FK
        int Gun
        time BaslangicSaati
        time BitisSaati
    }
    KULLANICI {
        string Id PK
        string Email
    }
    EVCIL_HAYVAN {
        int Id PK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
        string FotoYolu
        string SahipId FK
    }
    ASI_KAYDI {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi
    }
    RANDEVU {
        int Id PK
        int EvcilHayvanId FK
        int HizmetId FK
        int VeterinerId FK
        datetime Baslangic
        datetime Bitis
        int SureDakika
        decimal Ucret
        int Durum
        string MuayeneNotu
    }
```

- Veteriner-Uzmanlık ve Veteriner-Hizmet ilişkileri çoktan çoğadır (ara tabloları EF Core oluşturur).
- `KULLANICI`, ASP.NET Core Identity'nin kullanıcı tablosudur (AspNetUsers).
- Randevu kaydı, hizmetin süre ve ücretini randevu anındaki haliyle saklar; hizmet fiyatı
  sonradan değişse de eski randevu etkilenmez.
- Randevu durumları: Bekliyor, Onaylandı, Reddedildi, Tamamlandı, İptal Edildi.
- Randevusu olan evcil hayvan, hizmet ve veteriner silinemez (Restrict).

## İş Kuralları ve Güvenlik
- **Randevu çakışma kontrolü:** Bitiş = başlangıç + hizmet süresi. İki randevu
  `A.başlangıç < B.bitiş` ve `A.bitiş > B.başlangıç` ise çakışır. Aynı veterinerin ve aynı
  hayvanın çakışan randevusu engellenir. Reddedilen ve iptal edilen randevular saati boşaltır.
- **Randevu kontrolleri:** Veteriner seçilen hizmeti veriyor mu, saat klinik çalışma saatleri
  içinde mi, veterinerin o gün müsaitlik aralığı randevunun tamamını kapsıyor mu, geçmiş zaman mı.
- **Sahiplik kontrolü:** Üye yalnızca kendi hayvanlarını, aşılarını ve randevularını görür.
  URL'deki id değiştirilerek başka bir üyenin kaydı açılmak istenirse **404** döner.
  Veteriner yalnızca kendi randevularını yönetir.
- **Overposting koruması:** Formlarda `[Bind]` ve `[BindNever]` kullanılır; sahip, ücret, süre ve
  durum gibi alanlar formdan değil sunucudan atanır.
- **Doğrulama:** DataAnnotations ve `IValidatableObject` ile sunucu tarafı, jQuery Validation ile
  istemci tarafı doğrulama. Tüm POST formlarında antiforgery token.

## Ekran Görüntüleri

**Giriş sayfası**
![Giriş](docs/ekran-goruntuleri/giris.png)

**Admin paneli**
![Admin paneli](docs/ekran-goruntuleri/admin-panel.png)

**Veteriner yönetimi**
![Veterinerler](docs/ekran-goruntuleri/veterinerler.png)

**Evcil hayvan detayı ve aşı kayıtları**
![Evcil hayvan detayı](docs/ekran-goruntuleri/evcil-hayvan-detay.png)

**Randevu alma: müsait veteriner ve saatler**
![Randevu al](docs/ekran-goruntuleri/randevu-al.png)

**Randevu listesi: onay, red ve tamamlama**
![Randevular](docs/ekran-goruntuleri/randevular.png)

## REST API

Hizmet ve veteriner uç noktaları herkese açıktır. Kişisel verileri döndüren uç noktalar giriş
gerektirir (tarayıcıda oturum çerezi); giriş yoksa **401**, rol yetmiyorsa **403** döner.

| Metot | Adres | Yetki | Açıklama |
|---|---|---|---|
| GET | `/api/hizmetler?ara=&maxSure=&maxUcret=` | Herkes | Hizmetleri filtreleyerek listeler |
| GET | `/api/hizmetler/{id}` | Herkes | Tek hizmet (200 / 404) |
| GET | `/api/veterinerler?hizmetId=&uzmanlik=&klinikId=` | Herkes | Veterinerleri filtreleyerek listeler |
| GET | `/api/veterinerler/{id}` | Herkes | Tek veteriner (200 / 404) |
| GET | `/api/veterinerler/musait?hizmetId=&tarih=` | Herkes | Belirli tarihte, belirli hizmet için müsait veterinerler ve saatleri |
| GET | `/api/evcilhayvanlar?tur=` | Üye, Admin | Kullanıcının evcil hayvanları |
| GET | `/api/evcilhayvanlar/{id}/asilar` | Üye, Admin | Aşı geçmişi ve yaklaşan dozlar |
| GET | `/api/randevular?durum=&baslangic=&bitis=&evcilHayvanId=` | Giriş yapmış | Kullanıcının randevuları |
| GET | `/api/randevular/{id}` | Giriş yapmış | Tek randevu (200 / 404) |
| POST | `/api/randevular` | Üye, Admin | Randevu oluşturur (201 / 400 / 404) |
| PATCH | `/api/randevular/{id}/durum` | Giriş yapmış | Onayla / Reddet / Tamamla / İptal (200 / 400 / 404) |
| GET | `/api/raporlar/hizmetler?baslangic=&bitis=` | Admin | Hizmet türüne göre randevu sayısı ve gelir |
| POST | `/api/token` | Herkes | E-posta ve şifre ile erişim token'ı alır (MCP için) |

**HTTP durum kodları:** 200 başarılı, 201 kayıt oluşturuldu (`Location` başlığıyla),
400 doğrulama veya iş kuralı hatası, 401 giriş yok, 403 yetki yok, 404 kayıt bulunamadı
veya kullanıcıya ait değil.

### Örnek: Müsait veterinerler
`GET /api/veterinerler/musait?hizmetId=1&tarih=2026-12-21`
```json
[
  {
    "veterinerId": 1,
    "veterinerAdi": "Gökberk Tahtalı",
    "uygunSaatSayisi": 16,
    "uygunSaatler": [
      { "baslangic": "2026-12-21T09:00:00", "bitis": "2026-12-21T09:30:00" },
      { "baslangic": "2026-12-21T09:30:00", "bitis": "2026-12-21T10:00:00" }
    ]
  }
]
```
![API müsait veterinerler](docs/ekran-goruntuleri/api-musait.png)

### Örnek: Randevu oluşturma
`POST /api/randevular`
```json
{
  "evcilHayvanId": 1,
  "hizmetId": 1,
  "veterinerId": 1,
  "baslangic": "2026-12-21T14:00:00"
}
```
Yanıt: **201 Created**
```json
{
  "id": 1,
  "evcilHayvanId": 1,
  "hayvanAdi": "pamuk",
  "hizmetId": 1,
  "hizmetAdi": "Muayene",
  "veterinerId": 1,
  "veterinerAdi": "Gökberk Tahtalı",
  "baslangic": "2026-12-21T14:00:00",
  "bitis": "2026-12-21T14:30:00",
  "sureDakika": 30,
  "ucret": 500,
  "durum": "Bekliyor",
  "muayeneNotu": null
}
```
Aynı istek tekrar gönderilirse: **400 Bad Request**
```json
{ "hata": "Seçilen saatte veterinerin başka bir randevusu var." }
```
![API randevu oluşturma](docs/ekran-goruntuleri/api-post-201.png)

### Örnek: Hizmet raporu (Admin)
`GET /api/raporlar/hizmetler`
```json
[
  {
    "hizmetId": 1,
    "hizmetAdi": "Muayene",
    "randevuSayisi": 1,
    "tamamlananSayisi": 0,
    "toplamGelir": 0
  }
]
```
Gelir, onaylanan ve tamamlanan randevuların ücret toplamıdır.

![API rapor](docs/ekran-goruntuleri/api-rapor.png)

## MCP Sunucusu

Uygulama, `ModelContextProtocol.AspNetCore` paketiyle `/mcp` adresinde bir MCP sunucusu
(Streamable HTTP, stateless) çalıştırır. Araçlar, MVC ve REST API ile aynı `RandevuService`
servis katmanını kullanır.

| Araç | Tür | Açıklama |
|---|---|---|
| `hizmetleri_listele` | Okuma | Hizmetleri id, süre ve ücretleriyle listeler |
| `uygun_saatler(hizmetId, tarih)` | Okuma | Seçilen hizmet ve gün için veterinerlerin boş saatleri |
| `asi_takvimi(hayvanAdi)` | Okuma | Kullanıcının hayvanının aşı geçmişi ve yaklaşan dozları |
| `randevu_olustur(hayvanAdi, hizmetId, veterinerId, baslangic)` | **Yazma** | Randevu oluşturur ("Bekliyor" durumunda) |
| `randevularim(durum?)` | Okuma | Kullanıcının randevuları, isteğe bağlı durum filtresi |

### Yetkilendirme
- `/mcp` adresi yetkilendirme ile korunur; token olmadan bağlanılamaz (**401**).
- MCP istemcileri tarayıcı çerezi taşımadığı için ASP.NET Core Identity'nin bearer token
  özelliği kullanılır. Kullanıcı `POST /api/token` ile e-posta ve şifresini gönderip token alır,
  MCP istemcisi her istekte `Authorization: Bearer <token>` başlığını gönderir.
- Araçlar kullanıcıyı token'dan belirler ve **yalnızca o kullanıcının verilerini** döndürür.
  Başka bir üyenin hayvan adı yazılsa bile "bulunamadı" yanıtı alınır.

### MCP Inspector ile Test
1. Uygulamayı çalıştırın: `dotnet run --project VeterinerKlinigi`
2. Token alın (PowerShell):
   ```powershell
   $cevap = Invoke-RestMethod -Method Post -Uri http://localhost:5136/api/token -ContentType "application/json" -Body '{"eposta":"uye@ornek.com","sifre":"Sifre123!"}'
   $cevap.accessToken | Set-Clipboard
   ```
3. Inspector'ı başlatın: `npx @modelcontextprotocol/inspector`
4. Sunucu ekleyin: Transport `Streamable HTTP`, URL `http://localhost:5136/mcp`.
   Server Settings → Custom Headers: `Authorization` = `Bearer <token>`.
5. Bağlanın ve Tools sekmesinden araçları çalıştırın.

**Bağlantı ve araç listesi**

![MCP bağlantı](docs/ekran-goruntuleri/mcp-baglanti.png)
![MCP araçlar](docs/ekran-goruntuleri/mcp-araclar.png)

**`uygun_saatler` çağrısı**

![MCP uygun saatler](docs/ekran-goruntuleri/mcp-uygun-saatler.png)

**`randevu_olustur` çağrısı (yazma aracı)**

![MCP randevu oluştur](docs/ekran-goruntuleri/mcp-randevu-olustur.png)

**`asi_takvimi` çağrısı**

![MCP aşı takvimi](docs/ekran-goruntuleri/mcp-asi-takvimi.png)

## Proje Yapısı
```
VeterinerKlinigi/
├── Controllers/        MVC controller'ları (Klinik, Hizmet, Veteriner, Musaitlik,
│                       EvcilHayvan, AsiKaydi, Randevu, Admin, Account)
│   └── Api/            REST API controller'ları ve token uç noktası
├── Data/               DbContext, migration'lar, başlangıç verileri (SeedData)
├── Dtos/               API veri transfer nesneleri
├── Mcp/                MCP araçları (KlinikMcpAraclari)
├── Models/             Varlık sınıfları ve ViewModel'ler
├── Services/           RandevuService (MVC, API ve MCP'nin ortak iş kuralları)
├── Views/              Razor görünümleri
└── Program.cs          Servis kayıtları, kimlik doğrulama, MCP eşlemesi
```