# Final Savunması: Demo Senaryosu ve Sunum Taslağı (Hafta 15)

Sürüm: **v1.0.0**. Süre önerisi: sunum 6–7 dk + demo 8 dk + soru-cevap.
Bu belge bir **taslaktır**; anlatımı kendi cümlelerinizle yapın ve demoyu en az bir kez baştan sona prova edin.

## A. Demo öncesi hazırlık (prova listesi)
- [ ] SQL Server çalışıyor; masaüstü uygulaması ve web sitesi (`dotnet run --project AfetErkenUyari.Web`) açılıyor.
- [ ] `dotnet test AfetErkenUyari.Tests` → 89/89 yeşil (ekranda gösterilecekse önceden çalıştırın, ~5 sn).
- [ ] Yönetici ve iki vatandaş hesabının şifresi elinizde (şifre dosyasından; ekrana yansıtmayın).
- [ ] Demo için örnek kurum duyurusu panoda hazır (aşağıda).
- [ ] İnternet yoksa: harita karoları görünmez ama en yakın alan listesi çalışır; AI anahtarı yoksa kural tabanlı taslak çalışır — bunu söyleyin, saklamayın.

Örnek duyuru (AI demosu için):
> Bingöl Valiliği: Bugün saat 14.20'de Bingöl merkezde 4,8 büyüklüğünde deprem meydana gelmiştir. Artçı sarsıntılar bekleniyor. Hasarlı binalara girilmemesi, vatandaşların toplanma alanlarında beklemesi rica olunur.

## B. Demo senaryosu (uçtan uca, ≈ 8 dk)

| # | Ekran | Adım | Ne kanıtlanıyor? | Hafta |
|---|---|---|---|---|
| 1 | Web | Kayıt ol: zayıf şifre dene → hata; geçerli şifreyle yeni vatandaş hesabı. | Doğrulama, BCrypt | 5 |
| 2 | Web | *Aboneliklerim* → Bingöl/Merkez, kanal "Uygulama içi", en düşük seviye **Tehlike**. Aynı bölgeyi tekrar dene → hata. | N-N ilişki, iş kuralı | 6 |
| 3 | Web | `/Istatistik` adresini elle yaz → "Erişim engellendi". | Rol tabanlı erişim (sunucuda) | 5, 12 |
| 4 | Masaüstü | `yonetici` ile giriş → *Uyarı Yayını* → bölgeyi seç → *Yapay Zekâ ile Taslak...* → örnek duyuruyu yapıştır → taslak üret. Doğrulama notlarını göster; taslağı forma aktar. | AI bileşeni, çıktı doğrulama, insan onayı | 10 |
| 5 | Masaüstü | Seviyeyi önce **Dikkat** yap, Bingöl/Merkez'e yayınla → "ulaşacak abone" sayısını göster. | Hedefleme | 7 |
| 6 | Web (vatandaş) | Panel: Dikkat uyarısı **görünmüyor** (tercih Tehlike). | Seviye filtresi | 6–8 |
| 7 | Masaüstü | Aynı duyuruyu **Acil** olarak yayınla. | | 7 |
| 8 | Web (vatandaş) | ≤ 60 sn içinde bildirim + kırmızı uyarı kartı. | Uygulama içi bildirim | 8 |
| 9 | Web (vatandaş) | *Toplanma Alanları → Harita ve en yakın alan* → "Bingöl / Merkez" seç → en yakın alan kırmızı, mesafe ve yürüme süresi. | Haversine, harita | 11 |
| 10 | Masaüstü | *Pano ve İstatistik* → "Son 7 gün": Dikkat uyarısında **Ulaşılan 0, Filtrelenen 1**; Acil'de **Ulaşılan 1**. Veri notunu oku. Grafikler. | Erişim ölçümü, metrikler | 12 |
| 11 | Masaüstü | *CSV: Uyarı erişimi* → kaydet → Excel'de aç (Türkçe karakterler doğru). | Dışa aktarma | 12 |
| 12 | Web | Aynı panoyu `/Istatistik` sayfasında göster: iki istemci aynı veriyi gösteriyor. | Ortak veritabanı | 12 |
| 13 | Terminal | `dotnet test AfetErkenUyari.Tests` → 89 yeşil (önceden alınmış çıktı da olur). | Testler | 13 |
| 14 | Masaüstü | Demo uyarılarını *Yayından kaldır*. | Yaşam döngüsü | 7 |

