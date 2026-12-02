# Afet Erken Uyarı ve Bilgilendirme Sistemi

Vatandaşların bölge bazlı afet uyarılarını, hazırlık yönergelerini ve en yakın toplanma alanını tek yerden almasını;
yerel yönetimlerin de bölgeye özel uyarı yayınlayıp kime ulaştığını izlemesini sağlayan sistem.

> Bilgisayar Uygulamaları I – Proje Tabanlı Ders · **P14** · Bingöl Üniversitesi Bilgisayar Programcılığı
> Sürüm **v1.0.0 (final, Hafta 3–15)**

Çözümde iki istemci vardır; ikisi de aynı SQL Server veritabanını (`AfetBilgilendirme`) kullanır:

| Proje | Teknoloji | Klasör |
|---|---|---|
| Masaüstü uygulaması | Windows Forms, .NET Framework 4.7.2 | `afet erken uyarı ve bilgilendirme sistemi/` |
| Web sitesi | ASP.NET Core MVC, .NET 9 | [`AfetErkenUyari.Web/`](AfetErkenUyari.Web/README.md) |
| Web testleri | xUnit, .NET 9 (birim + entegrasyon + uçtan uca) | `AfetErkenUyari.Tests/` |
| Masaüstü testleri | xUnit, .NET Framework 4.7.2 | `AfetErkenUyari.Masaustu.Tests/` |

