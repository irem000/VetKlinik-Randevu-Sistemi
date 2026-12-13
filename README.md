# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

* **1. Öğrenci:** B241210063 - Huriyenaz Sarıca
* **2. Öğrenci:** B241210031 - İrem Sunar
* **Ders Grubu:** 1. Öğretim B Grubu
* **GitHub Deposu:** [https://github.com/irem000/VetKlinik-Randevu-Sistemi](https://github.com/irem000/VetKlinik-Randevu-Sistemi)

---

## Proje Hakkında

Bu proje, **ASP.NET Core MVC (.NET 10 LTS)** ve **PostgreSQL** kullanılarak geliştirilen bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir. Sistem; veteriner kliniklerinin sunduğu hizmetleri, veteriner hekimlerin uzmanlık alanlarını ve müsaitlik saatlerini, evcil hayvanların muayene ve aşı geçmişini, hayvan sahiplerinin çakışmasız randevu taleplerini ve **MCP (Model Context Protocol)** sunucusu üzerinden yapay zekâ asistanı entegrasyonunu yönetmektedir.

---

## Kullanılan Teknolojiler
 
* **Backend & Web:** ASP.NET Core MVC (.NET 10 LTS), C# 
* **Veritabanı & ORM:** PostgreSQL, Entity Framework Core (Code First, Migration) & LINQ
* **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity (Admin, Veteriner, Hayvan Sahibi rolleri)
* **Yapay Zekâ Entegrasyonu:** `ModelContextProtocol.AspNetCore` (HTTP Transport MCP Sunucusu)
* **REST API:** DTO tabanlı servis katmanı ve standart HTTP durum kodları
* **Frontend:** Bootstrap 5, HTML5, CSS3, JavaScript (Fetch API / AJAX)

---

## Mimari Yapı ve Katmanlar 

Proje, **MVC arayüzleri**, **REST API** ve **MCP sunucusunun** aynı iş kurallarını paylaşması amacıyla ortak servis ve DTO katmanları üzerine inşa edilmiştir:

| Katman / Klasör | Sorumluluk |
| :--- | :--- |
| **`Models/`** | Veritabanı varlık sınıfları (`AppUser`, `Klinik`, `Hizmet`, `Veteriner`, `EvcilHayvan`, `AsiKaydi`, `Randevu`). |
| **`DTOs/`** | Katmanlar arası veri transferi ve doğrulama nesneleri (`EvcilHayvanDto`, `AsiKaydiDto`, `RandevuDto`, `IslemSonucuDto`). |
| **`Services/Interfaces/`** | Ortak iş mantığı sözleşmeleri (`IEvcilHayvanService`, `IAsiKaydiService`, `IRandevuService`). |
| **`Services/Helpers/`** | Çalışma saatleri ve hizmet süresine göre çakışma önleyici randevu slot hesaplama algoritması (`RandevuCakismaHelper`). |
| **`Controllers/`** | Rol tabanlı ve IDOR sahiplik korumalı MVC/API denetleyicileri (`EvcilHayvanController`, `RandevuController` vb.). |
| **`Mcp/`** | Yapay zekâ istemcileri için tanımlanan MCP araçları (`VetKlinikTools`). |
| **`Views/`** | Bootstrap 5 tabanlı kullanıcı, veteriner hekim ve yönetici arayüzleri. |

---

## Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    AppUser ||--o{ EvcilHayvan : "sahip olur"
    AppUser ||--o| Veteriner : "atanir"
    Klinik ||--o{ Hizmet : "sunar"
    Klinik ||--o{ Veteriner : "calistirir"
    EvcilHayvan ||--o{ AsiKaydi : "sahiptir"
    EvcilHayvan ||--o{ Randevu : "alir"
    Veteriner ||--o{ Randevu : "bakar"
    Hizmet ||--o{ Randevu : "kapsar"

    AppUser {
        string Id PK
        string FullName
        string Email
        string McpApiToken
    }

    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
        TimeOnly AcilisSaati
        TimeOnly KapanisSaati
    }
 
    Hizmet {
        int Id PK
        int KlinikId FK
        string Ad
        int SureDakika
        decimal Ucret
    }

    Veteriner {
        int Id PK
        string AppUserId FK
        int KlinikId FK
        string UzmanlikAlani
    }

    EvcilHayvan {
        int Id PK
        string SahipId FK
        string Ad
        string Tur
        string Irk
        DateOnly DogumTarihi
        double Kilo
    }

    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        DateOnly YapildigiTarih
        DateOnly SonrakiDozTarihi
    }

    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        DateTime BaslangicZamani
        DateTime BitisZamani
        decimal Ucret
        int Durum
    }
```

---

## MCP (Model Context Protocol) Dokümantasyonu

Uygulama `/mcp` uç noktası üzerinden HTTP tabanlı MCP sunucusu sunar. Tüm araçlar ortak servis katmanını kullanır ve aktif kullanıcı kimliği (`ClaimTypes.NameIdentifier`) üzerinden sahiplik (IDOR) doğrulaması yapar.

| Araç Adı | Parametreler | Açıklama |
| :--- | :--- | :--- |
| **`uygun_saatler`** | `hizmetId` (`int`), `tarih` (`YYYY-AA-GG`) | Seçilen hizmetin süresine ve klinik çalışma saatlerine göre çakışmasız boş randevu saatlerini listeler. |
| **`asi_takvimi`** | `hayvanAdi` (`string`) | Giriş yapmış hayvan sahibinin belirtilen evcil hayvanına ait geçmiş ve yaklaşan aşı kayıtlarını getirir. |
| **`randevu_olustur`** | `evcilHayvanId`, `hizmetId`, `veterinerId`, `tarihSaat` | Kullanıcının kendi evcil hayvanı adına `Bekliyor` durumunda yeni randevu oluşturur; saat çakışması varsa nedenini açıklar. |

---

## Kurulum ve Çalıştırma

1. Depoyu klonlayın:
   ```bash
   git clone https://github.com/irem000/VetKlinik-Randevu-Sistemi.git
   ```
2. `VetKlinik` projesi üzerinde **Kullanıcı Parolalarını Yönet** (`secrets.json`) alanına PostgreSQL bağlantı bilginizi ekleyin:
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Host=localhost;Port=5432;Database=VetKlinikDb;Username=postgres;Password=SIFRENIZ"
     }
   }
   ```
3. Veritabanı tablolarını oluşturmak için Paket Yöneticisi Konsolu'ndan `Update-Database` komutunu çalıştırın ve uygulamayı başlatın.
