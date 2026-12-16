# Teknik Dokümantasyon (Hafta 14 · final v1.0.0)

P14 — Afet Erken Uyarı ve Bilgilendirme Sistemi. Bu belge sistemin **mimarisini**, **modüllerini**,
**API'lerini** (web uç noktaları + kullanılan harici servisler), **ortam değişkenlerini** ve **dağıtımını** anlatır.
Kurulum adımları için kökteki [README](../../README.md); test sonuçları için [Test-Raporu.md](Test-Raporu.md).

## 1. Genel bakış

| | Masaüstü | Web |
|---|---|---|
| Teknoloji | Windows Forms, .NET Framework 4.7.2, C# (dil sürümü `latest`) | ASP.NET Core MVC, .NET 9, Razor + Bootstrap 5 |
| Klasör | `afet erken uyarı ve bilgilendirme sistemi/` | `AfetErkenUyari.Web/` |
| Oturum | Bellek içi `Oturum` sınıfı, 30 dk hareketsizlikte düşer | Şifreli, HttpOnly kimlik çerezi, 30 dk kayan süre |
| Testler | `AfetErkenUyari.Masaustu.Tests` (12) | `AfetErkenUyari.Tests` (89) |

İki istemci **aynı SQL Server veritabanını** (`AfetBilgilendirme`) kullanır: yönetici web'den uyarı yayınlarsa
masaüstündeki vatandaş da görür. İş kuralları iki projede ayrı ayrı yazılmıştır (ortak kütüphane yok; bkz. §9).

## 2. Mimari

```mermaid
flowchart LR
    subgraph Sunum
        F[Windows Forms<br/>Frm*.cs]
        C[MVC Controller + Razor]
    end
    subgraph Is["İş katmanı (Business)"]
        M[*Manager<br/>doğrulama + yetki]
        S[Saf hesap sınıfları<br/>IstatistikHesap, KonumHesap,<br/>CiktiDogrulayici, CsvYazici]
        X[Dış servis istemcileri<br/>Brevo, Nominatim, Claude]
    end
    subgraph Veri["Veri katmanı (Data)"]
        R[*Repository<br/>ADO.NET, parametreli SQL]
    end
    DB[(SQL Server<br/>AfetBilgilendirme)]
    F --> M
    C --> M
    M --> S
    M --> X
    M --> R --> DB
```

Kurallar:
1. Sunum katmanı SQL bilmez; veri katmanı rol / iş kuralı bilmez.
2. **Yetki iki yerde** kontrol edilir: arayüzde (buton gizleme / `[Authorize(Policy = "Yonetici")]`) ve iş katmanında
   (`Oturum.YoneticiGerekli()` / `AktifKullanici.YoneticiOlmali()`). Test: `VatandasUyariYayinlayamaz_VePanoyuGoremez`.
3. Hesap mantığı (metrikler, mesafe, AI çıktı denetimi, CSV) **veritabanına dokunmayan statik sınıflardadır**;
   bu yüzden birim testleri veritabanı olmadan çalışır.
4. Tüm SQL parametrelidir (`@id`, `@bas` …) → SQL enjeksiyonu yok. Birden çok tabloya yazan işlemler (uyarı + hedef
   bölgeler + e-posta kuyruğu) tek `SqlTransaction` içindedir.

## 3. Veri modeli (9 tablo)

| Tablo | Amaç | Önemli kısıtlar |
|---|---|---|
| `Kullanicilar` | Hesaplar (BCrypt hash, rol) | `CK_Kullanicilar_Rol` (Vatandas/Yonetici) |
| `Bolgeler` | İl/ilçe, risk 1–5, merkez koordinatı | `UQ_Bolgeler_IlIlce`, enlem/boylam aralığı |
| `Abonelikler` | Kullanıcı ↔ Bölge (N-N) + kanal, en düşük seviye, aktif | `UQ_Abonelikler_KullaniciBolge`, `CK_..._Kanal`, `CK_..._MinSeviye` |
| `Uyarilar` | Başlık, mesaj, tür, seviye 1–4, yayın/bitiş, yayınlayan | `CK_Uyarilar_Tarih` (bitiş > yayın) |
| `UyariBolgeleri` | Uyarı ↔ Bölge (N-N) hedefleme | birleşik PK |
| `HazirlikRehberi` | Afet türü × aşama (Önce/Sırasında/Sonra) | `CK_..._Asama` |
| `ToplanmaAlanlari` | Bölgeye bağlı alan, kapasite, koordinat | `CK_..._Kapasite > 0` |
| `Bildirimler` | E-posta kuyruğu + gönderim kaydı | `UQ_Bildirimler` (kişi başı tek e-posta) |
| `YapayZekaKayitlari` | AI günlüğü: istem, ham çıktı, doğrulama | seviye 1–4 |

