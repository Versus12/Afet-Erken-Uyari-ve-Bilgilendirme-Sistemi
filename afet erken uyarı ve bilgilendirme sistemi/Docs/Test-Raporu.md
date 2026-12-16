# Test Sonuç Raporu ve Hata Listesi (Hafta 13)

Tarih: 02.12.2026, güncelleme 16.12.2026 (AI günlüğü doğrulaması için 18 test eklendi) · Sürüm: v1.0.0 · Ortam: Windows 11, SQL Server Express (`HELIN\SQLEXPRESS`), .NET 9 SDK, .NET Framework 4.7.2

## 1. Test projeleri

| Proje | Çatı | Neyi test eder | Veritabanı |
|---|---|---|---|
| `AfetErkenUyari.Tests` | xUnit, .NET 9 | Web sürümü: **birim** (saf iş kuralları) + **entegrasyon** (iş + veri katmanı + gerçek SQL Server) + **uçtan uca** (HTTP, çerez, CSRF, rol) | Entegrasyon testleri için gerekli |
| `AfetErkenUyari.Masaustu.Tests` | xUnit, .NET Framework 4.7.2 | Masaüstü sürümün iş kuralları (web'den ayrı kopya olduğu için ayrıca test edilir) | Gerekmez |

Klasör yapısı:
```
AfetErkenUyari.Tests/
├── Birim/IstatistikHesapTestleri.cs        Hafta 12 metrikleri, trend, CSV (26 test)
├── Birim/IsKuraliTestleri.cs               Şifre, giriş kilidi, doğrulama, harita API yanıtı, AI çıktı doğrulama, Haversine (32 test)
├── Birim/HariciApiTestleri.cs              Brevo e-posta API hata kodları (sahte HTTP), hız sınırı, istem tasarımı (9 test)
├── Entegrasyon/TestOrtami.cs               Ortak test ortamı: kendi test verisini kurar ve siler
├── Entegrasyon/VeritabaniEntegrasyonTestleri.cs   Abonelik → yayın → erişim → pano akışı (5 test)
├── Entegrasyon/VeritabaniKisitTestleri.cs  CHECK/UNIQUE/FK kısıtları, transaction geri alma, abonelik sahipliği (9 test)
└── Entegrasyon/WebUctanUcaTestleri.cs      Giriş, yetki, CSRF, pano ve CSV indirme (8 test)
AfetErkenUyari.Masaustu.Tests/
└── MasaustuIsKuraliTestleri.cs             Masaüstü iş kuralları (12 test)
```

### Nasıl çalıştırılır?
```powershell
# Web testleri (kökte)
dotnet test AfetErkenUyari.Tests

# Masaüstü testleri: önce MSBuild ile derle (Visual Studio'da "Test Gezgini" de kullanılabilir)
msbuild AfetErkenUyari.Masaustu.Tests -restore -p:Configuration=Debug
dotnet test AfetErkenUyari.Masaustu.Tests\bin\Debug\net472\AfetErkenUyari.Masaustu.Tests.dll
```
> Web sitesi açıkken (`dotnet run`) `dotnet test` exe dosyası kilitli olduğu için derleyemez; önce siteyi kapatın.

## 2. Sonuçlar

| Test sınıfı | Tür | Test | Geçen | Kalan |
|---|---|---|---|---|
| `IstatistikHesapTestleri` | Birim | 26 | 26 | 0 |
| `IsKuraliTestleri` | Birim | 32 | 32 | 0 |
| `HariciApiTestleri` | Birim | 9 | 9 | 0 |
| `VeritabaniEntegrasyonTestleri` | Entegrasyon | 5 | 5 | 0 |
| `VeritabaniKisitTestleri` | Entegrasyon | 9 | 9 | 0 |
| `WebUctanUcaTestleri` | Uçtan uca (HTTP) | 8 | 8 | 0 |
| `MasaustuIsKuraliTestleri` | Birim (masaüstü) | 12 | 12 | 0 |
| **Toplam** | | **101** | **101** | **0** |

Çıktı (özet):
```
Başarılı!  - Başarısız: 0, Başarılı: 89, Atlanan: 0, Toplam: 89, Süre: 8 s - AfetErkenUyari.Tests.dll (net9.0)
Başarılı!  - Başarısız: 0, Başarılı: 12, Atlanan: 0, Toplam: 12, Süre: 519 ms - AfetErkenUyari.Masaustu.Tests.dll (net472)
```
Testlerden sonra veritabanında test kaydı kalmadığı kontrol edildi (`tst_%` kullanıcı: 0, `TestIl` bölgesi: 0, test uyarısı: 0).

Ayrıca elle / betikle yapılan kontroller:
- Web panosu 5 dönemde açıldı, iki CSV indirildi, vatandaş → "Erişim engellendi", anonim → giriş sayfası (PowerShell HTTP betiği).
- Masaüstü pano formu gerçek veritabanıyla açılıp üç sekmenin ekran görüntüsü alındı; vatandaş oturumunda iş katmanı `YetkisizErisimHatasi` verdi.

## 3. Hangi senaryolar neden seçildi?

| Alan | Senaryolar | Neden |
|---|---|---|
| Kimlik doğrulama (H5) | Zayıf şifreler (5 farklı kural ihlali), Türkçe büyük harf, 5 hatalı denemede kilit, kilidin başka kullanıcıyı etkilememesi, şifrenin BCrypt hash'i olarak saklanması, yanlış şifre | Güvenlik açığı en pahalı hatadır |
| Yetki | Vatandaş uyarı yayınlayamaz / panoyu göremez (iş katmanı **ve** HTTP), anonim kullanıcı korumalı sayfalara giremez, CSRF jetonsuz form reddedilir | "Yetkilendirmeyi yalnızca arayüzde yapmak" sık yapılan hata |
| Uyarı yayını (H7) | Bölgesiz uyarı, geçmiş bitiş tarihi, 30 günden uzun geçerlilik, geçersiz seviye | Kritik iş kuralları |
| Erişim (H6–H7–H12) | Abone "en az Tehlike" seçti: Dikkat uyarısı ulaşmaz, Acil ulaşır; panel ve pano aynı sonucu verir; abonelik durdurulunca erişim 0 | Sistemin asıl amacı: uyarı doğru kişiye ulaşıyor mu? |
| Pano (H12) | Payda 0 → "—" (yüzde 0 değil), boş veritabanı, boş günlerin 0 gösterilmesi, aylık/günlük geçiş, geçersiz dönem | Yanıltıcı görsel / eksik veri |
| CSV | `;` ve `"` içeren alan, satır sonu, formül enjeksiyonu (`=`, `+`, `-`, `@`), UTF-8 BOM | Excel'de bozuk açılma ve güvenlik |
| Harita API (H9) | Boş sonuç, HTML yanıtı, koordinatsız yanıt | Dış servis her zaman beklenen yanıtı vermez |
| Yapay zekâ (H10) | Boş/bozuk JSON, `uygun=false`, kaynakta olmayan sayı, bölge adı geçmeyen metin, kural tabanlı yedek | AI çıktısını körlemesine kullanmamak |
| Toplanma alanı (H11) | Aynı nokta = 0 km, bilinen mesafe (Bingöl–Elazığ ≈ 112 km), simetri, yürüme süresi yuvarlama, sınır dışı koordinat | Formül hatası sessizce yanlış alan gösterir |

### Sınır durumu (edge case) örnekleri
- **Hiç e-posta gönderilmemişken başarı oranı:** `Yuzde(0, 0)` → `null` → ekranda "—". `%0` gösterilseydi "bütün e-postalar başarısız" gibi okunurdu.
- **"Son 7 gün" sınırı:** 02.12.2026 15:30'da başlangıç 26.11.2026 **00:00**'dır (bugün dahil 7 takvim günü); saat 15:30'a göre kesilseydi 26.11 sabahındaki uyarı kaybolurdu.
- **Uyarı olmayan günler:** Trend listesinde 0 olarak yer alır; yoksa 10.11 ile 26.11 arasındaki boşluk grafikte görünmez, iki uyarı yan yana sanılırdı.

## 4. Adım adım ayıklanan hata (raporlanan hata)

**Belirti:** Masaüstü "Pano ve İstatistik" ekranında, hiçbir aboneye ulaşmayan uyarıların satırı sarı olmalıydı; "Uyarı Erişimi" sekmesine geçildiğinde hiçbir satır renkli değildi. Web sürümünde aynı satır doğru renkteydi.

1. **Yeniden üretme:** Test programı (`PanoGoruntu`) formu açıp sekmeleri sırayla seçerek ekran görüntüsü aldı → 3 numaralı uyarı (Ulaşılan = 0) beyaz.
2. **Veri mi, arayüz mü?** Aynı veriyi web panosu sarı gösteriyordu ve `UlasilanKisi = 0` değeri ızgarada doğru yazıyordu → veri doğru, sorun boyamada.
3. **Kod incelemesi:** Renk, `Yukle()` içinde `DataSource` atandıktan hemen sonra `foreach (DataGridViewRow r in _dgvUyari.Rows)` ile veriliyordu.
4. **Hipotez:** Izgara ikinci sekmede ve form açılırken **görünmüyor**. DataGridView, görünür olmadan (tutamacı/handle oluşmadan) bağlanan satırları sekme ilk açıldığında **yeniden oluşturur**; önceden verilen satır stilleri kaybolur.
5. **Düzeltme:** Renklendirme `RowPrePaint` olayına taşındı (ana menüdeki uyarı listesinin kullandığı yöntem). Satır her çizilirken kendi verisine bakarak renklenir; satırın ne zaman oluşturulduğu önemsizdir.
6. **Doğrulama:** Aynı test programı yeniden çalıştırıldı → 3 numaralı uyarının satırı sarı. Böylece hipotez de doğrulandı.
7. **Regresyon kontrolü:** "Özet ve Grafikler" ile "Bölgeler" sekmelerinin görüntüleri karşılaştırıldı, değişiklik yok; vatandaş yetki kontrolü yine geçti.

## 5. Düzeltilen hata listesi (Hafta 12–13)

| # | Yer | Hata | Nasıl bulundu | Düzeltme |
|---|---|---|---|---|
| 1 | Masaüstü pano, Uyarı Erişimi / Bölgeler sekmesi | Satır renkleri gizli sekmede kayboluyordu | Ekran görüntüsü testi | `RowPrePaint` ile boyama (yukarıda adım adım) |
| 2 | Web pano, trend grafiği | En yüksek sütun, üstündeki sayı etiketi yüzünden taban çizgisinin altına taşıyordu | Tarayıcıda görsel kontrol | Sütun ve sayı ayrı bir esnek (flex) alanda; yükseklik `calc((100% - 1rem) * oran)` |
| 3 | Masaüstü pano grafikleri | Değeri 0 olan her çubuğun yanına "0" yazılıyor, grafik kalabalıklaşıyordu | Ekran görüntüsü | 0 değerli noktalarda etiket boş |
| 4 | Web `IstatistikController.Disari` | Derleyici uyarısı: olası null dizi (`CS8604`) | Derleme | Başlangıç değeri boş dizi |
| 5 | Web pano görünümü | Razor'da `@Model.TrendBirimi(ler)` yöntem çağrısı sanıldı (derleme hatası) | Derleme | Koşullu ifade ile "günler/aylar" |
| 6 | Hafta 10 (önceki) | Kurum adındaki "Acil" kelimesi kural tabanlı taslakta seviyeyi Acil yapıyordu | Test | Kurum adları seviye aramasından önce çıkarılıyor; artık testle korunuyor (`KurumAdindakiAcilKelimesiSeviyeyiAcilYapmaz`) |

## 6. Bilinen hatalar ve sınırlamalar (açık)

| # | Konu | Etki | Durum / öneri |
|---|---|---|---|
| B1 | Erişim **bugünkü** aboneliklerle hesaplanır | Yayından sonra abonelik açan/kapatan kişi geçmiş uyarının erişimini değiştirir | Panoda "Veri notları" bölümünde yazılıdır. Kalıcı çözüm: yayın anında uygulama içi alıcıları da `Bildirimler` tablosuna yazmak |
| B2 | Entegrasyon testleri gerçek veritabanını kullanır | SQL Server kapalıysa bu 13 test başarısız olur (birim testleri etkilenmez) | Hata mesajı nedeni açıkça yazar; test verisi `tst_` önekiyle oluşturulup silinir |
| B3 | Masaüstü form (arayüz) testleri otomatik değil | Form düzeni değişirse test yakalamaz | Ekran görüntüsü alan test programıyla elle kontrol |
| B4 | API anahtarları tanımlı değil | Gerçek Claude ve Brevo çağrısı yerine kural tabanlı taslak / deneme modu çalışır | Kullanıcı `setx` ile tanımlayınca otomatik devreye girer |

## 7. Neden %100 kapsam hedeflenmedi?
Formların her düğmesi, hazır kütüphane kodu (BCrypt, Leaflet) ve basit özellikler (get/set) için test yazmak
bakım yükünü artırır ama hata yakalamaz. Testler, **yanlış çalıştığında zarar veren** kurallara yoğunlaştırıldı:
yetki, uyarının doğru kişiye ulaşması, metriklerin doğruluğu ve dış servis/AI çıktısının denetimi.