**Kapanış:** "Bölge/abonelik, uyarı yayını, hazırlık rehberi, toplanma alanı haritası, bildirim ve yönetim paneli —
PDF'teki altı modülün hepsi masaüstü ve web'de uçtan uca çalışıyor; 101 otomatik test geçiyor; sürüm `v1.0.0`."

## C. Sunum taslağı (10 slayt)

| # | Başlık | İçerik (madde) |
|---|---|---|
| 1 | Afet Erken Uyarı ve Bilgilendirme Sistemi | Ad, ders, P14, v1.0.0 |
| 2 | Problem | Risk bilgisi ve hazırlık yönergeleri dağınık kanallarda; uyarı herkese aynı ve teknik dilde |
| 3 | Çözüm | Bölgeye abone ol → yalnızca kendi bölgen ve seçtiğin önem seviyesindeki uyarılar; sade dil; en yakın toplanma alanı |
| 4 | Mimari | Sunum / İş / Veri; iki istemci (WinForms + ASP.NET Core) tek SQL Server; yetki iki katmanda (diyagram: Teknik-Dokumantasyon §2) |
| 5 | Veri modeli | 9 tablo; iki N-N ilişki (Abonelik, UyariBolgeleri); kısıtlar ve transaction |
| 6 | Yapay zekâ | Duyuru → Claude → JSON → doğrulama (uydurma sayı, bölge adı, uzunluk) → kural tabanlı yedek → insan onayı → günlük |
| 7 | Harita ve bildirim | Haversine ile en yakın alan, Leaflet + OSM; e-posta kuyruğu, 3 deneme, hız sınırı |
| 8 | Yönetim panosu | "Kaç kişiye ulaştı?" tanımı; payda 0 → "—"; boş günler 0; CSV |
| 9 | Test ve kalite | 101 test (birim + entegrasyon + uçtan uca); ayıklanan hata örneği; bilinen sınırlamalar |
| 10 | Değerlendirme | Artı/eksiler, ölçeklendirme, yeniden yapsam (aşağıda) |

## D. Olası jüri soruları için hazırlık notları
Ezber cevap değildir; kendi kodunuzu göstererek anlatın.

1. **Sistemi uçtan uca anlat.** Yukarıdaki demo sırası = veri akışı: kullanıcı → abonelik → uyarı (AI taslak) → hedefleme → bildirim → harita → pano.
2. **Mimari kararlarının artı/eksileri:**
   - Artı: katmanlı yapı sayesinde yetki iş katmanında; dış servisler arayüz (`IEpostaGonderici`, `IYapayZekaIstemcisi`) arkasında, yoksa sistem yine çalışıyor; saf hesap sınıfları kolay test ediliyor.
   - Eksi: iş kuralları iki projede kopya (değişiklik iki yerde); masaüstü veritabanına doğrudan bağlanıyor; e-posta gönderimi istek içinde, sırayla.
3. **Yapay zekâyı nerede, neden kullandın?** (a) Ürünün içinde: teknik duyuruyu bölgeye özel sade uyarıya çevirmek (H10) — çünkü kural tabanlı yöntem anlamı yeniden yazamıyor. AI çıktısı asla doğrudan yayınlanmıyor. (b) Geliştirirken: mimari, SQL, test senaryosu ve doküman taslakları için; hepsi AI günlüğünde, sözlüde açıklanabilir.
4. **Nasıl ölçeklendirirsin?** Ortak iş kuralları kütüphanesi (.NET Standard); masaüstü web API'si üzerinden; e-posta ve bildirim için arka plan kuyruğu; push bildirimi; okuma yoğun sorgular için önbellek ve indeks; çok sunuculu web için oturum çerezinin anahtar paylaşımı.
5. **Yeniden yapsan neyi farklı yapardın?** Tek iş katmanı kütüphanesiyle başlardım; testleri haftalık modüllerle birlikte yazardım (Hafta 13'e bırakmadan); yayın anında uygulama içi alıcıları da kaydederdim (erişim geçmişi kesin olsun).

## E. Son sürüm etiketleme
Final sürüm Git'te `v1.0.0` etiketiyle işaretlenir (komutları öğrenci çalıştırır):
```powershell
git add -A
git commit -m "Hafta 12-15: yönetim panosu, testler, dokümantasyon, final sürüm (v1.0.0)"
git tag -a v1.0.0 -m "Final sürüm"
git push origin master --tags
```
