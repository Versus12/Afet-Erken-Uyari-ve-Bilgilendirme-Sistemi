# Yapay Zekâ Kullanım Günlüğü

> Ders kuralı: AI'dan alınan her kod parçası öğrenci tarafından okunur, test edilir ve sözlüde **satır satır açıklanabilir** olmalıdır.
> **"Doğrulama kanıtı"** sütunu, AI çıktısının gerçekten doğru çalıştığını gösteren otomatik test ve kontrollerdir
> (16.12.2026'da çalıştırıldı: web 89/89, masaüstü 12/12 test geçti). **"Benim doğrulamam / değişikliğim"** sütunu ise
> öğrencinin kendi beyanıdır: kanıtı kendiniz okuyup/çalıştırıp neyi kontrol ettiğinizi ve neyi değiştirdiğinizi kendi cümlelerinizle yazın.

| Tarih | Hafta | Araç | Amaç / İstem (özet) | AI çıktısı (özet) | Doğrulama kanıtı (otomatik test / kontrol) | Benim doğrulamam / değişikliğim |
|---|---|---|---|---|---|---|
| | 3 | | Katmanlı mimari ve klasör yapısı alternatifleri | Sunum/İş/Veri/Entities önerisi | Kod taraması: `Frm*.cs` ve controller'larda SQL yok; `Business/`'ta form/MessageBox yok; `Data/`'da rol kontrolü yok (51 SQL komutunun hepsi veri katmanında). Test: `VatandasUyariYayinlayamaz_VePanoyuGoremez` (yetki iş katmanında). | |
| | 3 | | ER diyagramı için varlık/ilişki önerisi | Bölge, Abonelik, Uyarı, Toplanma alanı | N-N ilişkiler şemada ara tabloyla kurulu (`Abonelikler`, `UyariBolgeleri`); test: `AyniBolgeyeIkinciAbonelikUniqueKisitiylaReddedilir`. | Kullanıcı–Bölge ve Uyarı–Bölge ilişkilerinin N-N olduğunu ben belirledim |
| | 4 | | SQL şeması, CHECK/UNIQUE kısıtları, indeks önerileri | `01_Sema.sql` taslağı | `VeritabaniKisitiYanlisVeriyiReddeder` (6 durum: kanal, min. seviye, FK, risk, afet türü, bitiş tarihi) — iş katmanı atlansa bile veritabanı yanlış veriyi reddediyor. Şema temiz bir veritabanında README adımlarıyla sıfırdan kuruldu (Hafta 14). | |
| | 5 | | Güvenli parola saklama (BCrypt), kaba kuvvet koruması | `KimlikDogrulamaManager` | `SifreHashliSaklanir_DogruSifreyleGirilir_YanlisSifreReddedilir` (hash `$2…`, düz metin yok), `ZayifSifreReddedilir` (5 durum), `BesHataliDenemedenSonraHesapKilitlenir`, `CsrfJetonuOlmayanFormReddedilir`. | |
| | 6 | | Abonelik iş kuralları ve sahiplik kontrolü | `AbonelikManager` | `BaskasininAboneliginiDegistiremez` (yönetici bile başkasının aboneliğini değiştiremiyor/silemiyor), `SeviyeTercihi_UyariErisiminiVePanoyuDogruEtkiler` (aynı bölgeye ikinci abonelik reddediliyor). | |
| | 7 | | Uyarı + hedef bölgeleri transaction ile ekleme | `UyariRepository.Ekle` | `UyariKaydindaHataOlursaTransactionHepsiniGeriAlir`: ikinci hedef bölge geçersizken ilk INSERT de geri alınıyor, yarım uyarı kalmıyor. `GecersizUyariYayinlanmaz` (bölgesiz, geçmiş bitiş, 30 günü aşan, geçersiz seviye). | |
| | 8 | | Entegrasyon hatalarının ayıklanması (ad alanı, sütun adı, bağlantı cümlesi) | Hata listesi + düzeltmeler | Bugünkü sürümde tüm çözüm Debug + Release 0 hatayla derleniyor; Vize-Ilerleme-Raporu'ndaki hata listesi. | |
| | 8 | | Uçtan uca test senaryoları | 21 senaryo | Vize senaryoları artık otomatik: `WebUctanUcaTestleri` (8 test: giriş, yetki, CSRF, pano) ve `VeritabaniEntegrasyonTestleri` (abonelik → yayın → panel → pano akışı). | |
| | 9 | | SMS kanalını kaldırma, e-postayı kayıtlı adrese bağlama | Kanal sabitleri, `CK_Abonelikler_Kanal` güncellemesi | `VeritabaniKisitiYanlisVeriyiReddeder` (SMS kanalı veritabanında reddediliyor), `BaskasininAboneliginiDegistiremez` ("SMS" iş katmanında da reddediliyor). | |
| | 9 | | Brevo e-posta API dokümantasyonunu çözümleme (istek/yanıt, hata kodları) | `BrevoEpostaGonderici`, `BildirimGonderimHatasi` | `HariciApiTestleri` (sahte HTTP ile, ağa çıkmadan): 201 → `messageId` okunuyor ve anahtar `api-key` başlığında; 401/403 → yapılandırma hatası; 429 → tekrar + `Retry-After`; 5xx → tekrar; 400 → kalıcı; zaman aşımı → tekrar. | |
| | 9 | | Toplu bildirim, yeniden deneme ve hız sınırı tasarımı | `BildirimManager`, `Bildirimler` tablosu, `HizSinirlayici` | `HizSinirlayici_IkiGonderimArasindaEnAzBeklenir` (3 gönderim ≥ 500 ms); hata türleri yukarıdaki Brevo testleriyle; kuyruğun uyarıyla aynı transaction'da olduğu `UyariKaydindaHataOlursa…` testiyle. Not: deneme döngüsünün kendisi (3 deneme) otomatik test edilmedi. | |
| | 9 | | Nominatim (OpenStreetMap) ile adresten konum bulma, JSON ayrıştırma | `HaritaServisi.AdresBul` / `Ayristir` | `NominatimYanitiAyristirilir` (6 basamağa yuvarlama), `BozukHaritaYanitiIsKuraliHatasiOlur` (boş sonuç, HTML, koordinatsız). | |
| | 10 | | Sade uyarı için sistem istemi (prompt) ve JSON şeması tasarımı | `SadeUyariIstemi` | `Istem_KaynakMetinEtiketIcindeVeriOlarakVerilir`: kaynak `<kaynak_duyuru>` içinde, sistem istemi içindeki talimatların uygulanmamasını ve sayı uydurulmamasını söylüyor. | |
| | 10 | | Anthropic C# SDK ile Claude çağrısı, hata türleri, yedek model | `ClaudeIstemcisi` | Anahtarsız yol: `KuralTabanliYedekGecerliTaslakUretir`. Hafta 10'da geçersiz anahtarla gerçek çağrı → 401 → kural tabanlı yedek denendi (Haftalik-Ilerleme H10). Not: geçerli anahtar tanımlı olmadığı için gerçek Claude yanıtı bu tarihte denenmedi. | |
| | 10 | | AI çıktısını doğrulama kuralları (uydurma sayı, bölge adı, cümle uzunluğu) | `CiktiDogrulayici` | `GecerliAiCiktisiKabulEdilir`, `KaynaktaOlmayanSayiUydurmaSayilir`, `BosBozukVeyaUygunOlmayanCiktiReddedilir` (4 durum), `BolgeAdiGecmeyenMetinBolgeyeOzelSayilmaz`; masaüstünde `UydurmaSayiliAiCiktisiReddedilir_…`. | |
| | 11 | | Haversine formülü ve en yakın alan sıralaması | `KonumHesap`, `ToplanmaAlaniManager.EnYakinlar` | `AyniNoktaArasiMesafeSifir`, `BingolElazigMesafesiYaklasik` (≈112 km), `MesafeSimetrik`, `YurumeSuresiYukariYuvarlanir`, `HataliKoordinatReddedilir`; masaüstünde İstanbul–Ankara ≈349 km. | |
| | 11 | | Leaflet + OpenStreetMap harita sayfası, WebView2 ile masaüstüne gömme | `HaritaSayfasi`, `FrmToplanmaHaritasi`, `Harita.cshtml` | Temiz kurulumda `/ToplanmaAlani/Harita?bolgeId=1` → 200; masaüstü harita Hafta 11'de ekran görüntüsüyle kontrol edildi. Not: harita görüntüsü otomatik test edilmiyor. | |
| | 10 | | AI yokken çalışan kural tabanlı özetleyici | `KuralTabanliOzetleyici` (kurum adındaki "Acil" kelimesi hatası testte bulunup düzeltildi) | `KuralTabanliYedekGecerliTaslakUretir` (tür Deprem, seviye Dikkat), `KurumAdindakiAcilKelimesiSeviyeyiAcilYapmaz` (düzeltilen hatanın regresyon testi). | |
| | 12 | | Pano metrikleri ve "erişim" tanımı, toplulaştırma sorguları, görselleştirme seçenekleri | `IstatistikRepository`, `IstatistikHesap`, `FrmYonetimPanosu`, `Istatistik/Index.cshtml` | `IstatistikHesapTestleri` (26 test: payda 0 → "—", boş günler 0, günlük/aylık trend, geçersiz dönem, boş veritabanı); `SeviyeTercihi_…` panodaki erişim sayısının panelle aynı kuralla hesaplandığını gerçek veritabanında doğruluyor. | |
| | 12 | | CSV dışa aktarma (Excel uyumu, formül enjeksiyonu) | `CsvYazici` | `Csv_AyiriciVeTirnakIcerenAlanTirnaklanir`, `Csv_FormulEnjeksiyonunaKarsiTekTirnakEklenir` (4 durum), `Csv_BomIleBaslar…`; HTTP üzerinden indirme: `YoneticiPanoyuGorurVeCsvIndirir`. | |
| | 13 | | Test senaryoları ve sınır durumu önerileri, `WebApplicationFactory` ile HTTP testleri | `AfetErkenUyari.Tests`, `AfetErkenUyari.Masaustu.Tests` | Testler çalıştırıldı: 89/89 + 12/12 geçti; testlerden sonra veritabanında `tst_` kaydı kalmadığı sorguyla kontrol edildi. | |
| | 13 | | Gizli sekmede kaybolan satır renginin ayıklanması | `RowPrePaint` düzeltmesi (Test-Raporu §4) | Düzeltme öncesi/sonrası ekran görüntüsüyle karşılaştırıldı (Test-Raporu §4). | |
| | 14 | | README ve teknik dokümantasyon taslağı | `README.md`, `Teknik-Dokumantasyon.md` | README adımlarıyla boş klasörde ve yeni veritabanında sıfırdan kurulum yapıldı: derleme 0 hata, testler geçti, örnek yöneticiyle 9 sayfa açıldı. Belgelerdeki düğme adları koddaki adlarla karşılaştırıldı. | |
| | 15 | | Demo senaryosu, sunum taslağı, olası jüri soruları | `Final-Demo-ve-Sunum.md` | Demo adımlarındaki ekran/düğme adları kodla karşılaştırıldı. Not: demonun baştan sona provası öğrenci tarafından yapılmalı. | |

## Sözlüde açıklamaya hazırlanılacak AI kaynaklı parçalar
1. `UyariRepository.Ekle` — `SqlTransaction`, `Commit`/`Rollback`, `SCOPE_IDENTITY()`.
2. `UyariRepository.KullaniciIcinGecerliUyarilar` — `EXISTS` alt sorgusu, seviye ve tarih filtreleri.
3. `KimlikDogrulamaManager.GirisYap` — `BCrypt.Verify`, deneme sayacı, kilit süresi.
4. `Oturum` — statik sınıf, hareketsizlik süresi, `YoneticiGerekli()`.
5. `ArayuzYardimci.Calistir` — hata türüne göre farklı mesaj (`IsKuraliHatasi` / `YetkisizErisimHatasi` / `SqlException`).
6. `BildirimManager.BekleyenleriGonder` — deneme döngüsü, artan bekleme, kalıcı/geçici hata ayrımı (Hafta 9).
7. `BrevoEpostaGonderici.Gonder` — HTTP isteği, `api-key` başlığı, durum koduna göre hata türü, `messageId` ayrıştırma (Hafta 9).
8. `HaritaServisi.AdresBul` — URL kodlama, User-Agent, zaman aşımı, 429 yönetimi, JSON yanıtını okuma (Hafta 9).
9. `SadeUyariIstemi.Sistem` — her kuralın neden konduğu; kaynağın neden etiket içinde verildiği (Hafta 10).
10. `CiktiDogrulayici.IcerigiDogrula` — uydurma sayı kontrolü, bölge adı kontrolü, uyarı/hata ayrımı (Hafta 10).
11. `SadeUyariManager.TaslakUret` — AI → doğrulama → kural tabanlı yedek → günlük akışı (Hafta 10).
12. `KonumHesap.MesafeKm` — Haversine formülünün her satırı (radyan dönüşümü, a, atan2) (Hafta 11).
13. `ToplanmaAlaniManager.Kaydet` — koordinat zorunluluğu ve 50 km kuralı (Hafta 11).
14. `IstatistikRepository.UyariErisimleri` — alt sorgular, `COUNT(DISTINCT)`, `@bas IS NULL OR ...` ile isteğe bağlı dönem (Hafta 12).
15. `IstatistikHesap.Trend` — günlük/aylık seçimi, boş günleri 0 ile doldurma (Hafta 12).
16. `CsvYazici.Alan` — tırnaklama kuralı ve formül enjeksiyonu (Hafta 12).
17. `TestOrtami` — `WebApplicationFactory`, test verisini oluşturma/silme sırası (yabancı anahtarlar) (Hafta 13).

> Hafta 10'un uygulama içindeki AI günlüğü (istem + ham çıktı + doğrulama) `YapayZekaKayitlari` tablosunda tutulur ve
> masaüstünde *Uyarı Yayını → Yapay Zekâ Günlüğü*, web'de `/Uyari/YapayZekaGunlugu` sayfasından okunur.
