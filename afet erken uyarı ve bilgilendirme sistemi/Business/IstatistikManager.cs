using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using afet_erken_uyarı_ve_bilgilendirme_sistemi.Data;
using afet_erken_uyarı_ve_bilgilendirme_sistemi.Entities;

namespace afet_erken_uyarı_ve_bilgilendirme_sistemi.Business
{
    /// <summary>
    /// Hafta 12 · Metrik / hesap mantığı. Veritabanına dokunmaz (saf fonksiyonlar),
    /// bu yüzden birim testleri veritabanı olmadan çalışır (Hafta 13).
    /// </summary>
    public static class IstatistikHesap
    {
        /// <summary>Trend grafiği bu kadar güne kadar GÜNLÜK, daha uzun dönemde AYLIK gösterilir.</summary>
        public const int GunlukTrendSiniri = 31;

        private static readonly CultureInfo Tr = new CultureInfo("tr-TR");

        /// <summary>
        /// Yüzde hesabı. Payda 0 ise null döner: "veri yok" ile "%0" aynı şey değildir
        /// (ör. hiç e-posta gönderilmediyse başarı oranı %0 gösterilirse yanıltıcı olur).
        /// </summary>
        public static double? Yuzde(int pay, int payda)
        {
            if (pay < 0 || payda < 0) throw new ArgumentOutOfRangeException("pay", "Sayılar negatif olamaz.");
            if (payda == 0) return null;
            return Math.Round(pay * 100.0 / payda, 1);
        }

        /// <summary>Ortalama; eleman yoksa null.</summary>
        public static double? Ortalama(int toplam, int adet)
        {
            return adet == 0 ? (double?)null : Math.Round((double)toplam / adet, 1);
        }

        /// <summary>
        /// Dönem başlangıcı. gun = 0 → tüm zamanlar (null). Yalnızca listedeki dönemler kabul edilir.
        /// Başlangıç günün başına (00:00) yuvarlanır: "son 7 gün" bugün dahil 7 takvim günüdür.
        /// </summary>
        public static DateTime? DonemBaslangici(int gun, DateTime simdi)
        {
            if (Array.IndexOf(IstatistikDonemleri.Tumu, gun) < 0)
                throw new IsKuraliHatasi("Geçersiz dönem seçimi.");
            return gun == 0 ? (DateTime?)null : simdi.Date.AddDays(-(gun - 1));
        }

        /// <summary>Seviye dağılımı: 4 seviyenin hepsi listelenir (sıfır olanlar dahil, en acilden başlar).</summary>
        public static List<SayimSatiri> SeviyeDagilimi(IEnumerable<UyariErisimi> uyarilar)
        {
            Dictionary<int, int> sayac = uyarilar.GroupBy(u => u.Seviye).ToDictionary(g => g.Key, g => g.Count());
            List<SayimSatiri> liste = new List<SayimSatiri>();
            for (int s = UyariSeviyeleri.EnYuksek; s >= UyariSeviyeleri.EnDusuk; s--)
                liste.Add(new SayimSatiri(UyariSeviyeleri.Ad(s), Al(sayac, s)));
            return liste;
        }

        /// <summary>Afet türü dağılımı: tüm türler, çoktan aza; eşitlikte tanım sırası korunur.</summary>
        public static List<SayimSatiri> TurDagilimi(IEnumerable<UyariErisimi> uyarilar)
        {
            Dictionary<string, int> sayac = uyarilar.GroupBy(u => u.AfetTuru).ToDictionary(g => g.Key, g => g.Count());
            return AfetTurleri.Tumu
                .Select((tur, sira) => new { Satir = new SayimSatiri(tur, Al(sayac, tur)), Sira = sira })
                .OrderByDescending(x => x.Satir.Sayi).ThenBy(x => x.Sira)
                .Select(x => x.Satir)
                .ToList();
        }

