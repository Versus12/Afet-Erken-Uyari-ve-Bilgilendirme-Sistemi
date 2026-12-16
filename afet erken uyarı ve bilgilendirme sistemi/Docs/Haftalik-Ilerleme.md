# Haftalık İlerleme (Hafta 3 – 15)

Kaynak: *P14 — Afet Erken Uyarı ve Bilgilendirme Sistemi* ders paketi.
Teknoloji: C#, .NET Framework 4.7.2, Windows Forms, Microsoft SQL Server, ADO.NET, BCrypt.Net-Next.

---

## Hafta 3 · Kurulum, Mimari ve Veri Modeli ✅
**Teslim:** GitHub deposu (README + .gitignore) · ER diyagramı · Mimari şema

- [x] Visual Studio 2022 + .NET Framework 4.7.2 Windows Forms projesi
- [x] Katmanlı klasör yapısı: `Entities/`, `Data/`, `Business/`, sunum (`Frm*.cs`)
- [x] `.gitignore` (bin/obj/.vs/packages hariç tutulur), `README.md`
- [x] ER diyagramı → [ER-Diyagrami.md](ER-Diyagrami.md)
- [x] Mimari şema → [Mimari-Sema.md](Mimari-Sema.md)

## Hafta 4 · Veritabanı Tasarımı ve Veri Erişim Katmanı ✅
**Teslim:** Şema scriptleri · Örnek veriyle dolu veritabanı · CRUD veri erişim kodu

- [x] `Database/01_Sema.sql` — 7 tablo, PK/FK, CHECK, UNIQUE, indeksler (tekrar çalıştırılabilir)
- [x] `Database/02_OrnekVeri.sql` — KVKK'ya uygun sentetik veri (8 bölge, 3 kullanıcı, 3 uyarı, 10 rehber, 5 toplanma alanı)
- [x] `Database/03_TestSorgulari.sql` — JOIN, N-N, toplulaştırma ve kısıt deneme sorguları
- [x] `Data/*Repository.cs` — parametreli SQL ile CRUD; uyarı ekleme **transaction** içinde

## Hafta 5 · Kullanıcı Yönetimi ve Kimlik Doğrulama ✅
**Teslim:** Çalışan kayıt/giriş · Rol tabanlı erişim · Kısa güvenlik notu

- [x] Kayıt (`FrmKayit`) ve giriş (`FrmGiris`) akışı
- [x] BCrypt parola hash + salt, parola kuralları
- [x] Oturum yönetimi (30 dk hareketsizlik), çıkış yap
- [x] Rol tabanlı erişim: vatandaş / yönetici (arayüz + iş katmanı)
- [x] 5 hatalı denemede geçici kilit
- [x] [Guvenlik-Notu.md](Guvenlik-Notu.md)

## Hafta 6 · Çekirdek Modül A: Bölge ve Abonelik ✅
**Teslim:** Çalışan Bölge ve Abonelik · kod ve kısa açıklama

- [x] Bölge modeli + yönetici CRUD ekranı (`FrmBolgeYonetimi`)
- [x] Abonelik ilişkisi (Kullanıcı–Bölge N-N), `FrmAbonelik`
- [x] Tercih yönetimi: bildirim kanalı, minimum uyarı seviyesi, aktif/durdur
- [x] İş kuralları: aynı bölgeye tekrar abonelik yok, en fazla 10 abonelik, bağlı kaydı olan bölge silinemez, sahiplik kontrolü

## Hafta 7 · Çekirdek Modül B: Uyarı Yayını ve Hazırlık Rehberi ✅
**Teslim:** Çalışan Uyarı Yayını ve Hazırlık Rehberi · kod ve kısa açıklama

- [x] Uyarı modeli (tür, seviye, yayın/bitiş tarihi, aktiflik)
- [x] Bölgeye hedefleme (birden çok bölge, `UyariBolgeleri`), "tümünü seç"
- [x] Yayın öncesi onay + "kaç aboneye ulaşacak" bilgisi, yayından kaldırma
- [x] Hazırlık rehberi: afet türü × aşama (Önce/Sırasında/Sonra); herkes okur, yönetici düzenler
- [x] İş kuralları: en az bir bölge, başlık/mesaj uzunluğu, bitiş > yayın, en fazla 30 gün geçerlilik

