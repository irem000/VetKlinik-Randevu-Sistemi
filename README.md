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
4. 
### Tablolar

| Tablo | Açıklama |
| :--- | :--- |
| `AspNetUsers` | Kullanıcılar. Identity alanlarına ek olarak `FullName` ve `McpApiToken` içerir. |
| `Klinikler` | Klinik adı, adresi, telefonu, açılış ve kapanış saati. |
| `Veterinerler` | Hekim adı, uzmanlığı, telefonu; bağlı olduğu klinik (`KlinikId`). |
| `Hizmetler` | Hizmet adı, açıklaması, ücreti (decimal 10,2) ve süresi (dakika). |
| `EvcilHayvanlar` | Hayvan bilgileri, fotoğraf yolu ve sahibi (`SahipId`). |
| `AsiKayitlari` | Aşı adı, yapıldığı tarih, sonraki doz tarihi ve not; bağlı olduğu hayvan. |
| `Randevular` | Hayvan, hekim ve hizmet bağlantıları; başlangıç/bitiş zamanı (UTC), ücret, durum ve muayene notu. |

### İlişkiler

| İlişki | Tür | Silme davranışı |
| :--- | :--- | :--- |
| `AspNetUsers` - `EvcilHayvanlar` | 1 - N | Cascade: kullanıcı silinirse hayvanları da silinir. |
| `Klinikler` - `Veterinerler` | 1 - N | Cascade |
| `EvcilHayvanlar` - `AsiKayitlari` | 1 - N | Cascade |
| `EvcilHayvanlar` - `Randevular` | 1 - N | Restrict: randevusu olan hayvan silinemez. |
| `Veterinerler` - `Randevular` | 1 - N | Restrict |
| `Hizmetler` - `Randevular` | 1 - N | Restrict |

`Randevular`, hayvan, hekim ve hizmet tablolarını birbirine bağlayan bağlantı tablosu gibi çalışır. `Durum` sütunu `RandevuDurumu` enum değerini tutar: 0 Bekliyor, 1 Onaylandı, 2 Reddedildi, 3 Tamamlandı.

Hekim hesabı (`AspNetUsers`) ile `Veterinerler` kaydı arasında yabancı anahtar yoktur; uygulama bu iki kaydı `FullName` ile `AdSoyad` eşleşmesiyle bağlar.

---

## 4. Ekran Görüntüleri

Uygulama `https://localhost:7187` adresinde çalışır. Hazır kullanıcılar: `sahip@vetklinik.com` ve `veteriner@vetklinik.com` (parola: `123456`); yönetici olarak `b241210063@sakarya.edu.tr` (parola: `sau`).

### 4.1 Ana sayfa, kayıt ve giriş

Kullanıcı e-posta ve parolasıyla oturum açar. Kayıt olan yeni kullanıcıya HayvanSahibi rolü atanır.

![Ana sayfa](docs/images/ekran-01-ana-sayfa.png.jpeg)

![Kayıt sayfası](docs/images/ekran-02-kayit.png.jpeg)

![Giriş sayfası](docs/images/ekran-03-giris.png.jpeg)

### 4.2 Evcil hayvanlar

Hayvan sahibi kendi evcil hayvanlarını listeler; ekleme, düzenleme, silme ve aşı takvimi bu ekrandan yönetilir.

![Evcil hayvan listesi](docs/images/ekran-04-hayvan-liste.png.jpeg)

### 4.3 Randevu alma

Hizmet ve tarih seçilince hekimlerin boş saatleri listelenir; dolu ve geçmiş saatler gösterilmez.

![Randevu oluşturma](docs/images/ekran-05-randevu-olustur.png.jpeg)

### 4.4 Veteriner randevu yönetimi

Veteriner hekim gelen randevuları onaylar veya reddeder, muayeneyi tamamlayıp not girer.

![Veteriner randevu listesi](docs/images/ekran-06-vet-randevular.png.jpeg)

### 4.5 Hizmet yönetimi

Veteriner ve Admin kullanıcılar klinik, hekim ve hizmet kayıtlarını yönetir.

![Hizmet listesi](docs/images/ekran-07-hizmetler.png.jpeg)

### 4.6 Klinik asistanı

Sağ alttaki sohbet kutusu klinik, hizmet ve hayvan bilgileriyle ilgili soruları yanıtlar.

![Klinik asistanı](docs/images/ekran-08-asistan.png.jpeg)

---

## 5. REST API Uçları ve Örnek İstek/Cevap

Uygulamanın HTTP uçları MVC denetleyicileri üzerinden sunulur. İki uç doğrudan JSON döner: `GET /Randevu/UygunSaatler` ve `POST /Asistan/Sor`. Diğer uçlar HTML sayfası döner ya da form gönderimi sonrası yönlendirme yapar. Tüm uçlar aynı servis katmanını ve DTO'ları kullanır.

