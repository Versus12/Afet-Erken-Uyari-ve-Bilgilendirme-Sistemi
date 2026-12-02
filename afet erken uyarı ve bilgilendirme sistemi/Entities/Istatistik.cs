using System;
using System.Collections.Generic;

namespace afet_erken_uyarı_ve_bilgilendirme_sistemi.Entities
{
    /// <summary>
    /// Hafta 12 · Yönetim panosu ve istatistik modelleri.
    /// Veritabanından gelen ham sayılar (GenelSayilar, BolgeIstatistigi, UyariErisimi) ve
    /// iş katmanında bunlardan hesaplanan pano verisi (PanoVerisi).
    /// </summary>
    public class GenelSayilar
    {
        public int VatandasSayisi { get; set; }     // aktif vatandaş hesabı
        public int AktifAbonelik { get; set; }      // aktif abonelik satırı (kullanıcı × bölge)
        public int AboneKullanici { get; set; }     // en az bir aktif aboneliği olan kişi
        public int EpostaKanali { get; set; }       // kanalı E-posta olan aktif abonelik
        public int YururlukteUyari { get; set; }    // şu an yayında olan uyarı (dönemden bağımsız)
        public int AiTaslak { get; set; }           // dönemde üretilen yapay zekâ taslağı
        public int AiGecerli { get; set; }          // bunlardan doğrulamayı geçen
    }

    /// <summary>Bir bölgenin abonelik / uyarı / toplanma alanı sayıları.</summary>
    public class BolgeIstatistigi
    {
        public int BolgeId { get; set; }
        public string BolgeAdi { get; set; }
        public int RiskSeviyesi { get; set; }
        public int AktifAbone { get; set; }
        public int UyariSayisi { get; set; }        // dönemde bu bölgeye hedeflenen uyarı
        public int AlanSayisi { get; set; }
        public int ToplamKapasite { get; set; }
    }

    /// <summary>
    /// Bir uyarının erişim bilgisi ("kaç kişiye ulaştı").
    /// BolgeAbonesi: hedef bölgelerdeki aktif abone (tekil kişi).
    /// UlasilanKisi: bunlardan uyarı seviyesi kendi "en düşük seviye" tercihine uyanlar
    ///               = uyarıyı ana menüde gören kişi sayısı (uygulama içi erişim).
    /// Eposta*: Bildirimler tablosundaki gerçek gönderim kayıtları.
    /// </summary>
    public class UyariErisimi
    {
        public int UyariId { get; set; }
        public string Baslik { get; set; }
        public string AfetTuru { get; set; }
        public int Seviye { get; set; }
        public DateTime YayinTarihi { get; set; }
        public DateTime? BitisTarihi { get; set; }
        public bool AktifMi { get; set; }
        public int BolgeSayisi { get; set; }
        public int BolgeAbonesi { get; set; }
        public int UlasilanKisi { get; set; }
        public int EpostaToplam { get; set; }
        public int EpostaBasarili { get; set; }
        public int EpostaBasarisiz { get; set; }

        public string SeviyeAdi { get { return UyariSeviyeleri.Ad(Seviye); } }

        /// <summary>Seviye tercihi nedeniyle uyarıyı görmeyen abone sayısı.</summary>
        public int FiltrelenenKisi { get { return BolgeAbonesi - UlasilanKisi; } }

        /// <summary>Izgarada gösterim için ("3 / 4").</summary>
        public string EpostaOzeti
        {
            get { return EpostaToplam == 0 ? "—" : EpostaBasarili + " / " + EpostaToplam + (EpostaBasarisiz > 0 ? " (" + EpostaBasarisiz + " hata)" : ""); }
        }

        public string DurumAdi { get { return Durum(DateTime.Now); } }

        public string Durum(DateTime simdi)
        {
            if (!AktifMi) return "Kaldırıldı";
            return !BitisTarihi.HasValue || BitisTarihi.Value > simdi ? "Yayında" : "Süresi doldu";
        }
    }

    /// <summary>Grafiklerde bir çubuk: etiket + sayı.</summary>
    public class SayimSatiri
    {
        public SayimSatiri(string etiket, int sayi)
        {
            Etiket = etiket;
            Sayi = sayi;
        }

        public string Etiket { get; private set; }
        public int Sayi { get; private set; }

        public override string ToString() { return Etiket + ": " + Sayi; }
    }

    /// <summary>Panoda gösterilen her şey (iş katmanı hesaplar, sunum katmanı yalnızca gösterir).</summary>
    public class PanoVerisi
    {
        public PanoVerisi()
        {
            Genel = new GenelSayilar();
            SeviyeDagilimi = new List<SayimSatiri>();
            TurDagilimi = new List<SayimSatiri>();
            Trend = new List<SayimSatiri>();
            KanalDagilimi = new List<SayimSatiri>();
            Bolgeler = new List<BolgeIstatistigi>();
            Uyarilar = new List<UyariErisimi>();
            OzetCumleleri = new List<string>();
            VeriUyarilari = new List<string>();
            TrendBirimi = "gün";
        }

        public int DonemGun { get; set; }                     // 0 = tüm zamanlar
        public DateTime? Baslangic { get; set; }
        public DateTime OlusturmaZamani { get; set; }
        public GenelSayilar Genel { get; set; }

        public int DonemUyari { get; set; }
        public int KaldirilanUyari { get; set; }
        public int ToplamErisim { get; set; }                 // uyarı başına ulaşılan kişilerin toplamı
        public double? OrtalamaErisim { get; set; }           // uyarı yoksa null (0 değil!)
        public double? AboneOrani { get; set; }               // abone kişi / vatandaş (%)
        public double? KullaniciBasinaAbonelik { get; set; }
        public int EpostaToplam { get; set; }
        public int EpostaBasarili { get; set; }
        public int EpostaBasarisiz { get; set; }
        public double? EpostaBasariOrani { get; set; }        // (%) gönderim kaydı yoksa null
        public double? AiGecerlilikOrani { get; set; }        // (%)

        public List<SayimSatiri> SeviyeDagilimi { get; set; }
        public List<SayimSatiri> TurDagilimi { get; set; }
        public List<SayimSatiri> Trend { get; set; }
        public string TrendBirimi { get; set; }               // "gün" veya "ay"
        public List<SayimSatiri> KanalDagilimi { get; set; }
        public List<BolgeIstatistigi> Bolgeler { get; set; }
        public List<UyariErisimi> Uyarilar { get; set; }
        public List<string> OzetCumleleri { get; set; }
        public List<string> VeriUyarilari { get; set; }       // eksik/şüpheli veri notları

        public string DonemAdi { get { return IstatistikDonemleri.Ad(DonemGun); } }
    }

    /// <summary>Panoda seçilebilen dönemler (gün). 0 = tüm zamanlar.</summary>
    public static class IstatistikDonemleri
    {
        public static readonly int[] Tumu = { 7, 30, 90, 365, 0 };

        public static string Ad(int gun)
        {
            if (gun == 0) return "Tüm zamanlar";
            if (gun == 365) return "Son 1 yıl";
            return "Son " + gun + " gün";
        }
    }
}