## Hafta 8 · VİZE: Ara Sürüm, Entegrasyon ve Sözlü Hazırlık ✅
**Teslim:** Çalışan ara sürüm (etiketli) · Güncel AI kullanım günlüğü · Kısa ilerleme raporu

- [x] Modüllerin uçtan uca entegrasyonu (`FrmAnaMenu`): giriş → abonelik → uyarı → bildirim
- [x] Uygulama içi bildirim: 60 sn'de bir yenileme, yeni uyarıda ses + durum çubuğu
- [x] Toplanma alanları listesi (bölge / "abone olduğum bölgeler" filtresi) — harita Hafta 11'de
- [x] Bilinen hataların giderilmesi (bkz. [Vize-Ilerleme-Raporu.md](Vize-Ilerleme-Raporu.md))
- [x] Uçtan uca entegrasyon testi (25 senaryo + 16 form testi, tamamı geçti)
- [x] Demo senaryosu → [Demo-Senaryosu.md](Demo-Senaryosu.md)
- [x] AI kullanım günlüğü → [AI-Kullanim-Gunlugu.md](AI-Kullanim-Gunlugu.md)
- [ ] **Git etiketi:** `git tag -a v0.8.0 -m "Vize ara sürüm"` ve `git push origin v0.8.0` (commit sonrası öğrenci tarafından)

## Hafta 9 · Harici API Entegrasyonu: Harita / Bildirim ✅
**Teslim:** Çalışan API entegrasyonu · Hata yönetimi

- [x] **Bildirim kanalı sadeleştirildi:** SMS kaldırıldı; kanallar yalnızca *Uygulama içi* ve *E-posta*. E-posta, kullanıcının kayıtlı adresine gider (ayrı bir "mail" adresi yok). Eski SMS abonelikleri `01_Sema.sql` ile E-posta'ya çevrildi; `CK_Abonelikler_Kanal` güncellendi.
- [x] **Bildirim API'si (e-posta):** Brevo REST API (`POST /v3/smtp/email`, `api-key` başlığı) → `BrevoEpostaGonderici`. Anahtar yoksa **deneme modu**: e-posta `.eml` dosyası olarak `%LOCALAPPDATA%\AfetErkenUyari\GidenEpostalar` klasörüne yazılır.
- [x] **Toplu bildirim:** Uyarı yayınlanınca e-posta kuyruğu (`Bildirimler` tablosu) uyarıyla **aynı transaction** içinde oluşturulur; her kişiye bir uyarı için tek e-posta (`UQ_Bildirimler`). `BildirimManager` kuyruğu sırayla gönderir.
- [x] **Hata yönetimi:** 10 sn zaman aşımı; geçici hatada (zaman aşımı, 429, 5xx) en fazla 3 deneme ve artan bekleme; kalıcı hatada (400) hemen "Başarısız"; yanlış anahtarda (401/403) kalan gönderimler durur. E-posta hatası uyarı yayınını geri almaz. Yönetici "E-posta Gönderim Kayıtları" ekranından başarısızları yeniden dener.
- [x] **Hız sınırı (rate limit):** e-postalar arasında en az 250 ms; harita servisine saniyede en fazla 1 istek; 429 yanıtındaki `Retry-After` dikkate alınır.
- [x] **Harita API'si:** OpenStreetMap Nominatim ile **adresten konum bulma** (toplanma alanı formunda "Adresten Konum Bul"); yanıt (JSON) ayrıştırılıp enlem/boylam alanlarına yazılır. "Haritada aç" seçili alanı OpenStreetMap'te gösterir.
- [x] **Anahtar ortam değişkeninde:** `AFET_EPOSTA_API_ANAHTARI`, `AFET_EPOSTA_GONDEREN` (isteğe bağlı `AFET_HARITA_URL`). Depoda anahtar yok.
- [x] Test: masaüstü iş katmanı 24/24, web 16/16 senaryo (gerçek Nominatim ve Brevo çağrıları dahil).