Giriş gerektiren uçlara oturum açmadan erişilirse `302` ile `/Account/Login?ReturnUrl=...` adresine yönlendirilir. Tüm `POST` uçları anti-forgery token ister; token eksikse `400` döner.

### Uç listesi

| Yöntem | Adres | Yetki | Açıklama | Yanıt |
| :--- | :--- | :--- | :--- | :--- |
| GET, POST | `/Account/Register` | Herkes | Yeni kullanıcı kaydı; HayvanSahibi rolü atanır. | HTML / `302` |
| GET, POST | `/Account/Login` | Herkes | Oturum açma. | HTML / `302` |
| POST | `/Account/Logout` | Girişli | Oturumu kapatma. | `302` |
| GET | `/EvcilHayvan` | Girişli | Kullanıcının hayvan listesi. | HTML |
| GET | `/EvcilHayvan/Detay/{id}` | Girişli, sahip | Hayvan detayı ve aşı takvimi; başkasının kaydı `404`. | HTML / `404` |
| GET, POST | `/EvcilHayvan/Ekle` | Girişli | Hayvan ekleme, fotoğraf yükleme (en fazla 5 MB). | HTML / `302` |
| GET, POST | `/EvcilHayvan/Duzenle/{id}` | Girişli, sahip | Hayvan güncelleme. | HTML / `302` |
| POST | `/EvcilHayvan/Sil/{id}` | Girişli, sahip | Hayvan silme. | `302` |
| GET | `/Randevu` | Girişli | Randevu listesi (hekim için gelen randevular). | HTML |
| GET | `/Randevu/UygunSaatler?hizmetId=&tarih=` | Girişli | Hekim bazlı boş saatler. | **JSON** |
| GET, POST | `/Randevu/Olustur` | Girişli | Randevu oluşturma. | HTML / `302` |
| POST | `/Randevu/Sil/{id}` | Girişli, sahip | Randevu iptali. | `302` |
| POST | `/Randevu/DurumGuncelle` | Veteriner, Admin | Randevuyu onaylar veya reddeder. | `302` |
| POST | `/Randevu/MuayeneTamamla` | Veteriner | Muayeneyi tamamlar, not ekler. | `302` |
| POST | `/Randevu/AsiKaydiEkle` | Veteriner | Aşı kaydı ekler. | `302` |
| GET | `/AsiKaydi` | Girişli | Aşı kayıtları listesi. | HTML |
| GET | `/Klinik`, `/Veteriner`, `/Hizmet` | Herkes | Liste sayfaları. | HTML |
| GET, POST | `/{Klinik\|Veteriner\|Hizmet}/Create`, `/Edit/{id}`, `/Delete/{id}` | Veteriner, Admin | Kayıt ekleme, düzenleme, silme. | HTML / `302` |
| POST | `/Asistan/Sor` | Herkes | Klinik asistanına soru sorma. | **JSON** |
| POST | `/mcp` | Oturumlu istemci | MCP sunucusu (bölüm 6). | JSON-RPC |

### Örnek 1: Uygun saatleri getirme (JSON)

İstek, oturum çerezi ile gönderilir. `hizmetId` hizmetin, `tarih` ise istenen günün bilgisidir. Hizmet bulunamazsa boş dizi (`[]`) döner.

```http
GET /Randevu/UygunSaatler?hizmetId=1&tarih=2026-12-21 HTTP/1.1
Host: localhost:7187
Cookie: .AspNetCore.Identity.Application=<oturum-cerezi>
```

```json
HTTP/1.1 200 OK
Content-Type: application/json; charset=utf-8

[
  {
    "veterinerId": 1,
    "veterinerAdi": "Dr. Ahmet Yılmaz",
    "uzmanlikAlani": "Dahiliye ve Aşı",
    "musaitSaatler": ["09:00", "09:30", "10:30", "11:00", "11:30", "12:00", "12:30", "13:00", "13:30", "14:00", "14:30", "15:00", "15:30", "16:00", "16:30", "17:00", "17:30"]
  },
  {
    "veterinerId": 2,
    "veterinerAdi": "Dr. Zeynep Kaya",
    "uzmanlikAlani": "Cerrahi ve Diş Sağlığı",
    "musaitSaatler": ["09:00", "09:30", "10:00", "10:30", "11:00", "11:30", "12:00", "12:30", "13:00", "13:30", "14:00", "14:30", "15:00", "15:30", "16:00", "16:30", "17:00", "17:30"]
  }
]
```