## İçindekiler
[Özellikler](#özellikler) · [Mimari](#mimari) · [Gereksinimler](#gereksinimler) · [Kurulum](#kurulum) ·
[Ortam değişkenleri](#ortam-değişkenleri-api-anahtarları) · [Kullanım](#kullanım) · [Testler](#testler) ·
[Belgeler](#proje-belgeleri) · [Sürümler](#sürüm-geçmişi)

## Özellikler
| Modül | Hafta | Vatandaş | Yönetici |
|---|---|---|---|
| Kayıt / giriş (BCrypt, rol, oturum zaman aşımı, hatalı giriş kilidi) | 5 | ✅ | ✅ |
| Bölge aboneliği + tercih (kanal: Uygulama içi / E-posta, en düşük seviye, durdur/başlat) | 6 | ✅ | ✅ |
| Uyarı yayını (çoklu bölge hedefleme, geçerlilik süresi, yayından kaldırma) + hazırlık rehberi | 7 | rehberi okur | ✅ |
| Uyarılarım + uygulama içi bildirim (60 sn'de bir yenileme, sesli uyarı) | 8 | ✅ | ✅ |
| E-posta bildirimi (Brevo API veya deneme modu), adresten konum (OpenStreetMap Nominatim) | 9 | alır | gönderir + izler |
| Yapay zekâ: kurum duyurusundan bölgeye özel **sade uyarı** taslağı (Claude) + çıktı doğrulama + AI günlüğü | 10 | – | ✅ |
| Toplanma alanı haritası + **en yakın alan** (Haversine; bölge / adres / koordinat / tarayıcı konumu) | 11 | ✅ | ✅ |
| **Yönetim panosu ve istatistik**: erişim ("kaç kişiye ulaştı"), seviye/tür/bölge dağılımı, trend grafiği, CSV dışa aktarma | 12 | – | ✅ |
| Bölge yönetimi, toplanma alanı ve rehber düzenleme | 6–11 | – | ✅ |

## Mimari
Katmanlı: **Sunum → İş (doğrulama + yetki) → Veri (ADO.NET, parametreli SQL) → SQL Server**.
```
afet erken uyarı ve bilgilendirme sistemi/      (masaüstü; web projesi de aynı katmanlara sahiptir)
├── Entities/     Varlıklar + sabit listeler (Kullanici, Bolge, Abonelik, Uyari, ..., Istatistik)
├── Data/         VeritabaniBaglanti + *Repository (parametreli SQL, transaction)
├── Business/     *Manager (iş kuralları + yetki), Oturum, dış servisler, saf hesap sınıfları
├── Frm*.cs       Windows Forms ekranları + ArayuzYardimci
├── Database/     01_Sema.sql, 02_OrnekVeri.sql, 03_TestSorgulari.sql
└── Docs/         Teknik dokümantasyon, ER, mimari, test raporu, demo, sunum, AI günlüğü
```
Ayrıntı: [Teknik dokümantasyon](afet%20erken%20uyar%C4%B1%20ve%20bilgilendirme%20sistemi/Docs/Teknik-Dokumantasyon.md) ·
[Mimari şema](afet%20erken%20uyar%C4%B1%20ve%20bilgilendirme%20sistemi/Docs/Mimari-Sema.md) ·
[ER diyagramı](afet%20erken%20uyar%C4%B1%20ve%20bilgilendirme%20sistemi/Docs/ER-Diyagrami.md)

## Gereksinimler
- Windows 10/11
- **SQL Server** 2019+ (Express yeterli) ve `sqlcmd` (veya SQL Server Management Studio)
- **Visual Studio 2022** — ".NET masaüstü geliştirme" ve "ASP.NET ve web geliştirme" iş yükleri
  (komut satırı için: .NET 9 SDK; kökteki `global.json` 9.0.300+ ister)
- Masaüstü harita ekranı için Microsoft Edge **WebView2 Runtime** (Windows 11'de hazır)
- İnternet: yalnızca harita karoları, adres arama, e-posta ve yapay zekâ için (bunlar olmadan da uygulama çalışır)

## Kurulum
1. **Depoyu indirin**
   ```powershell
   git clone https://github.com/Versus12/Afet-Erken-Uyari-ve-Bilgilendirme-Sistemi.git
   cd Afet-Erken-Uyari-ve-Bilgilendirme-Sistemi
   ```
2. **Veritabanını oluşturun** (`.\SQLEXPRESS` yerine kendi sunucu adınızı yazın; scriptler tekrar çalıştırılabilir):
   ```powershell
   sqlcmd -S ".\SQLEXPRESS" -E -C -f 65001 -i "afet erken uyarı ve bilgilendirme sistemi\Database\01_Sema.sql"
   sqlcmd -S ".\SQLEXPRESS" -E -C -f 65001 -i "afet erken uyarı ve bilgilendirme sistemi\Database\02_OrnekVeri.sql"
   ```
3. **Bağlantı cümlesini ayarlayın** — `Data Source` değerini kendi sunucunuzla değiştirin:
   - Masaüstü: `afet erken uyarı ve bilgilendirme sistemi\App.config` → `AfetDB`
   - Web: `AfetErkenUyari.Web\appsettings.json` → `ConnectionStrings:AfetDB` (veya `ConnectionStrings__AfetDB` ortam değişkeni)
4. **Çalıştırın**
   - Visual Studio: `afet erken uyarı ve bilgilendirme sistemi.sln` → başlangıç projesini seçin → **F5**. NuGet paketleri otomatik geri yüklenir.
   - Web (komut satırı): `dotnet run --project AfetErkenUyari.Web` → http://localhost:5283
5. **Giriş yapın** — örnek veri şu hesapları oluşturur (yalnızca geliştirme ortamı, sentetik veri):

   | Kullanıcı adı | Şifre | Rol |
   |---|---|---|
   | `yonetici` | `Yonetici123!` | Yönetici |
   | `vatandas1` | `Vatandas123!` | Vatandaş (Bingöl/Merkez, Bingöl/Solhan abonesi) |
   | `vatandas2` | `Vatandas123!` | Vatandaş (Rize/Merkez, Elazığ/Merkez abonesi) |

   > Gerçek bir sunucuya kurarken bu şifreleri ilk girişten sonra değiştirin.

## Ortam değişkenleri (API anahtarları)
Anahtarlar koda ve depoya **yazılmaz**. Hiçbiri tanımlı değilse de sistem çalışır:

| Değişken | Anlamı | Tanımlı değilse |
|---|---|---|
| `ANTHROPIC_API_KEY` | Claude API anahtarı (sade uyarı taslağı) | Kural tabanlı taslak üretilir |
| `AFET_EPOSTA_API_ANAHTARI` | Brevo API anahtarı | E-postalar **deneme modunda** `%LOCALAPPDATA%\AfetErkenUyari\GidenEpostalar` klasörüne `.eml` olarak yazılır |
| `AFET_EPOSTA_GONDEREN` | Brevo'da doğrulanmış gönderen adresi | (aynı) |
| `AFET_HARITA_URL` | Farklı bir Nominatim sunucusu | `https://nominatim.openstreetmap.org` |
| `ConnectionStrings__AfetDB` | (Web) bağlantı cümlesi | `appsettings.json` kullanılır |

```powershell
setx ANTHROPIC_API_KEY "sk-ant-..."
setx AFET_EPOSTA_API_ANAHTARI "xkeysib-..."
setx AFET_EPOSTA_GONDEREN "adiniz@ornek.com"
```
`setx` sonrası Visual Studio / terminal yeniden açılmalıdır.

## Kullanım
- **Vatandaş:** Kayıt ol → *Bölge Aboneliklerim*'den bölge ve en düşük uyarı seviyesi seç → ana ekranda/panelde
  bölgendeki uyarılar renkli olarak görünür, yeni uyarıda sesli bildirim gelir → *Hazırlık Rehberi* ve
  *Toplanma Alanları → Harita ve En Yakın Alan*.
- **Yönetici:** *Uyarı Yayını* → *Yapay Zekâ ile Sade Uyarı Taslağı* → kurum duyurusunu yapıştırıp **Sade Uyarı Taslağı Üret** → kontrol et → bölgeleri seç → yayınla.
  *Pano ve İstatistik* ekranından kaç kişiye ulaştığını, seviye/tür/bölge dağılımını ve trendi gör, CSV indir.
- Klavye: masaüstünde **F5** yeniler, menüde **Alt + altı çizili harf** düğmeyi açar; panoda **Esc** kapatır.

Adım adım senaryo: [Final demo senaryosu](afet%20erken%20uyar%C4%B1%20ve%20bilgilendirme%20sistemi/Docs/Final-Demo-ve-Sunum.md)

## Testler
```powershell
dotnet test AfetErkenUyari.Tests            # 71 test: birim + veritabanı entegrasyonu + HTTP uçtan uca
msbuild AfetErkenUyari.Masaustu.Tests -restore -p:Configuration=Debug
dotnet test AfetErkenUyari.Masaustu.Tests\bin\Debug\net472\AfetErkenUyari.Masaustu.Tests.dll   # 12 test
```
Entegrasyon testleri gerçek veritabanında `tst_` önekli kendi verisini oluşturur ve sonunda siler.
Sonuçlar ve düzeltilen hatalar: [Test raporu](afet%20erken%20uyar%C4%B1%20ve%20bilgilendirme%20sistemi/Docs/Test-Raporu.md)

## Proje belgeleri
| Belge | Hafta |
|---|---|
| [Teknik dokümantasyon (mimari, modüller, API, dağıtım)](afet%20erken%20uyar%C4%B1%20ve%20bilgilendirme%20sistemi/Docs/Teknik-Dokumantasyon.md) | 14 |
| [Haftalık ilerleme (Hafta 3–15)](afet%20erken%20uyar%C4%B1%20ve%20bilgilendirme%20sistemi/Docs/Haftalik-Ilerleme.md) | tümü |
| [ER diyagramı](afet%20erken%20uyar%C4%B1%20ve%20bilgilendirme%20sistemi/Docs/ER-Diyagrami.md) · [Mimari şema](afet%20erken%20uyar%C4%B1%20ve%20bilgilendirme%20sistemi/Docs/Mimari-Sema.md) | 3 |
| [Güvenlik notu](afet%20erken%20uyar%C4%B1%20ve%20bilgilendirme%20sistemi/Docs/Guvenlik-Notu.md) | 5 |
| [Vize ilerleme raporu](afet%20erken%20uyar%C4%B1%20ve%20bilgilendirme%20sistemi/Docs/Vize-Ilerleme-Raporu.md) · [Vize demo](afet%20erken%20uyar%C4%B1%20ve%20bilgilendirme%20sistemi/Docs/Demo-Senaryosu.md) | 8 |
| [Test raporu ve hata listesi](afet%20erken%20uyar%C4%B1%20ve%20bilgilendirme%20sistemi/Docs/Test-Raporu.md) | 13 |
| [Final demo senaryosu ve sunum taslağı](afet%20erken%20uyar%C4%B1%20ve%20bilgilendirme%20sistemi/Docs/Final-Demo-ve-Sunum.md) | 15 |
| [AI kullanım günlüğü](afet%20erken%20uyar%C4%B1%20ve%20bilgilendirme%20sistemi/Docs/AI-Kullanim-Gunlugu.md) | 8, 10, 15 |
| [Sözlü sınav hazırlık](afet%20erken%20uyar%C4%B1%20ve%20bilgilendirme%20sistemi/Docs/Sozlu-Sinav-Hazirlik.md) | tümü |

## Sürüm geçmişi
| Sürüm | Kapsam |
|---|---|
| `v0.8.0` | Vize ara sürümü: kimlik doğrulama, bölge/abonelik, uyarı/rehber, entegrasyon (Hafta 3–8) |
| `v0.8.0-web` | Web sitesi (ASP.NET Core MVC) aynı kapsamla |
| `v0.10.0` | Harici API (e-posta, harita) + yapay zekâ ile sade uyarı (Hafta 9–10) |
| `v0.11.0` | Toplanma alanı haritası ve en yakın alan (Hafta 11) |
| `v1.0.0` | **Final:** yönetim panosu ve istatistik (12), testler (13), dokümantasyon ve arayüz iyileştirmeleri (14), final entegrasyon (15) |
