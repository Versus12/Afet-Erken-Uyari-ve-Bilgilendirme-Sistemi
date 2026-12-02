using AfetErkenUyari.Web.Entities;
using Microsoft.Data.SqlClient;

namespace AfetErkenUyari.Web.Data;

/// <summary>
/// Hafta 12 · Yönetim panosunu besleyen toplulaştırma (aggregation) sorguları.
/// Yalnızca SAYAR; yüzde, ortalama, dağılım ve trend gibi metrikler iş katmanında
/// (IstatistikHesap) hesaplanır. @bas NULL ise "tüm zamanlar" demektir.
/// </summary>
public class IstatistikRepository(VeritabaniBaglanti db)
{
    // Aktif abonelik = abonelik aktif VE kullanıcı hesabı aktif.
    private const string AktifAbonelikKosulu = "a.AktifMi = 1 AND k.AktifMi = 1";

    public GenelSayilar GenelSayilar(DateTime? baslangic)
    {
        const string sql = @"
            SELECT
              (SELECT COUNT(*) FROM dbo.Kullanicilar WHERE Rol = N'Vatandas' AND AktifMi = 1) AS VatandasSayisi,
              (SELECT COUNT(*) FROM dbo.Abonelikler a JOIN dbo.Kullanicilar k ON k.Id = a.KullaniciId
                 WHERE " + AktifAbonelikKosulu + @") AS AktifAbonelik,
              (SELECT COUNT(DISTINCT a.KullaniciId) FROM dbo.Abonelikler a JOIN dbo.Kullanicilar k ON k.Id = a.KullaniciId
                 WHERE " + AktifAbonelikKosulu + @") AS AboneKullanici,
              (SELECT COUNT(*) FROM dbo.Abonelikler a JOIN dbo.Kullanicilar k ON k.Id = a.KullaniciId
                 WHERE " + AktifAbonelikKosulu + @" AND a.BildirimKanali = N'Eposta') AS EpostaKanali,
              (SELECT COUNT(*) FROM dbo.Uyarilar
                 WHERE AktifMi = 1 AND YayinTarihi <= GETDATE()
                   AND (BitisTarihi IS NULL OR BitisTarihi > GETDATE())) AS YururlukteUyari,
              (SELECT COUNT(*) FROM dbo.YapayZekaKayitlari WHERE @bas IS NULL OR Tarih >= @bas) AS AiTaslak,
              (SELECT COUNT(*) FROM dbo.YapayZekaKayitlari WHERE Gecerli = 1 AND (@bas IS NULL OR Tarih >= @bas)) AS AiGecerli;";

        using var con = db.BaglantiAc();
        using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.Add(TarihParametresi(baslangic));
        using var dr = cmd.ExecuteReader();
        dr.Read();
        return new GenelSayilar
        {
            VatandasSayisi = dr.Tamsayi("VatandasSayisi"),
            AktifAbonelik = dr.Tamsayi("AktifAbonelik"),
            AboneKullanici = dr.Tamsayi("AboneKullanici"),
            EpostaKanali = dr.Tamsayi("EpostaKanali"),
            YururlukteUyari = dr.Tamsayi("YururlukteUyari"),
            AiTaslak = dr.Tamsayi("AiTaslak"),
            AiGecerli = dr.Tamsayi("AiGecerli")
        };
    }

    /// <summary>Her bölge için aktif abone, dönemdeki uyarı ve toplanma alanı sayıları.</summary>
    public List<BolgeIstatistigi> Bolgeler(DateTime? baslangic)
    {
        const string sql = @"
            SELECT b.BolgeId, b.BolgeAdi, b.RiskSeviyesi,
              (SELECT COUNT(*) FROM dbo.Abonelikler a JOIN dbo.Kullanicilar k ON k.Id = a.KullaniciId
                 WHERE a.BolgeId = b.BolgeId AND " + AktifAbonelikKosulu + @") AS AktifAbone,
              (SELECT COUNT(*) FROM dbo.UyariBolgeleri ub JOIN dbo.Uyarilar u ON u.UyariId = ub.UyariId
                 WHERE ub.BolgeId = b.BolgeId AND (@bas IS NULL OR u.YayinTarihi >= @bas)) AS UyariSayisi,
              (SELECT COUNT(*) FROM dbo.ToplanmaAlanlari t WHERE t.BolgeId = b.BolgeId) AS AlanSayisi,
              (SELECT ISNULL(SUM(t.Kapasite), 0) FROM dbo.ToplanmaAlanlari t WHERE t.BolgeId = b.BolgeId) AS ToplamKapasite
            FROM dbo.Bolgeler b
            ORDER BY b.Il, b.Ilce;";

        var liste = new List<BolgeIstatistigi>();
        using var con = db.BaglantiAc();
        using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.Add(TarihParametresi(baslangic));
        using var dr = cmd.ExecuteReader();
        while (dr.Read())
        {
            liste.Add(new BolgeIstatistigi
            {
                BolgeId = dr.Tamsayi("BolgeId"),
                BolgeAdi = (string)dr["BolgeAdi"],
                RiskSeviyesi = dr.Tamsayi("RiskSeviyesi"),
                AktifAbone = dr.Tamsayi("AktifAbone"),
                UyariSayisi = dr.Tamsayi("UyariSayisi"),
                AlanSayisi = dr.Tamsayi("AlanSayisi"),
                ToplamKapasite = dr.Tamsayi("ToplamKapasite")
            });
        }
        return liste;
    }