Ayrıntı ve ER diyagramı: [ER-Diyagrami.md](ER-Diyagrami.md). Scriptler idempotenttir (tekrar çalıştırılabilir).

## 4. Modüller

| Modül (hafta) | Masaüstü | Web | İş katmanı | Temel kural |
|---|---|---|---|---|
| Kimlik doğrulama (5) | `FrmGiris`, `FrmKayit` | `HesapController` | `KimlikDogrulamaManager`, `GirisDenemeTakibi` | Şifre ≥8, büyük+küçük+rakam; 5 hatalı denemede 2 dk kilit; kayıt hep Vatandaş |
| Bölge ve abonelik (6) | `FrmBolgeYonetimi`, `FrmAbonelik` | `BolgeController`, `AbonelikController` | `BolgeManager`, `AbonelikManager` | Aynı bölgeye tek abonelik, en fazla 10 bölge, bağlı kaydı olan bölge silinemez |
| Uyarı yayını + rehber (7) | `FrmUyariYayini`, `FrmHazirlikRehberi` | `UyariController`, `RehberController` | `UyariManager`, `RehberManager` | En az 1 bölge, en çok 30 gün geçerlilik; silme yerine yayından kaldırma |
| Uyarılarım / bildirim (8) | `FrmAnaMenu` (60 sn zamanlayıcı, ses) | `PanelController` (60 sn `fetch`) | `UyariManager.Uyarilarim` | Uyarı, seviyesi abonenin "en düşük seviye"sine eşit/üstündeyse görünür |
| Harita + e-posta API (9) | `FrmToplanmaAlanlari`, `FrmBildirimKayitlari` | `ToplanmaAlaniController.KonumBul`, `UyariController.Bildirimler` | `BildirimManager`, `HaritaServisi` | 3 deneme + artan bekleme, 250 ms hız sınırı, e-posta hatası yayını geri almaz |
| Yapay zekâ: sade uyarı (10) | `FrmSadeUyari`, `FrmYapayZekaGunlugu` | `UyariController.SadeUyariUret` | `SadeUyariManager`, `CiktiDogrulayici`, `KuralTabanliOzetleyici` | Uydurma sayı/adres yasak, bölge adı zorunlu; taslak asla otomatik yayınlanmaz |
| Toplanma alanı haritası (11) | `FrmToplanmaHaritasi` (WebView2 + Leaflet) | `ToplanmaAlaniController.Harita` | `ToplanmaAlaniManager`, `KonumHesap` | Haversine; koordinat zorunlu; alan bölge merkezine ≤ 50 km |
| Yönetim panosu + istatistik (12) | `FrmYonetimPanosu` (Chart kontrolü) | `IstatistikController` (CSS grafikler) | `IstatistikManager`, `IstatistikHesap`, `CsvYazici` | Payda 0 → "—"; boş günler 0; erişim = panelde görünme kuralı |

### 4.1 Yönetim panosu metrikleri (Hafta 12)
| Metrik | Hesap | Kaynak |
|---|---|---|
| Dönemde yayınlanan uyarı | `COUNT(Uyarilar)` yayın tarihi ≥ dönem başı | `IstatistikRepository.UyariErisimleri` |
| **Ulaşılan kişi** (uyarı başına) | hedef bölgelerde aktif aboneliği olan, hesabı aktif ve `Seviye ≥ MinSeviye` olan **tekil** kişi | aynı sorgu (`COUNT(DISTINCT KullaniciId)`) |
| Filtrelenen kişi | bölgedeki abone − ulaşılan | `UyariErisimi.FiltrelenenKisi` |
| Toplam erişim / ortalama | Σ ulaşılan / uyarı sayısı | `IstatistikManager.Hesapla` |
| Abone oranı | abone kişi / aktif vatandaş × 100 | `IstatistikHesap.Yuzde` |
| E-posta başarı oranı | (Gönderildi + DenemeModu) / tüm kayıt × 100 | `Bildirimler` |
| Seviye / tür dağılımı, trend | C# tarafında `GroupBy`; boş günler/aylar 0 | `IstatistikHesap` |