Bu örnekte Dr. Ahmet Yılmaz'ın 10:00 saati başka bir randevuyla dolu olduğu için listede yoktur. 30 dakikalık "Genel Muayene" hizmeti ve 09:00-18:00 çalışma saati için son uygun başlangıç 17:30'dur.

### Örnek 2: Randevu oluşturma (form gönderimi)

```http
POST /Randevu/Olustur HTTP/1.1
Host: localhost:7187
Content-Type: application/x-www-form-urlencoded
Cookie: .AspNetCore.Identity.Application=<oturum-cerezi>; .AspNetCore.Antiforgery.<id>=<cerez>

EvcilHayvanId=1&HizmetId=1&VeterinerId=1&BaslangicZamani=2026-12-21T10%3A30&__RequestVerificationToken=<token>
```

Başarılı olursa randevu `Bekliyor` durumunda kaydedilir ve istek listeye yönlendirilir:

```http
HTTP/1.1 302 Found
Location: /Randevu
```

Saat çakışıyorsa, geçmişteyse ya da çalışma saati dışındaysa form hata mesajıyla yeniden gösterilir (`200 OK`). Mesaj örneği: *"Seçilen veteriner hekimin bu saat aralığında başka bir randevusu bulunuyor."*

### Örnek 3: Klinik asistanına soru (JSON)

Sohbet kutusu bu ucu `fetch` ile çağırır; anti-forgery token `RequestVerificationToken` başlığında gider.

```http
POST /Asistan/Sor HTTP/1.1
Host: localhost:7187
Content-Type: application/json
RequestVerificationToken: <token>

{ "mesaj": "hizmet ücretleri neler?" }
```

```json
HTTP/1.1 200 OK
Content-Type: application/json; charset=utf-8

{ "cevap": "Hizmetlerimiz: Genel Muayene (500,00 ₺, 30 dk), Karma Aşı Uygulaması (350,00 ₺, 20 dk), İç-Dış Parazit Uygulaması (300,00 ₺, 20 dk)" }
```

### API test görüntüsü

`GET /Randevu/UygunSaatler` isteğinin JSON yanıtı:

![UygunSaatler yanıtı](docs/images/api-01-uygun-saatler.png.jpeg)

---

## 6. MCP Araçları ve MCP İstemci Çağrıları

Uygulama, `ModelContextProtocol.AspNetCore` paketiyle `/mcp` adresinde HTTP tabanlı bir MCP sunucusu yayınlar (`AddMcpServer().WithHttpTransport().WithToolsFromAssembly()` ve `app.MapMcp("/mcp")`). Araçlar `Mcp/VetKlinikTools.cs` dosyasındaki `[McpServerTool]` işaretli metotlardır ve MVC ekranlarıyla aynı servisleri (`IRandevuService`, `IAsiKaydiService`, `IEvcilHayvanService`) kullanır.

Kullanıcı kimliği istekle gelen oturumdan (`ClaimTypes.NameIdentifier`) alınır. Kimlik yoksa her araç "Yetkisiz erişim" mesajı döner. `randevu_olustur` ve `asi_takvimi` yalnızca çağıran kullanıcının kendi hayvanları üzerinde çalışır (IDOR koruması). `AppUser.McpApiToken` alanı belirteç tabanlı kimlik doğrulama için ayrılmıştır; mevcut sürümde kimlik oturum çerezinden okunur.

### Araçlar

| Araç | Parametreler | Açıklama | Döndürdüğü değer |
| :--- | :--- | :--- | :--- |
| `uygun_saatler` | `hizmetId` (int), `tarih` (string, `YYYY-AA-GG`) | Seçilen hizmet ve tarih için hekimlerin boş randevu saatlerini listeler. Çakışan ve geçmiş saatler listelenmez. | Hekim başına boş saat listesi (JSON metni) |
| `asi_takvimi` | `hayvanAdi` (string) | Giriş yapmış kullanıcının aynı isimli hayvanının geçmiş ve yaklaşan aşılarını getirir. | Aşı kayıtları listesi (JSON metni) |
| `randevu_olustur` | `evcilHayvanId`, `hizmetId`, `veterinerId` (int), `tarihSaat` (string, `2026-12-15T14:00:00`) | Kullanıcının hayvanı için `Bekliyor` durumunda randevu oluşturur; çakışma varsa nedenini açıklar. | Düz metin sonuç mesajı |

### Bağlantı

Araçlar herhangi bir MCP istemcisiyle denenebilir. Örneğin MCP Inspector:

```bash
npx @modelcontextprotocol/inspector
```

Inspector'da *Transport Type* olarak **Streamable HTTP**, *URL* olarak `http://localhost:5206/mcp` seçilir. Tarayıcıda giriş yapıldıktan sonra alınan oturum çerezi `Cookie` başlığı olarak eklenir. *Connect* sonrası *Tools* sekmesinde üç araç listelenir.