        /// <summary>
        /// Zaman içinde yayınlanan uyarı sayısı. Kısa dönemde günlük, uzun dönemde aylık gruplanır.
        /// Uyarı OLMAYAN günler/aylar da 0 olarak eklenir; aksi hâlde grafik boşlukları gizler ve yanıltır.
        /// </summary>
        public static List<SayimSatiri> Trend(IEnumerable<DateTime> tarihler, DateTime? baslangic, DateTime simdi,
                                              out string birim)
        {
            List<DateTime> liste = tarihler.ToList();
            DateTime bas = (baslangic ?? (liste.Count > 0 ? liste.Min() : simdi)).Date;
            DateTime bit = simdi.Date;
            if (bas > bit) bas = bit;

            List<SayimSatiri> satirlar = new List<SayimSatiri>();
            if ((bit - bas).TotalDays < GunlukTrendSiniri)
            {
                Dictionary<DateTime, int> sayac = liste.GroupBy(t => t.Date).ToDictionary(g => g.Key, g => g.Count());
                for (DateTime g = bas; g <= bit; g = g.AddDays(1))
                    satirlar.Add(new SayimSatiri(g.ToString("dd.MM", Tr), Al(sayac, g)));
                birim = "gün";
                return satirlar;
            }

            Dictionary<DateTime, int> aySayac = liste.GroupBy(t => new DateTime(t.Year, t.Month, 1)).ToDictionary(g => g.Key, g => g.Count());
            for (DateTime a = new DateTime(bas.Year, bas.Month, 1); a <= bit; a = a.AddMonths(1))
                satirlar.Add(new SayimSatiri(a.ToString("MMM yy", Tr), Al(aySayac, a)));
            birim = "ay";
            return satirlar;
        }

        /// <summary>
        /// Panonun üstündeki kısa özet metni. Yapay zekâ değil, kural tabanlıdır:
        /// her cümle doğrudan bir metrikten üretilir, böylece sayılarla çelişemez.
        /// </summary>
        public static List<string> OzetCumleleri(PanoVerisi p)
        {
            List<string> c = new List<string>();

            if (p.DonemUyari == 0)
                c.Add(p.DonemAdi + " içinde uyarı yayınlanmadı.");
            else
                c.Add(p.DonemAdi + " içinde " + p.DonemUyari + " uyarı yayınlandı; uyarılar toplam " + p.ToplamErisim +
                      " kez aboneye ulaştı (uyarı başına ortalama " + Sayi(p.OrtalamaErisim) + " kişi).");

            SayimSatiri enCokTur = p.TurDagilimi.FirstOrDefault(t => t.Sayi > 0);
            if (enCokTur != null) c.Add("En sık uyarı türü: " + enCokTur.Etiket + " (" + enCokTur.Sayi + ").");

            int acil = p.SeviyeDagilimi.Where(s => s.Etiket == "Acil" || s.Etiket == "Tehlike").Sum(s => s.Sayi);
            if (acil > 0) c.Add("Tehlike ve Acil seviyesindeki uyarı sayısı: " + acil + ".");

            c.Add(p.Genel.VatandasSayisi + " vatandaştan " + p.Genel.AboneKullanici + " kişi en az bir bölgeye abone (abone oranı " +
                  YuzdeYaz(p.AboneOrani) + ").");

            BolgeIstatistigi enCokAbone = p.Bolgeler.OrderByDescending(b => b.AktifAbone).FirstOrDefault();
            if (enCokAbone != null && enCokAbone.AktifAbone > 0)
                c.Add("En çok aboneye sahip bölge: " + enCokAbone.BolgeAdi + " (" + enCokAbone.AktifAbone + ").");

            if (p.EpostaToplam > 0)
                c.Add("E-posta: " + p.EpostaToplam + " kayıttan " + p.EpostaBasarili + " tanesi başarılı (" +
                      YuzdeYaz(p.EpostaBasariOrani) + "), " + p.EpostaBasarisiz + " başarısız.");
            return c;
        }