Dönemler: 7, 30, 90, 365 gün ve "tüm zamanlar". 31 günden kısa dönemde trend günlük, uzunda aylıktır.
Dışa aktarma: `;` ayırıcılı, UTF-8 BOM'lu CSV (Türkçe Excel doğrudan açar); `= + - @` ile başlayan metinlerin başına `'` eklenir.

## 5. Web uç noktaları (HTTP API)

Tüm `POST` istekleri CSRF jetonu ister (`AutoValidateAntiforgeryToken`). "Yönetici" = `[Authorize(Policy = "Yonetici")]`.

| Yöntem | Adres | Yetki | Açıklama |
|---|---|---|---|
| GET | `/` | herkes | Tanıtım sayfası |
| GET/POST | `/Hesap/Giris`, `/Hesap/Kayit` | herkes | Giriş / kayıt |
| POST | `/Hesap/Cikis` | giriş | Oturumu kapatır |
| GET | `/Panel` | giriş | Bölgelerimdeki güncel uyarılar |
| GET | `/Panel/UyariOzeti` | giriş | JSON `{sayi, kimlikler[], enYuksekSeviye}` — 60 sn'de bir; oturum süresini uzatmaz |
| GET / POST | `/Abonelik`, `/Abonelik/AboneOl`, `/TercihGuncelle`, `/Iptal` | giriş | Abonelik ve tercihler (sahiplik kontrolü iş katmanında) |
| GET | `/Rehber?afetTuru=` | giriş | Hazırlık rehberi |
| GET/POST | `/Rehber/Duzenle`, `/Rehber/Sil` | Yönetici | Rehber yönetimi |
| GET | `/ToplanmaAlani?bolgeId=&aboneliklerim=` | giriş | Alan listesi |
| GET | `/ToplanmaAlani/Harita?enlem=&boylam=&bolgeId=&adres=` | giriş | Harita + en yakın 3 alan |
| GET/POST | `/ToplanmaAlani/Duzenle`, `/KonumBul`, `/Sil` | Yönetici | Alan yönetimi, adresten konum |
| GET/POST | `/Bolge`, `/Bolge/Duzenle`, `/Bolge/Sil` | Yönetici | Bölge yönetimi |
| GET | `/Uyari` | Yönetici | Yayın formu + tüm uyarılar |
| POST | `/Uyari/Yayinla`, `/Uyari/Kaldir` | Yönetici | Yayın / yayından kaldırma |
| POST | `/Uyari/SadeUyariUret` | Yönetici | AI taslak (yayınlamaz) |
| GET | `/Uyari/YapayZekaGunlugu` | Yönetici | Son 100 AI kaydı |
| GET / POST | `/Uyari/Bildirimler/{id}`, `/Uyari/YenidenDene/{id}` | Yönetici | E-posta kayıtları / yeniden deneme |
| GET | `/Istatistik?gun=7\|30\|90\|365\|0` | Yönetici | Yönetim panosu |
| GET | `/Istatistik/Disari?gun=&tablo=uyarilar\|bolgeler` | Yönetici | CSV indirme (`text/csv`) |

Hata davranışı: iş kuralı hatası → aynı sayfada kırmızı mesaj; yetki hatası → `/Hesap/ErisimEngellendi`;
giriş yoksa → `/Hesap/Giris?ReturnUrl=…`; beklenmeyen hata (üretim) → `/Home/Hata`; 404 → `/Home/Durum/404`.

## 6. Kullanılan harici servisler

| Servis | Amaç | Kimlik doğrulama | Zaman aşımı / hız sınırı | Yoksa ne olur? |
|---|---|---|---|---|
| **Brevo** `POST https://api.brevo.com/v3/smtp/email` | E-posta bildirimi | `api-key` başlığı ← `AFET_EPOSTA_API_ANAHTARI` | 10 sn, e-postalar arası 250 ms, 3 deneme | Deneme modu: `.eml` dosyası `%LOCALAPPDATA%\AfetErkenUyari\GidenEpostalar` |
| **Nominatim** (OpenStreetMap) `GET /search?format=json&q=` | Adres → koordinat | Anahtarsız; tanımlayıcı `User-Agent` zorunlu | 10 sn, saniyede ≤ 1 istek | Kullanıcıya "konum bulunamadı" mesajı; koordinat elle girilir |
| **Anthropic Claude** (`claude-opus-5-5`, resmî C# SDK) | Sade uyarı taslağı | `ANTHROPIC_API_KEY` | SDK zaman aşımı; hata türüne göre mesaj | Kural tabanlı özetleyici devreye girer |
| **OpenStreetMap karoları + Leaflet 1.9.4** | Harita gösterimi | Anahtarsız (Referer gerekli) | — | Harita boş kalır, liste ve mesafeler yine görünür |

## 7. Yapılandırma ve ortam değişkenleri

| Ayar | Masaüstü | Web | Zorunlu mu? |
|---|---|---|---|
| Veritabanı bağlantısı | `App.config` → `connectionStrings/AfetDB` | `appsettings.json` → `ConnectionStrings:AfetDB` **veya** ortam değişkeni `ConnectionStrings__AfetDB` | Evet |
| `ANTHROPIC_API_KEY` | ✔ | ✔ | Hayır (yoksa kural tabanlı) |
| `AFET_EPOSTA_API_ANAHTARI`, `AFET_EPOSTA_GONDEREN` | ✔ | ✔ | Hayır (yoksa deneme modu) |
| `AFET_HARITA_URL` | ✔ | ✔ | Hayır (varsayılan nominatim.openstreetmap.org) |
| `ASPNETCORE_ENVIRONMENT` | — | `Development` / `Production` | Hayır (Production'da ayrıntılı hata gizlenir, HSTS açılır) |

Gizli anahtarlar **depoda yoktur**; `setx AD "değer"` ile kullanıcı ortamına yazılır (yeni açılan pencerelerde geçerli olur).
Bağlantı cümlesi yalnızca Windows kimlik doğrulaması (`Integrated Security=True`) kullanır; parolası yoktur.

## 8. Dağıtım

**Masaüstü:** Visual Studio'da *Release* derleyin; `bin\Release\` klasöründeki `*.exe`, `*.config`, `*.dll` ve
`runtimes\` klasörünü (WebView2 yükleyicisi) hedef bilgisayara kopyalayın. Hedefte .NET Framework 4.7.2+ ve
Microsoft Edge WebView2 Runtime (Windows 11'de hazır) bulunmalıdır. `.exe.config` içindeki `Data Source` hedef sunucuya göre değiştirilir.

**Web:**
```powershell
dotnet publish AfetErkenUyari.Web -c Release -o C:\yayin\AfetWeb
$env:ConnectionStrings__AfetDB = "Data Source=SUNUCU\SQLEXPRESS;Initial Catalog=AfetBilgilendirme;Integrated Security=True;TrustServerCertificate=True;"
C:\yayin\AfetWeb\AfetErkenUyari.Web.exe --urls http://0.0.0.0:5283
```
IIS'te barındırmak için ASP.NET Core Hosting Bundle (.NET 9) kurulur ve yayın klasörü site olarak eklenir.
Dışarıya açmak için geliştirme aşamasında ngrok gibi bir tünel kullanılabilir (ücretsiz sürümde ziyaretçi önce uyarı sayfası görür).

**Dağıtımda karşılaşılabilecek sorunlar:** SQL Server adının farklı olması (bağlantı hatası → `Data Source`),
Windows kimliğinin veritabanında yetkisi olmaması, WebView2 Runtime eksikliği (harita açılmaz), açık sunucu varken
`dotnet publish`'in dosya kilidi nedeniyle başarısız olması, ortam değişkeninin yeni pencere açılmadan görünmemesi.

## 9. Bilinen sınırlamalar ve ölçeklendirme
- İş kuralları iki projede kopya → bir kural değişince iki yer değişmeli. Masaüstü test projesi bu farklılaşmayı yakalamak için vardır. Ölçeklenirken ortak bir `.NET Standard 2.0` sınıf kütüphanesine taşınmalı.
- Masaüstü istemciler veritabanına doğrudan bağlanır; çok sayıda kurumda kullanılacaksa masaüstü de web API'si üzerinden çalışmalı.
- E-posta gönderimi istek içinde, sırayla yapılır (250 ms aralık). Binlerce abonede arka plan kuyruğu (ör. hosted service) gerekir.
- Erişim, bugünkü aboneliklere göre hesaplanır (bkz. Test-Raporu B1).
- Erişilebilirlik: renk tek başına anlam taşımaz (seviye rozetinde metin, grafiklerde sayı), "İçeriğe atla" bağlantısı, aktif menüde `aria-current`, form etiketleri; masaüstünde ana menüde Alt+harf kısayolları ve F5 ile yenileme, pano ekranında F5 / Esc.