    /// <summary>
    /// Dönemde yayınlanan her uyarının erişimi.
    /// UlasilanKisi, panelde uyarıyı gösteren kuralın aynısıdır:
    /// hedef bölgeye aktif abone + uyarı seviyesi ≥ abonenin en düşük seviye tercihi (tekil kişi).
    /// </summary>
    public List<UyariErisimi> UyariErisimleri(DateTime? baslangic)
    {
        const string sql = @"
            SELECT u.UyariId, u.Baslik, u.AfetTuru, u.Seviye, u.YayinTarihi, u.BitisTarihi, u.AktifMi,
              (SELECT COUNT(*) FROM dbo.UyariBolgeleri ub WHERE ub.UyariId = u.UyariId) AS BolgeSayisi,
              (SELECT COUNT(DISTINCT a.KullaniciId)
                 FROM dbo.UyariBolgeleri ub
                 JOIN dbo.Abonelikler a  ON a.BolgeId = ub.BolgeId
                 JOIN dbo.Kullanicilar k ON k.Id = a.KullaniciId
                 WHERE ub.UyariId = u.UyariId AND " + AktifAbonelikKosulu + @") AS BolgeAbonesi,
              (SELECT COUNT(DISTINCT a.KullaniciId)
                 FROM dbo.UyariBolgeleri ub
                 JOIN dbo.Abonelikler a  ON a.BolgeId = ub.BolgeId
                 JOIN dbo.Kullanicilar k ON k.Id = a.KullaniciId
                 WHERE ub.UyariId = u.UyariId AND " + AktifAbonelikKosulu + @" AND u.Seviye >= a.MinSeviye) AS UlasilanKisi,
              (SELECT COUNT(*) FROM dbo.Bildirimler bi WHERE bi.UyariId = u.UyariId) AS EpostaToplam,
              (SELECT COUNT(*) FROM dbo.Bildirimler bi
                 WHERE bi.UyariId = u.UyariId AND bi.Durum IN (N'Gonderildi', N'DenemeModu')) AS EpostaBasarili,
              (SELECT COUNT(*) FROM dbo.Bildirimler bi
                 WHERE bi.UyariId = u.UyariId AND bi.Durum = N'Basarisiz') AS EpostaBasarisiz
            FROM dbo.Uyarilar u
            WHERE @bas IS NULL OR u.YayinTarihi >= @bas
            ORDER BY u.YayinTarihi DESC;";

        var liste = new List<UyariErisimi>();
        using var con = db.BaglantiAc();
        using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.Add(TarihParametresi(baslangic));
        using var dr = cmd.ExecuteReader();
        while (dr.Read())
        {
            liste.Add(new UyariErisimi
            {
                UyariId = dr.Tamsayi("UyariId"),
                Baslik = (string)dr["Baslik"],
                AfetTuru = (string)dr["AfetTuru"],
                Seviye = dr.Tamsayi("Seviye"),
                YayinTarihi = (DateTime)dr["YayinTarihi"],
                BitisTarihi = dr.TarihVeyaNull("BitisTarihi"),
                AktifMi = (bool)dr["AktifMi"],
                BolgeSayisi = dr.Tamsayi("BolgeSayisi"),
                BolgeAbonesi = dr.Tamsayi("BolgeAbonesi"),
                UlasilanKisi = dr.Tamsayi("UlasilanKisi"),
                EpostaToplam = dr.Tamsayi("EpostaToplam"),
                EpostaBasarili = dr.Tamsayi("EpostaBasarili"),
                EpostaBasarisiz = dr.Tamsayi("EpostaBasarisiz")
            });
        }
        return liste;
    }

    private static SqlParameter TarihParametresi(DateTime? baslangic) =>
        new("@bas", System.Data.SqlDbType.DateTime) { Value = VeritabaniBaglanti.DbDegeri(baslangic) };
}