        /// <summary>
        /// Eksik / şüpheli veri uyarıları ("Yanlış/eksik veri sonucu nasıl etkiler?" sorusu).
        /// Sonucu gizlemez, yöneticiye nedenini açıklar.
        /// </summary>
        public static List<string> VeriUyarilari(PanoVerisi p)
        {
            List<string> n = new List<string>();
            List<UyariErisimi> kimseyeUlasmayan = p.Uyarilar.Where(u => u.UlasilanKisi == 0).ToList();
            if (kimseyeUlasmayan.Count > 0)
            {
                int seviyeYuzunden = kimseyeUlasmayan.Count(u => u.BolgeAbonesi > 0);
                n.Add(kimseyeUlasmayan.Count + " uyarı hiçbir aboneye ulaşmadı" +
                      (seviyeYuzunden > 0
                          ? "; bunların " + seviyeYuzunden + " tanesinde bölgede abone var ama uyarı seviyesi abonelerin seçtiği en düşük seviyenin altında."
                          : " (hedef bölgelerde aktif abone yok)."));
            }
            int abonesiz = p.Bolgeler.Count(b => b.AktifAbone == 0);
            if (abonesiz > 0) n.Add(abonesiz + " bölgede hiç aktif abone yok; bu bölgelere yayınlanan uyarılar kimseye ulaşmaz.");
            int alansiz = p.Bolgeler.Count(b => b.AlanSayisi == 0);
            if (alansiz > 0) n.Add(alansiz + " bölgede kayıtlı toplanma alanı yok.");
            int bekleyen = p.EpostaToplam - p.EpostaBasarili - p.EpostaBasarisiz;
            if (bekleyen > 0) n.Add(bekleyen + " e-posta hâlâ gönderilmeyi bekliyor; başarı oranının paydasında yer aldığı için oran geçici olarak düşük görünür.");
            n.Add("Erişim, BUGÜNKÜ aktif aboneliklere göre hesaplanır; yayından sonra abonelik açan/kapatan kişiler sonucu değiştirir. E-posta sayıları ise gerçek gönderim kayıtlarıdır.");
            return n;
        }

        public static string YuzdeYaz(double? d)
        {
            return d.HasValue ? "%" + d.Value.ToString("0.#", Tr) : "—";
        }

        public static string Sayi(double? d)
        {
            return d.HasValue ? d.Value.ToString("0.#", Tr) : "—";
        }

        private static int Al<T>(Dictionary<T, int> sozluk, T anahtar)
        {
            int deger;
            return sozluk.TryGetValue(anahtar, out deger) ? deger : 0;
        }
    }

    /// <summary>
    /// CSV dışa aktarma. Türkçe Excel'in doğrudan açabilmesi için ayırıcı noktalı virgül,
    /// kodlama UTF-8 (BOM'lu). Formül enjeksiyonuna karşı =, +, -, @ ile başlayan metinlerin başına ' eklenir.
    /// </summary>
    public static class CsvYazici
    {
        public const char Ayirici = ';';

        public static string Alan(object deger)
        {
            string s;
            if (deger == null) s = "";
            else if (deger is DateTime) s = ((DateTime)deger).ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
            else if (deger is double) s = ((double)deger).ToString("0.##", new CultureInfo("tr-TR"));
            else if (deger is bool) s = (bool)deger ? "Evet" : "Hayır";
            else s = Convert.ToString(deger, new CultureInfo("tr-TR")) ?? "";

            if (deger is string && s.Length > 0 && "=+-@".IndexOf(s[0]) >= 0) s = "'" + s;
            if (s.IndexOfAny(new[] { Ayirici, '"', '\n', '\r' }) >= 0)
                s = "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        public static string Olustur(IEnumerable<string> basliklar, IEnumerable<IEnumerable<object>> satirlar)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(string.Join(Ayirici.ToString(), basliklar.Select(b => Alan(b)))).Append("\r\n");
            foreach (IEnumerable<object> satir in satirlar)
                sb.Append(string.Join(Ayirici.ToString(), satir.Select(Alan))).Append("\r\n");
            return sb.ToString();
        }
    }

    /// <summary>Hafta 12 · Yönetim panosu. Yalnızca yönetici görür; veriyi toplar, metrikleri hesaplar.</summary>
    public class IstatistikManager
    {
        private readonly IstatistikRepository _repo = new IstatistikRepository();

        public PanoVerisi Pano(int gun)
        {
            Oturum.YoneticiGerekli();
            DateTime simdi = DateTime.Now;
            DateTime? bas = IstatistikHesap.DonemBaslangici(gun, simdi);
            return Hesapla(gun, bas, simdi, _repo.GenelSayilar(bas), _repo.Bolgeler(bas), _repo.UyariErisimleri(bas));
        }