### Örnek çağrılar (JSON-RPC)

**1) Araç listesi: `tools/list`**

```json
{ "jsonrpc": "2.0", "id": 1, "method": "tools/list" }
```

Yanıt `uygun_saatler`, `asi_takvimi` ve `randevu_olustur` araçlarını ad, açıklama ve `inputSchema` ile döner.

**2) Uygun saatleri sorma: `uygun_saatler`**

```json
{
  "jsonrpc": "2.0",
  "id": 2,
  "method": "tools/call",
  "params": {
    "name": "uygun_saatler",
    "arguments": { "hizmetId": 1, "tarih": "2026-12-22" }
  }
}
```

Yanıt zarfı aşağıdaki gibidir; `text` alanı aracın ürettiği JSON metnidir.

```json
{
  "jsonrpc": "2.0",
  "id": 2,
  "result": {
    "content": [ { "type": "text", "text": "<araç çıktısı>" } ],
    "isError": false
  }
}
```

Araç çıktısı (`text` alanının içeriği):

```json
[
  {
    "VeterinerId": 1,
    "VeterinerAdi": "Dr. Ahmet Yılmaz",
    "UzmanlikAlani": "Dahiliye ve Aşı",
    "MusaitSaatler": [ "09:00", "14:30", "16:00" ]
  },
  {
    "VeterinerId": 2,
    "VeterinerAdi": "Dr. Zeynep Kaya",
    "UzmanlikAlani": "Cerrahi ve Diş Sağlığı",
    "MusaitSaatler": [ "10:00", "10:30", "15:00" ]
  }
]
```

**3) Aşı takvimini sorma: `asi_takvimi`**

```json
{
  "jsonrpc": "2.0",
  "id": 3,
  "method": "tools/call",
  "params": { "name": "asi_takvimi", "arguments": { "hayvanAdi": "Pamuk" } }
}
```

Araç çıktısı:

```json
[
  {
    "Id": 1,
    "EvcilHayvanAdi": "Pamuk",
    "AsiAdi": "Karma Aşı Uygulaması",
    "YapildigiTarih": "2025-12-20",
    "SonrakiDozTarihi": "2026-12-20",
    "YaklasiyorMu": true,
    "Notlar": "Randevu muayenesi sırasında otomatik işlendi."
  }
]
```

Hayvan bulunamazsa ya da kullanıcıya ait değilse: *"Size ait 'Pamuk' isimli evcil hayvan veya bu hayvana ait asi kaydi bulunamadi."*

**4) Randevu oluşturma: `randevu_olustur`**

```json
{
  "jsonrpc": "2.0",
  "id": 4,
  "method": "tools/call",
  "params": {
    "name": "randevu_olustur",
    "arguments": { "evcilHayvanId": 1, "hizmetId": 1, "veterinerId": 1, "tarihSaat": "2026-12-22T14:30:00" }
  }
}
```

Araç çıktısı başarılı durumda `Randevu talebiniz oluşturuldu.`, çakışma durumunda `Seçilen veteriner hekimin bu saat aralığında başka bir randevusu bulunuyor.` metnidir. Hayvan başka bir kullanıcıya aitse `Islem reddedildi: Secilen evcil hayvan bulunamadi veya bu hayvan size ait degil.` döner.

### MCP istemci ekran görüntüleri

MCP istemcisinde araç listesi:

![MCP araç listesi](docs/images/mcp-01-arac-listesi.png.jpeg)

`uygun_saatler` aracının çağrısı ve yanıtı:

![MCP uygun_saatler çağrısı](docs/images/mcp-02-uygun-saatler.png.jpeg)

---

## 7. Sonuç

VetKlinik; hayvan sahipleri, veteriner hekimler ve yöneticiler için rol tabanlı çalışan, randevu çakışmalarını sunucu tarafında engelleyen ve aşı takibini otomatikleştiren bir sistemdir. Aynı servis katmanı web arayüzü, JSON uçları ve MCP araçları tarafından paylaşıldığı için iş kuralları tek yerde durur.

Geliştirmeye açık yönler:

* MCP kimliği şu an oturum çerezinden okunuyor; `McpApiToken` alanıyla belirteç tabanlı doğrulama eklenebilir.
* Hekim hesabı ile hekim kaydı ad eşleşmesiyle bağlanıyor; `Veterinerler` tablosuna `AppUserId` yabancı anahtarı eklemek bu bağı güvenli hale getirir.
* JSON dönen uçlar ayrı bir `[ApiController]` katmanında toplanıp Swagger ile belgelenebilir.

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