## Hafta 10 · Yapay Zekâ Bileşeni: Duyuru Özetleme ve Sade Uyarı ✅
**Teslim:** Çalışan yapay zekâ bileşeni · AI kullanım günlüğü

- [x] **Metin özetleme + sade dil:** Yönetici kurumun (AFAD, MGM, valilik) teknik duyurusunu yapıştırır; sistem seçili bölgeler için kısa, sade, bölgeye özel bir uyarı taslağı üretir (başlık, mesaj, önerilen seviye ve afet türü).
- [x] **Model/LLM API:** Anthropic'in resmî C# SDK'sı (`Anthropic` 13.8.0) ile Claude (`claude-opus-5-5`). Yapılandırılmış çıktı (JSON şeması) kullanılır; güvenlik reddinde sunucu tarafı yedek model (`fallbacks: default`) devreye girer. Anahtar ortam değişkeninde: `ANTHROPIC_API_KEY`.
- [x] **İstem tasarımı:** Sabit sistem istemi (9 kural: yalnızca kaynaktaki bilgi, sayı/adres uydurmama, bölge adını geçirme, en fazla 4 kısa cümle, son cümle eylem, seviye ölçütleri). Kaynak metin `<kaynak_duyuru>` etiketleri içinde **veri** olarak verilir (istem enjeksiyonuna karşı).
- [x] **Çıktı doğrulama (`CiktiDogrulayici`):** boş/bozuk JSON, `uygun=false`, uzunluklar, seviye 1-4, afet türü listede, **kaynakta olmayan sayı** (uydurma bilgi), kaynakta olmayan internet adresi, hedef bölgenin anılmaması → HATA; 25 kelimeyi aşan cümle, 4'ten fazla cümle → UYARI.
- [x] **Hatalı/boş çıktı yönetimi:** AI hata verirse, anahtar yoksa ya da çıktı doğrulanamazsa **kural tabanlı özetleyici** devreye girer (anahtar kelimeyle seviye/tür, kaynaktan kısa cümleler, sabit eylem cümlesi); neden kural tabanlı taslak gösterildiği ekranda yazar.
- [x] **İnsan onayı:** Taslak asla otomatik yayınlanmaz; geçerliyse yayın formuna aktarılır, yönetici okuyup düzeltip yayınlar.
- [x] **AI günlüğü:** Her denemenin istemi, ham çıktısı, doğrulama notları, süresi `YapayZekaKayitlari` tablosunda; "Yapay Zekâ Günlüğü" ekranından okunur.
- [x] Proje paket yapısı `packages.config` → `PackageReference`'a taşındı (SDK bağımlılıkları için); C# dil sürümü `latest`.
- [x] Test: masaüstü 23/23 + 9 form, web 12/12 (anahtarsız) ve 12/12 (geçersiz anahtarla gerçek Claude çağrısı → 401 → kural tabanlı yedek).

## Hafta 11 · İleri Modül: Toplanma Alanı Haritası Modülü ✅
**Teslim:** Çalışan Toplanma Alanı Haritası Modülü · İlgili kod ve kısa açıklama

