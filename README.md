# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci No:** B241210107
- **Ad Soyad:** İrfan Külünkoğlu
- **Ders Grubu:** 1.Öğretim B Grubu
- **GitHub:** https://github.com/irfan-kulunkoglu/Veteriner-Klinik-Sistemi

## İçindekiler

1. [Proje Hakkında](#proje-hakkında)
2. [Kullanılan Teknolojiler](#kullanılan-teknolojiler)
3. [Kurulum ve Çalıştırma](#kurulum-ve-çalıştırma)
4. [Roller ve Yetkiler](#roller-ve-yetkiler)
5. [Randevu Kuralları](#randevu-kuralları)
6. [Mimari: Ortak Servis Katmanı](#mimari-ortak-servis-katmanı)
7. [ER Diyagramı](#er-diyagramı)
8. [Ekran Görüntüleri](#ekran-görüntüleri)
9. [REST API](#rest-api)
10. [MCP Sunucusu](#mcp-sunucusu)
11. [Proje Yapısı](#proje-yapısı)

## Proje Hakkında

ASP.NET Core MVC (.NET 10) ile geliştirilen bu uygulama bir veteriner kliniğinin günlük işlerini yönetir:

- **Hizmetler:** muayene, aşı, diş temizliği gibi hizmetler; her birinin süresi ve ücreti vardır.
- **Veterinerler:** uzmanlık alanları, verebildikleri hizmetler ve haftalık müsaitlik saatleri.
- **Çalışma saatleri:** kliniğin açık olduğu günler ve saatler. Hekim müsaitlikleri bu saatlerin dışına çıkamaz.
- **Evcil hayvanlar:** her üye kendi hayvanlarını (tür, ırk, doğum tarihi, kilo, isteğe bağlı fotoğraf) kaydeder.
- **Aşı takibi:** yapılan aşılar ve sonraki doz tarihleri; yaklaşan (30 gün içinde) ve geciken dozlar renkli etiketle gösterilir.
- **Randevu:** üye, hayvanı için hizmet ve hekim seçip randevu talep eder. Sistem hekimin müsaitliğini ve diğer randevularını hizmet süresiyle birlikte kontrol eder. Randevu "Bekliyor" olarak oluşur; Admin veya ilgili hekim onaylar ya da reddeder.
- **Muayene notu (hasta takibi):** randevu saati geldiğinde hekim muayene notunu girer ve randevu "Tamamlandı" olur. Notlar hayvanın sayfasında **Muayene Geçmişi** olarak listelenir.
- **REST API:** randevular, uygun saatler, aşı takvimi, hekimler ve ciro raporu JSON olarak sunulur.
- **MCP sunucusu:** bir yapay zekâ asistanı (MCP istemcisi) uygun saatleri sorgulayabilir, aşı takvimini getirebilir ve kullanıcı adına randevu talebi oluşturabilir.

## Kullanılan Teknolojiler

| Alan | Teknoloji |
|---|---|
| Uygulama | ASP.NET Core MVC, .NET 10 |
| Veritabanı | SQL Server LocalDB, Entity Framework Core 10 (Code First, Migration) |
| Kimlik / yetki | ASP.NET Core Identity (roller: Admin, Veteriner, Uye), çerez + bearer token |
| Arayüz | Razor görünümleri, Bootstrap 5, jQuery, jQuery Validation |
| MCP | `ModelContextProtocol.AspNetCore` 2.4.1 (Streamable HTTP) |
| Test aracı | MCP Inspector |

## Kurulum ve Çalıştırma

Gereksinimler: .NET 10 SDK ve SQL Server LocalDB (Visual Studio ile birlikte gelir).

```powershell
git clone https://github.com/irfan-kulunkoglu/Veteriner-Klinik-Sistemi.git
cd Veteriner-Klinik-Sistemi/VeterinerKlinik
dotnet run --launch-profile http         # http://localhost:5157
```

- Bağlantı dizesi `appsettings.json` içindedir ve Windows kimlik doğrulaması (`Trusted_Connection`) kullanır; depoda parola veya API anahtarı yoktur.
- Uygulama açılışta uygulanmamış migration'ları kendisi uygular (`Database.MigrateAsync`), ayrıca `dotnet ef database update` çalıştırmak gerekmez.
- İlk açılışta rolleri (Admin, Veteriner, Uye) ve Admin hesabını **seed** ile oluşturur. Hizmetleri, çalışma saatlerini ve hekimleri Admin panelden ekler.
- **Admin hesabı:** `b241210107@sakarya.edu.tr` / `sau`
- Veteriner hesaplarını Admin, hekim eklerken oluşturur. Hayvan sahipleri siteden **Üye Ol** ile kayıt olur ve otomatik olarak `Uye` rolünü alır.

## Roller ve Yetkiler

| İşlem | Admin | Veteriner | Üye |
|---|:-:|:-:|:-:|
| Hizmet, hekim, müsaitlik ve çalışma saati yönetimi | ✔ | | |
| Tüm evcil hayvanları görme | ✔ | ✔ | |
| Kendi hayvanlarını ekleme / düzenleme | | | ✔ |
| Aşı kaydı ekleme / düzenleme | ✔ | ✔ | |
| Randevu talep etme | | | ✔ (kendi hayvanına) |
| Randevu görme | tümü | kendisine alınanlar | kendi hayvanlarınınki |
| Randevu onaylama / reddetme | ✔ | kendi randevuları | |
| Muayene notu girme (randevuyu tamamlama) | | kendi randevuları | |
| Hizmet bazlı ciro raporu (API) | ✔ | | |

**Sahiplik kontrolü:** Her sorgu, kullanıcının görebileceği kayıtlarla sınırlanarak başlar (`GorulebilenHayvanlar`, `GorulebilenRandevular`). Bu yüzden bir üye adres çubuğunda id'yi değiştirerek başka bir üyenin hayvanını veya randevusunu açmaya çalışırsa **404 (bulunamadı)** alır. Aynı kural REST API ve MCP araçları için de geçerlidir.

## Randevu Kuralları

Bir randevu talebi, `RandevuServisi.UygunlukHatasiAsync` içinde sırayla şu kurallardan geçer. Kural sağlanmazsa kullanıcıya nedeni Türkçe olarak gösterilir:

1. Seçilen hekim bu hizmeti veriyor olmalı.
2. Randevu geçmiş bir zamana alınamaz.
3. Randevunun **tamamı** (başlangıç + hizmet süresi) hekimin o günkü müsaitlik aralığına sığmalı.
4. Hekimin başka bir randevusuyla çakışmamalı. İki aralık **A.başlangıç < B.bitiş ve B.başlangıç < A.bitiş** ise çakışır; bitiş = başlangıç + hizmet süresi. Reddedilen randevular saati meşgul etmez.
5. Aynı hayvanın aynı saatte başka bir randevusu olmamalı.

Durum akışı: **Bekliyor** → (Admin/hekim) **Onaylandı** veya **Reddedildi** → (hekim, randevu saati geldikten sonra muayene notuyla) **Tamamlandı**.

Randevu oluşturulurken hizmetin süresi ve ücreti randevuya **kopyalanır**; hizmetin fiyatı sonradan değişse de eski randevular ve ciro raporu etkilenmez.

## Mimari: Ortak Servis Katmanı

İş ve yetki kuralları controller'larda değil, servis sınıflarındadır. MVC sayfaları, REST API ve MCP araçları **aynı servis metodlarını** çağırır; böylece bir kural bir kez yazılır ve üç yerde aynı şekilde uygulanır.

```mermaid
flowchart LR
    Tarayici["Tarayıcı<br/>(Razor sayfaları)"] --> MVC["MVC Controller'lar"]
    Istemci["HTTP istemcisi"] --> API["REST API<br/>/api/..."]
    YZ["MCP istemcisi<br/>(ör. MCP Inspector)"] --> MCP["MCP sunucusu<br/>/mcp"]
    MVC --> S["Servis katmanı<br/>RandevuServisi<br/>AsiServisi<br/>EvcilHayvanServisi"]
    API --> S
    MCP --> S
    S --> DB[("ApplicationDbContext<br/>SQL Server LocalDB")]
```

Örnek: Randevu formundaki boş saat düğmeleri `GET /api/randevular/uygun-saatler` uç noktasından gelir; MCP'deki `uygun_saatler` aracı da aynı `RandevuServisi.UygunSaatlerAsync` metodunu kullanır.

## ER Diyagramı

Identity'nin kendi tablolarından (AspNetRoles, AspNetUserRoles vb.) yalnızca projeyle ilişkili olan `AspNetUsers` gösterilmiştir.

```mermaid
erDiagram
    AspNetUsers ||--o{ EvcilHayvan : "sahibidir"
    AspNetUsers |o--o| Veteriner : "giriş hesabı"
    Veteriner ||--o{ VeterinerMusaitlik : "müsaitlik saatleri"
    Veteriner ||--o{ HizmetVeteriner : "verebildiği"
    Hizmet ||--o{ HizmetVeteriner : "veren hekimler"
    EvcilHayvan ||--o{ AsiKaydi : "aşıları"
    EvcilHayvan ||--o{ Randevu : "randevuları"
    Hizmet ||--o{ Randevu : "hizmet"
    Veteriner ||--o{ Randevu : "hekim"

    AspNetUsers {
        string Id PK
        string Email
        string PasswordHash
    }
    Hizmet {
        int Id PK
        string Ad
        int SureDakika
        decimal Ucret
    }
    Veteriner {
        int Id PK
        string AdSoyad
        string UzmanlikAlanlari
        string KullaniciId FK "benzersiz, boş olabilir"
    }
    HizmetVeteriner {
        int HizmetlerId PK, FK
        int VeterinerlerId PK, FK
    }
    VeterinerMusaitlik {
        int Id PK
        int VeterinerId FK
        DayOfWeek Gun
        TimeOnly BaslangicSaati
        TimeOnly BitisSaati
    }
    CalismaSaati {
        int Id PK
        DayOfWeek Gun UK
        TimeOnly AcilisSaati
        TimeOnly KapanisSaati
    }
    EvcilHayvan {
        int Id PK
        string Ad
        string Tur
        string Irk "boş olabilir"
        DateOnly DogumTarihi
        decimal Kilo
        string FotografYolu "boş olabilir"
        string SahipId FK
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        DateOnly YapildigiTarih
        DateOnly SonrakiDozTarihi "boş olabilir"
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int HizmetId FK
        int VeterinerId FK
        DateTime BaslangicZamani
        int SureDakika "hizmetten kopyalanır"
        decimal Ucret "hizmetten kopyalanır"
        int Durum "0 Bekliyor, 1 Onaylandı, 2 Reddedildi, 3 Tamamlandı"
        string MuayeneNotu "boş olabilir"
        DateTime OlusturulmaTarihi
    }
```

**İlişki ve silme kuralları**

- Üye hesabı silinirse hayvanları, hayvan silinirse aşı kayıtları ve randevuları da silinir (cascade).
- Randevusu olan **hekim veya hizmet silinemez** (restrict): geçmiş randevular ve ciro raporu korunur.
- Veteriner ↔ Hizmet çoka-çok ilişkisi için EF Core `HizmetVeteriner` ara tablosunu kendisi oluşturur.
- Hekimin giriş hesabı silinirse hekim kaydı kalır, yalnızca hesap bağlantısı boşaltılır (set null).
- `CalismaSaati.Gun` benzersizdir: her gün için en fazla bir kayıt olabilir.

## Ekran Görüntüleri

**Ana sayfa:** giriş yapan kullanıcının rolüne göre ana işlem düğmesi değişir.

![Ana sayfa](docs/ekran-goruntuleri/01-ana-sayfa.png)

**Randevu alma:** hizmet ve gün seçilince boş saatler REST API'den gelir; bir saate tıklamak hekimi ve saati forma yazar.

![Randevu alma formu](docs/ekran-goruntuleri/02-randevu-al.png)

**Randevularım:** üye yalnızca kendi hayvanlarının randevularını ve durumlarını görür.

![Randevularım](docs/ekran-goruntuleri/03-randevularim.png)

**Hayvan detayı:** aşı kayıtları (sonraki doz etiketiyle) ve hekimlerin girdiği muayene geçmişi.

![Evcil hayvan detayı](docs/ekran-goruntuleri/04-hayvan-detay.png)

**Onay / ret:** bekleyen randevuyu Admin veya randevunun hekimi onaylar ya da reddeder.

![Randevu onay](docs/ekran-goruntuleri/05-randevu-onay.png)

**Veterinerler (Admin):** hekimler, uzmanlık alanları ve verebildikleri hizmetler.

![Veterinerler](docs/ekran-goruntuleri/06-veterinerler.png)

**Muayene notu (Veteriner):** not kaydedilince randevu "Tamamlandı" olur.

![Muayene notu](docs/ekran-goruntuleri/07-muayene-notu.png)

## REST API

- Tüm uçlar JSON döndürür ve veritabanı varlıkları yerine **DTO** (`Dtos/` klasörü) kullanır.
- Kimlik doğrulama sitedeki oturum çerezi ile yapılır. Giriş gerektiren bir uca oturumsuz istek **401**, yetkisiz rol **403** alır; API istekleri giriş sayfasına yönlendirilmez.
- Hatalar `{ "hata": "..." }` biçimindedir.

| Metot | Uç nokta | Yetki | Açıklama |
|---|---|---|---|
| GET | `/api/veterinerler?hizmetId=` | herkes | Hekimler; `hizmetId` verilirse o hizmeti verenler |
| GET | `/api/randevular/uygun-saatler?hizmetId=&tarih=` | herkes | O gün, o hizmet için boş saati olan hekimler ve boş saatleri |
| GET | `/api/randevular?durum=&baslangic=&bitis=` | giriş yapmış | Kullanıcının görebildiği randevular, isteğe bağlı filtrelerle |
| GET | `/api/randevular/{id}` | giriş yapmış | Tek randevu (görme yetkisi yoksa 404) |
| POST | `/api/randevular` | Üye | Randevu talebi oluşturur (201 veya nedenli 400) |
| DELETE | `/api/randevular/{id}` | giriş yapmış | Bekleyen randevuyu iptal (üye) / silme (Admin) |
| GET | `/api/evcil-hayvanlar` | giriş yapmış | Görülebilen evcil hayvanlar |
| GET | `/api/evcil-hayvanlar/{id}/asi-takvimi` | giriş yapmış | Aşı geçmişi ve yaklaşan / geciken dozlar |
| GET | `/api/raporlar/hizmetler?baslangic=&bitis=` | Admin | Hizmet türüne göre randevu sayıları ve ciro |
| POST | `/api/giris` | herkes | MCP için bearer token alır (aşağıya bakın) |

### LINQ ile filtreleme ve raporlama

- **Uygun saatler:** Bir sorgu o gün çalışan ve hizmeti veren hekimleri (yalnızca o günün müsaitlikleriyle, *filtreli Include*), ikinci sorgu bu hekimlerin o günkü dolu aralıklarını getirir. Ardından 15 dakikalık adımlarla, hizmet süresi sığan ve çakışmayan saatler bulunur.
- **Randevu listesi:** `durum`, `baslangic`, `bitis` filtreleri sorguya `Where` olarak eklenir; SQL tek seferde çalışır.
- **Ciro raporu:** `GroupBy` + koşullu `Count` / `Sum` SQL'de `GROUP BY` ve `SUM(CASE ...)`'e çevrilir. Ciroya yalnızca onaylanan ve tamamlanan randevular katılır.
- **Aşı takvimi:** Kayıtlar aşı adına göre gruplanır, her grubun en son kaydının sonraki doz tarihine kalan gün hesaplanır (Gecikti / Yaklaşıyor / Planlandı).

### Örnek istek ve cevaplar

**Uygun saatler**

```http
GET /api/randevular/uygun-saatler?hizmetId=1002&tarih=2026-12-22
```

```json
200 OK
{
  "hizmetId": 1002,
  "hizmetAdi": "Diş Temizliği",
  "sureDakika": 60,
  "tarih": "2026-12-22",
  "gun": "Salı",
  "hekimler": [
    { "veterinerId": 4002, "adSoyad": "Dr. Ayşe Yılmaz", "bosSaatler": ["09:00", "09:15", "09:30", "…", "15:45", "16:00"] },
    { "veterinerId": 4003, "adSoyad": "Dr. Mehmet Demir", "bosSaatler": ["09:00", "09:15", "…", "10:45", "11:00"] }
  ]
}
```

60 dakikalık hizmet için Dr. Mehmet Demir'in (09:00–12:00) son boş başlangıç saati 11:00'dir: hizmet süresi müsaitliğe sığmalıdır.

**Randevu oluşturma**

```http
POST /api/randevular
Content-Type: application/json

{ "evcilHayvanId": 1, "hizmetId": 1, "veterinerId": 4002, "baslangicZamani": "2026-12-21T10:00:00" }
```

```json
201 Created
Location: http://localhost:5157/api/randevular/4002

{
  "id": 4002,
  "evcilHayvan": "Pamuk",
  "hizmet": "Genel Muayene",
  "veteriner": "Dr. Ayşe Yılmaz",
  "baslangic": "2026-12-21T10:00:00",
  "bitis": "2026-12-21T10:30:00",
  "sureDakika": 30,
  "ucret": 450.50,
  "durum": "Bekliyor",
  "muayeneNotu": null
}
```

Aynı hekime çakışan bir saat istenirse:

```json
400 Bad Request
{ "hata": "Dr. Ayşe Yılmaz 10:00-10:30 arasında başka bir randevuda." }
```

**Filtreli randevu listesi**

```http
GET /api/randevular?durum=Onaylandi&baslangic=2026-12-21&bitis=2026-12-21
```

```json
200 OK
[
  {
    "id": 4002, "evcilHayvan": "Pamuk", "hizmet": "Genel Muayene", "veteriner": "Dr. Ayşe Yılmaz",
    "baslangic": "2026-12-21T10:00:00", "bitis": "2026-12-21T10:30:00",
    "sureDakika": 30, "ucret": 450.50, "durum": "Onaylandı", "muayeneNotu": null
  }
]
```

Hatalı istekler:

```json
GET /api/randevular?baslangic=2026-12-31&bitis=2026-12-01   →  400 { "hata": "Başlangıç tarihi bitiş tarihinden sonra olamaz." }
GET /api/randevular/99999                                   →  404 { "hata": "Randevu bulunamadı." }
```

**Aşı takvimi**

```http
GET /api/evcil-hayvanlar/1002/asi-takvimi
```

```json
200 OK
{
  "evcilHayvanId": 1002,
  "hayvanAdi": "Karabaş",
  "gecmis": [
    { "id": 1003, "asiAdi": "Kuduz", "yapildigiTarih": "2026-01-20", "sonrakiDozTarihi": "2027-01-20" },
    { "id": 1002, "asiAdi": "Karma Aşı (DHPPi)", "yapildigiTarih": "2025-12-10", "sonrakiDozTarihi": "2026-12-10" }
  ],
  "yaklasan": [
    { "asiAdi": "Karma Aşı (DHPPi)", "sonrakiDozTarihi": "2026-12-10", "kalanGun": -7, "durum": "Gecikti" },
    { "asiAdi": "Kuduz", "sonrakiDozTarihi": "2027-01-20", "kalanGun": 34, "durum": "Planlandı" }
  ]
}
```

**Hizmet bazlı ciro raporu (Admin)**

```http
GET /api/raporlar/hizmetler?baslangic=2026-12-01&bitis=2026-12-31
```

```json
200 OK
{
  "baslangic": "2026-12-01",
  "bitis": "2026-12-31",
  "toplamRandevu": 4,
  "toplamCiro": 901.00,
  "hizmetler": [
    { "hizmetId": 1, "hizmetAdi": "Genel Muayene", "randevuSayisi": 2, "bekleyenSayisi": 0, "onaylananSayisi": 1, "tamamlananSayisi": 1, "reddedilenSayisi": 0, "ciro": 901.00 },
    { "hizmetId": 1002, "hizmetAdi": "Diş Temizliği", "randevuSayisi": 1, "bekleyenSayisi": 1, "onaylananSayisi": 0, "tamamlananSayisi": 0, "reddedilenSayisi": 0, "ciro": 0.00 },
    { "hizmetId": 2, "hizmetAdi": "Kuduz Aşısı", "randevuSayisi": 1, "bekleyenSayisi": 0, "onaylananSayisi": 0, "tamamlananSayisi": 0, "reddedilenSayisi": 1, "ciro": 0.00 }
  ]
}
```

## MCP Sunucusu

MCP sunucusu aynı uygulamanın içinde, `/mcp` adresinde **Streamable HTTP** ile çalışır (`Mcp/KlinikAraclari.cs`). Araçlar REST API ile aynı servis metodlarını kullanır.

### Araçlar

| Araç | Tür | Parametreler | Ne yapar |
|---|---|---|---|
| `hizmetleri_listele` | okuma | – | Hizmetleri Id, ad, süre ve ücretleriyle listeler |
| `uygun_saatler` | okuma | `hizmetId`, `tarih` (yyyy-MM-dd) | O gün o hizmet için boş saati olan hekimleri ve boş saatleri döndürür |
| `asi_takvimi` | okuma | `hayvanAdi` | Hayvanın aşı geçmişini ve yaklaşan / geciken dozlarını döndürür |
| `randevu_olustur` | **yazma** | `hayvanAdi`, `hizmetId`, `veterinerId`, `baslangic` | "Bekliyor" durumunda randevu talebi oluşturur; uygun değilse **nedenini açıklayan hata** döner |

### Güvenlik

- `/mcp` uç noktası **yetkilendirme ister**: yalnızca geçerli bir **bearer token** kabul edilir; token yoksa 401 döner. Sitenin oturum çerezi bu uçta geçerli değildir.
- Araçlar, token'ın sahibi olan kullanıcı adına çalışır. Bir üye yalnızca **kendi** hayvanlarının aşı takvimini görebilir ve yalnızca kendi hayvanları için randevu alabilir. Başka bir üyenin hayvanının adı verilirse "bulunamadı" hatası döner.
- Randevu oluşturma yalnızca `Uye` rolüne açıktır.

### Bağlanma (MCP Inspector ile)

1. Token alın:

   ```http
   POST /api/giris
   Content-Type: application/json

   { "email": "uye@ornek.com", "sifre": "..." }
   ```

   ```json
   200 OK
   { "tokenType": "Bearer", "accessToken": "CfDJ8...", "expiresIn": 3600, "refreshToken": "CfDJ8..." }
   ```

2. Inspector'ı başlatın: `npx @modelcontextprotocol/inspector`
3. Sunucu ekleyin: Transport **Streamable HTTP**, URL `http://localhost:5157/mcp`.
4. Sunucu ayarlarındaki **Custom Headers** bölümüne `Authorization: Bearer <accessToken>` ekleyip bağlanın. **Tools** sekmesinde dört araç listelenir.

### MCP istemcisinden çağrı

`randevu_olustur` aracı üye hesabıyla çağrıldı; randevu "Bekliyor" olarak oluştu. Sağdaki Protocol panelinde istemcinin gönderdiği `tools/call` isteği ve parametreleri görülüyor:

![MCP Inspector: randevu_olustur](docs/ekran-goruntuleri/08-mcp-randevu-olustur.png)

Aynı hekime aynı saatte ikinci bir randevu istendiğinde araç hata döndürür ve çakışmanın nedenini açıklar:

![MCP Inspector: çakışma hatası](docs/ekran-goruntuleri/09-mcp-cakisma.png)

## Proje Yapısı

```
VeterinerKlinik/
├── Areas/Identity/Pages/Account   Türkçe Giriş, Üye Ol ve Erişim Engellendi sayfaları
├── Controllers/                   MVC controller'ları
│   └── Api/                       REST API controller'ları
├── Data/                          ApplicationDbContext, roller, seed, migration'lar
├── Dtos/                          API ve MCP'nin döndürdüğü veri nesneleri
├── Helpers/                       Gün adları, randevu durumu etiketleri
├── Mcp/                           MCP araçları (KlinikAraclari)
├── Models/                        Varlıklar ve form view model'leri
├── Services/                      İş ve yetki kuralları (RandevuServisi, AsiServisi, EvcilHayvanServisi)
├── Views/                         Razor görünümleri
└── wwwroot/                       CSS, JavaScript (randevu formu), Bootstrap, jQuery
```