        /// <summary>Ham sayılardan pano verisini üretir (veritabanısız test edilebilir).</summary>
        public static PanoVerisi Hesapla(int gun, DateTime? bas, DateTime simdi, GenelSayilar genel,
                                         List<BolgeIstatistigi> bolgeler, List<UyariErisimi> uyarilar)
        {
            PanoVerisi p = new PanoVerisi
            {
                DonemGun = gun,
                Baslangic = bas,
                OlusturmaZamani = simdi,
                Genel = genel,
                Bolgeler = bolgeler,
                Uyarilar = uyarilar,
                DonemUyari = uyarilar.Count,
                KaldirilanUyari = uyarilar.Count(u => !u.AktifMi),
                ToplamErisim = uyarilar.Sum(u => u.UlasilanKisi),
                EpostaToplam = uyarilar.Sum(u => u.EpostaToplam),
                EpostaBasarili = uyarilar.Sum(u => u.EpostaBasarili),
                EpostaBasarisiz = uyarilar.Sum(u => u.EpostaBasarisiz)
            };
            p.OrtalamaErisim = IstatistikHesap.Ortalama(p.ToplamErisim, p.DonemUyari);
            p.AboneOrani = IstatistikHesap.Yuzde(genel.AboneKullanici, genel.VatandasSayisi);
            p.KullaniciBasinaAbonelik = IstatistikHesap.Ortalama(genel.AktifAbonelik, genel.AboneKullanici);
            p.EpostaBasariOrani = IstatistikHesap.Yuzde(p.EpostaBasarili, p.EpostaToplam);
            p.AiGecerlilikOrani = IstatistikHesap.Yuzde(genel.AiGecerli, genel.AiTaslak);
            p.SeviyeDagilimi = IstatistikHesap.SeviyeDagilimi(uyarilar);
            p.TurDagilimi = IstatistikHesap.TurDagilimi(uyarilar);
            string birim;
            p.Trend = IstatistikHesap.Trend(uyarilar.Select(u => u.YayinTarihi), bas, simdi, out birim);
            p.TrendBirimi = birim;
            p.KanalDagilimi = new List<SayimSatiri>
            {
                new SayimSatiri(BildirimKanallari.Ad(BildirimKanallari.Uygulama), genel.AktifAbonelik - genel.EpostaKanali),
                new SayimSatiri(BildirimKanallari.Ad(BildirimKanallari.Eposta), genel.EpostaKanali)
            };
            p.OzetCumleleri = IstatistikHesap.OzetCumleleri(p);
            p.VeriUyarilari = IstatistikHesap.VeriUyarilari(p);
            return p;
        }

        /// <summary>Uyarı erişim tablosunu CSV metnine çevirir.</summary>
        public static string UyariCsv(PanoVerisi p)
        {
            return CsvYazici.Olustur(
                new[] { "Uyarı No", "Yayın", "Başlık", "Afet Türü", "Seviye", "Durum", "Bölge Sayısı",
                        "Bölgedeki Abone", "Ulaşılan Kişi", "Seviye Filtresiyle Ulaşmayan",
                        "E-posta Kaydı", "E-posta Başarılı", "E-posta Başarısız" },
                p.Uyarilar.Select(u => (IEnumerable<object>)new object[]
                {
                    u.UyariId, u.YayinTarihi, u.Baslik, u.AfetTuru, u.SeviyeAdi, u.Durum(p.OlusturmaZamani), u.BolgeSayisi,
                    u.BolgeAbonesi, u.UlasilanKisi, u.FiltrelenenKisi, u.EpostaToplam, u.EpostaBasarili, u.EpostaBasarisiz
                }));
        }

        /// <summary>Bölge tablosunu CSV metnine çevirir.</summary>
        public static string BolgeCsv(PanoVerisi p)
        {
            return CsvYazici.Olustur(
                new[] { "Bölge", "Risk Seviyesi", "Aktif Abone", "Dönemdeki Uyarı", "Toplanma Alanı", "Toplam Kapasite" },
                p.Bolgeler.Select(b => (IEnumerable<object>)new object[]
                    { b.BolgeAdi, b.RiskSeviyesi, b.AktifAbone, b.UyariSayisi, b.AlanSayisi, b.ToplamKapasite }));
        }
    }
}