- [x] **Toplanma alanı modeli:** `ToplanmaAlanlari` (bölgeye bağlı, adres, kapasite, enlem/boylam). Örnek veriye her bölge için koordinatlı alan eklendi (9 alan).
- [x] **En yakın hesaplama:** `KonumHesap.MesafeKm` — Haversine formülü (R = 6371 km); `ToplanmaAlaniManager.EnYakinlar` alanları mesafeye göre sıralar (eşitlikte büyük kapasite önce), en yakın 3 alanı mesafe ve tahmini yürüme süresiyle (4,5 km/sa) döndürür.
- [x] **Konum girişi:** bölge merkezi, adres (Hafta 9 harita API'si / Nominatim), enlem-boylam; web'de ayrıca tarayıcı konumu ("Konumumu kullan") ve haritaya tıklama.
- [x] **Harita gösterimi:** Leaflet 1.9.4 + OpenStreetMap. Masaüstünde Microsoft Edge WebView2 bileşeni içinde (`FrmToplanmaHaritasi`), web'de `/ToplanmaAlani/Harita`. En yakın alan kırmızı, diğer 2 yakın alan turuncu; konumdan en yakına kesikli çizgi.
- [x] **İş kuralları:** (1) haritada gösterilebilmesi için koordinat zorunlu; (2) alan, bölgesinin merkezine en fazla 50 km uzakta olmalı (yanlış bölge / ters yazılmış koordinat yakalanır); (3) en yakın alan 10 km'den uzaksa uyarı; (4) koordinatsız eski kayıtlar hesaba katılmaz ve sayısı bildirilir; (5) enlem/boylam aralık kontrolü.
- [x] **Entegrasyon:** abonelik modülü ("yalnızca abone olduğum bölgeler" filtresi, varsayılan konum = abone olunan ilk bölge), Hafta 9 harita API'si (adres → koordinat), toplanma alanı yönetimi (kayıt kuralları).
- [x] Test: masaüstü 23/23 (Haversine bilinen mesafeler: İstanbul-Ankara 349 km, Bingöl-Elazığ 113 km), WebView2 haritası görüntüyle doğrulandı; web 14/14 + tarayıcıda haritaya tıklama. Hafta 9 ve 10 testleri yeniden geçti.

---

## Hafta 12 · Raporlama/Bildirim: Yönetim Panosu ve İstatistik ✅
**Teslim:** Çalışan rapor/pano · dışa aktarma

- [x] **Abonelik/uyarı istatistikleri:** aktif vatandaş, abone kişi ve abone oranı, aktif abonelik ve kişi başı abonelik, kanal tercihi; dönemde yayınlanan / yayında / kaldırılan uyarı; yapay zekâ taslağı geçerlilik oranı.
- [x] **Erişim ("kaç kişiye ulaştı"):** uyarı başına *bölgedeki abone*, *ulaşılan kişi* (aktif abonelik + `Seviye ≥ MinSeviye`, tekil kişi — panelde uyarıyı gösteren kuralın aynısı) ve *filtrelenen kişi*; e-posta başarılı/başarısız (gerçek `Bildirimler` kayıtları).
- [x] **Toplulaştırma sorguları** `IstatistikRepository`'de (`COUNT`, `COUNT(DISTINCT)`, alt sorgular, `@bas` dönem parametresi); **metrik hesapları** `IstatistikHesap` / `IstatistikManager.Hesapla`'da (yüzde, ortalama, dağılım, trend).
- [x] **Grafikler:** zamana göre uyarı (31 günden kısa dönemde günlük, uzunda aylık; boş günler 0), seviye, afet türü, bölgelere göre abone, kanal tercihi. Masaüstünde .NET `Chart` kontrolü (`FrmYonetimPanosu`), web'de kütüphanesiz CSS çubuklar (`/Istatistik`). Eksen 0'dan başlar, her çubukta sayı yazılı.
- [x] **Dışa aktarma:** uyarı erişim tablosu ve bölge tablosu CSV (`;` ayırıcı, UTF-8 BOM, formül enjeksiyonu koruması).
- [x] **Yanıltıcı sonuçlara karşı:** payda 0 → "—" (%0 değil); kimseye ulaşmayan uyarı sarı + "Veri notları" nedenini açıklar (ör. seviye tercihi); abonesiz / toplanma alanı olmayan bölgeler kırmızı.
- [x] Kural tabanlı **özet metni** (her cümle bir metrikten üretilir, sayılarla çelişmez).
- [x] Yetki: menüde yalnızca yönetici + iş katmanında `YoneticiGerekli()` / `YoneticiOlmali()`.

## Hafta 13 · Test ve Hata Ayıklama ✅
**Teslim:** Test dosyaları · Test sonuç raporu · Düzeltilen hata listesi → [Test-Raporu.md](Test-Raporu.md)

- [x] `AfetErkenUyari.Tests` (xUnit, .NET 9): 67 birim + 14 veritabanı entegrasyon + 8 HTTP uçtan uca test (16.12.2026'da AI günlüğü doğrulaması için 18 test eklendi).
- [x] `AfetErkenUyari.Masaustu.Tests` (xUnit, .NET Framework 4.7.2): 12 birim test (masaüstü kopyası farklılaşmasın).
- [x] Sınır ve hata senaryoları: payda 0, boş veritabanı, geçersiz dönem, CSV özel karakterleri, bozuk API/AI yanıtı, yetkisiz erişim, CSRF jetonsuz form.
- [x] Entegrasyon testleri kendi `tst_` verisini oluşturup siler; gerçek kayıtlara dokunmaz.
- [x] Sonuç: **101/101 geçti**. Bir hata (masaüstü pano satır renkleri) adım adım ayıklanıp raporlandı; 6 düzeltme listelendi; 4 bilinen sınırlama kayıtlı.

## Hafta 14 · Dokümantasyon, Arayüz İyileştirme ve Dağıtım Hazırlığı ✅
**Teslim:** Tamamlanmış README · Teknik dokümantasyon · Güncellenmiş arayüz

- [x] Kök **README** baştan yazıldı: gereksinimler, 5 adımda kurulum, ortam değişkenleri tablosu, kullanım, testler, belgeler, sürüm geçmişi.
- [x] **Teknik dokümantasyon** ([Teknik-Dokumantasyon.md](Teknik-Dokumantasyon.md)): mimari, veri modeli, modüller, pano metrikleri, web uç noktaları (HTTP API), harici servisler, yapılandırma, dağıtım ve olası dağıtım sorunları, sınırlamalar.
- [x] **Arayüz / erişilebilirlik:** web'de aktif menüde `aria-current`, sürüm numarası koddan (`<Version>`); masaüstünde menü düğmelerinde Alt + harf kısayolları, ana menü ve panoda F5 = yenile, panoda Esc = kapat, pencere başlığında sürüm.
- [x] **Ortam değişkenleri ve dağıtım:** anahtarlar yalnızca ortam değişkeninde; web bağlantısı `ConnectionStrings__AfetDB` ile de verilebilir; `dotnet publish` ve masaüstü Release kopyalama adımları belgelendi.
- [x] **Temiz ortamda kurulum doğrulandı:** depo dosyaları boş bir klasöre kopyalandı, README adımlarıyla **yeni bir veritabanı** (`AfetKurulumTesti`) oluşturuldu, tüm çözüm Release derlendi (0 hata), 71 + 12 test bu veritabanında geçti, web sitesi açılıp örnek `yonetici` hesabıyla 9 sayfa (pano dahil) 200 döndü. Test veritabanı sonra silindi.
- [x] Gizli anahtar depoda yok (`git grep` ile kontrol edildi).

## Hafta 15 · Final Entegrasyon ve Savunma Hazırlığı ✅
**Teslim:** Final sürüm (etiketli) · Final teknik dokümantasyonu · Sunum ve demo → [Final-Demo-ve-Sunum.md](Final-Demo-ve-Sunum.md)

- [x] Tüm modüller iki istemcide entegre: yönetici masaüstünden yayınlar → vatandaş web'de görür → pano iki istemcide aynı sayıları gösterir.
- [x] Uçtan uca senaryo doğrulandı (entegrasyon testi `SeviyeTercihi_UyariErisiminiVePanoyuDogruEtkiler`: abonelik → yayın → panel → pano → abonelik durdurma).
- [x] Sürüm **1.0.0** (masaüstü `AssemblyVersion`, web `<Version>`, alt bilgi ve pencere başlığı).
- [x] 14 adımlı demo senaryosu, 10 slaytlık sunum taslağı ve jüri sorularına hazırlık notları.
- [ ] Git etiketi `v1.0.0` — commit ve etiketi öğrenci atar (komutlar Final-Demo-ve-Sunum.md §E).
