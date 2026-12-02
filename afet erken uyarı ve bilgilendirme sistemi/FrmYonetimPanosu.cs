using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using afet_erken_uyarı_ve_bilgilendirme_sistemi.Business;
using afet_erken_uyarı_ve_bilgilendirme_sistemi.Entities;

namespace afet_erken_uyarı_ve_bilgilendirme_sistemi
{
    /// <summary>
    /// Hafta 12 · Yönetim panosu ve istatistik (yalnızca yönetici).
    /// - Gösterge kartları: dönemde uyarı, toplam erişim, abone oranı, e-posta başarı oranı
    /// - Grafikler (.NET Chart kontrolü): zamana göre uyarı, seviye, afet türü, bölgelere göre abone
    /// - Tablolar: uyarı başına erişim ("kaç kişiye ulaştı") ve bölge istatistikleri
    /// - Dışa aktarma: CSV (Excel'de açılır)
    /// Metrikler iş katmanında (IstatistikManager / IstatistikHesap) hesaplanır; form yalnızca gösterir.
    /// (Kontroller kodla oluşturulur.)
    /// </summary>
    public class FrmYonetimPanosu : Form
    {
        private static readonly Color[] SeviyeRenkleri =
        {
            Color.FromArgb(220, 53, 69),   // Acil
            Color.FromArgb(253, 126, 20),  // Tehlike
            Color.FromArgb(13, 202, 240),  // Dikkat
            Color.FromArgb(108, 117, 125)  // Bilgi
        };
        private static readonly Color AnaRenk = Color.FromArgb(192, 57, 43);

        private readonly IstatistikManager _manager = new IstatistikManager();
        private readonly ComboBox _cmbDonem = new ComboBox();
        private readonly Label[] _gostergeDeger = new Label[4];
        private readonly Label[] _gostergeAlt = new Label[4];
        private readonly TextBox _txtOzet = new TextBox();
        private readonly Chart _grfTrend = GrafikOlustur();
        private readonly Chart _grfSeviye = GrafikOlustur();
        private readonly Chart _grfTur = GrafikOlustur();
        private readonly Chart _grfBolge = GrafikOlustur();
        private readonly DataGridView _dgvUyari = new DataGridView();
        private readonly DataGridView _dgvBolge = new DataGridView();
        private PanoVerisi _pano;

        public FrmYonetimPanosu()
        {
            Text = "Yönetim Panosu ve İstatistik";
            Font = new Font("Segoe UI", 9F);
            BackColor = Color.FromArgb(245, 247, 250);
            ClientSize = new Size(1100, 720);
            MinimumSize = new Size(900, 600);
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            ShowInTaskbar = false;

            // ---------------------------------------------------- üst çubuk
            Panel ust = new Panel { Dock = DockStyle.Top, Height = 46, BackColor = ArayuzYardimci.KoyuRenk };
            Label lblBaslik = new Label
            {
                Text = "Yönetim Panosu ve İstatistik",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(12, 11)
            };
            Label lblDonem = new Label { Text = "Dönem:", ForeColor = Color.White, AutoSize = true, Location = new Point(330, 15) };
            _cmbDonem.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbDonem.Location = new Point(380, 11);
            _cmbDonem.Width = 130;
            foreach (int g in IstatistikDonemleri.Tumu) _cmbDonem.Items.Add(new DonemSecenegi(g));
            _cmbDonem.SelectedIndex = 1; // Son 30 gün
            _cmbDonem.SelectedIndexChanged += (s, e) => Yukle();

            Button btnYenile = UstButon("Yenile (F5)", 520, 80);
            Button btnCsvUyari = UstButon("CSV: Uyarı erişimi", 610, 140);
            Button btnCsvBolge = UstButon("CSV: Bölgeler", 760, 110);
            btnYenile.Click += (s, e) => Yukle();
            btnCsvUyari.Click += (s, e) => CsvKaydet(true);
            btnCsvBolge.Click += (s, e) => CsvKaydet(false);
            ust.Controls.AddRange(new Control[] { lblBaslik, lblDonem, _cmbDonem, btnYenile, btnCsvUyari, btnCsvBolge });

            // ---------------------------------------------------- gösterge kartları
            TableLayoutPanel kartlar = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 92,
                ColumnCount = 4,
                RowCount = 1,
                Padding = new Padding(6, 6, 6, 0)
            };
            string[] adlar = { "Dönemde yayınlanan uyarı", "Toplam erişim (kişi × uyarı)", "Abone vatandaş", "E-posta başarı oranı" };
            for (int i = 0; i < 4; i++)
            {
                kartlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
                kartlar.Controls.Add(GostergeKarti(adlar[i], i), i, 0);
            }

            // ---------------------------------------------------- sekmeler
            TabControl sekmeler = new TabControl { Dock = DockStyle.Fill };
            TabPage tpGrafik = new TabPage("Özet ve Grafikler") { BackColor = Color.White };
            TabPage tpUyari = new TabPage("Uyarı Erişimi") { BackColor = Color.White };
            TabPage tpBolge = new TabPage("Bölgeler") { BackColor = Color.White };
            sekmeler.TabPages.AddRange(new[] { tpGrafik, tpUyari, tpBolge });

            _txtOzet.Multiline = true;
            _txtOzet.ReadOnly = true;
            _txtOzet.ScrollBars = ScrollBars.Vertical;
            _txtOzet.Dock = DockStyle.Top;
            _txtOzet.Height = 118;
            _txtOzet.BackColor = Color.White;
            _txtOzet.BorderStyle = BorderStyle.None;

            TableLayoutPanel grafikler = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
            grafikler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            grafikler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            grafikler.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            grafikler.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            grafikler.Controls.Add(_grfTrend, 0, 0);
            grafikler.Controls.Add(_grfSeviye, 1, 0);
            grafikler.Controls.Add(_grfTur, 0, 1);
            grafikler.Controls.Add(_grfBolge, 1, 1);
            tpGrafik.Padding = new Padding(6);
            tpGrafik.Controls.Add(grafikler);
            tpGrafik.Controls.Add(_txtOzet);

            UyariIzgarasiHazirla();
            tpUyari.Controls.Add(_dgvUyari);
            tpUyari.Controls.Add(new Label
            {
                Dock = DockStyle.Top,
                Height = 36,
                ForeColor = Color.DimGray,
                Padding = new Padding(4, 2, 4, 0),
                Text = "Ulaşılan = hedef bölgelerde aktif aboneliği olan ve uyarı seviyesi kendi seçtiği en düşük seviyeye eşit/üstünde olan tekil kişi " +
                       "(uyarıyı ana menüde gören kişi). Filtrelenen = bölgede abone olduğu hâlde seviye tercihi nedeniyle görmeyen kişi."
            });

            BolgeIzgarasiHazirla();
            tpBolge.Controls.Add(_dgvBolge);

            Controls.Add(sekmeler);
            Controls.Add(kartlar);
            Controls.Add(ust);
            // Klavye: F5 = yenile, Esc = kapat
            KeyPreview = true;
            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.F5) { e.Handled = true; Yukle(); }
                else if (e.KeyCode == Keys.Escape) Close();
            };
            Load += (s, e) => Yukle();
        }

        // ============================================================ veriyi yükle ve göster

        private void Yukle()
        {
            int gun = ((DonemSecenegi)_cmbDonem.SelectedItem).Gun;
            PanoVerisi p = null;
            if (!ArayuzYardimci.Calistir(this, () => p = _manager.Pano(gun))) return;
            _pano = p;

            _gostergeDeger[0].Text = p.DonemUyari.ToString();
            _gostergeAlt[0].Text = p.Genel.YururlukteUyari + " şu an yayında · " + p.KaldirilanUyari + " kaldırıldı";
            _gostergeDeger[1].Text = p.ToplamErisim.ToString();
            _gostergeAlt[1].Text = "Uyarı başına ortalama " + IstatistikHesap.Sayi(p.OrtalamaErisim) + " kişi";
            _gostergeDeger[2].Text = p.Genel.AboneKullanici + " / " + p.Genel.VatandasSayisi;
            _gostergeAlt[2].Text = "Abone oranı " + IstatistikHesap.YuzdeYaz(p.AboneOrani) + " · " + p.Genel.AktifAbonelik + " aktif abonelik";
            _gostergeDeger[3].Text = IstatistikHesap.YuzdeYaz(p.EpostaBasariOrani);
            _gostergeAlt[3].Text = p.EpostaBasarili + " / " + p.EpostaToplam + " kayıt · " + p.EpostaBasarisiz + " başarısız";

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Dönem: " + p.DonemAdi +
                          (p.Baslangic.HasValue ? " (" + p.Baslangic.Value.ToString("dd.MM.yyyy") + " – " + p.OlusturmaZamani.ToString("dd.MM.yyyy") + ")" : "") +
                          "   ·   Oluşturma: " + p.OlusturmaZamani.ToString("dd.MM.yyyy HH:mm"));
            foreach (string c in p.OzetCumleleri) sb.AppendLine("• " + c);
            sb.AppendLine("• Yapay zekâ taslakları (dönem): " + p.Genel.AiTaslak + " üretildi, " + p.Genel.AiGecerli +
                          " tanesi doğrulamayı geçti (" + IstatistikHesap.YuzdeYaz(p.AiGecerlilikOrani) + ").");
            sb.AppendLine();
            sb.AppendLine("Veri notları:");
            foreach (string n in p.VeriUyarilari) sb.AppendLine("– " + n);
            _txtOzet.Text = sb.ToString();

            GrafigiDoldur(_grfTrend, "Yayınlanan uyarı (" + (p.TrendBirimi == "gün" ? "günlük" : "aylık") + ")",
                          p.Trend, SeriesChartType.Column, i => ArayuzYardimci.KoyuRenk);
            GrafigiDoldur(_grfSeviye, "Seviyeye göre uyarılar", p.SeviyeDagilimi, SeriesChartType.Bar, i => SeviyeRenkleri[i]);
            GrafigiDoldur(_grfTur, "Afet türüne göre uyarılar", p.TurDagilimi, SeriesChartType.Bar, i => AnaRenk);
            GrafigiDoldur(_grfBolge, "Bölgelere göre aktif abone",
                          p.Bolgeler.Select(b => new SayimSatiri(b.BolgeAdi, b.AktifAbone)).ToList(), SeriesChartType.Bar, i => AnaRenk);

            // Renklendirme RowPrePaint olayında yapılır (sekme sonradan açılsa da kaybolmaz).
            _dgvUyari.DataSource = p.Uyarilar;
            _dgvBolge.DataSource = p.Bolgeler;
        }

        /// <summary>
        /// Grafiği verilen satırlarla doldurur. Çubuk grafiklerde en üstte ilk satır görünsün diye sıra ters çevrilir.
        /// Her çubuğun üzerinde değeri yazılır (renk tek başına bilgi taşımaz). Eksen 0'dan başlar (yanıltıcı ölçek yok).
        /// </summary>
        private static void GrafigiDoldur(Chart grafik, string baslik, List<SayimSatiri> satirlar,
                                          SeriesChartType tur, Func<int, Color> renk)
        {
            grafik.Titles.Clear();
            grafik.Titles.Add(new Title(baslik, Docking.Top, new Font("Segoe UI", 10F, FontStyle.Bold), ArayuzYardimci.KoyuRenk));
            grafik.Series.Clear();
            Series seri = new Series { ChartType = tur, IsValueShownAsLabel = true, Font = new Font("Segoe UI", 8F) };
            seri["PointWidth"] = "0.7";

            List<int> sira = Enumerable.Range(0, satirlar.Count).ToList();
            if (tur == SeriesChartType.Bar) sira.Reverse();
            foreach (int i in sira)
            {
                int nokta = seri.Points.AddXY(satirlar[i].Etiket, satirlar[i].Sayi);
                seri.Points[nokta].Color = renk(i);
                if (satirlar[i].Sayi == 0) seri.Points[nokta].Label = " "; // 0 değerinde etiket kalabalık yapmasın
            }
            grafik.Series.Add(seri);

            ChartArea alan = grafik.ChartAreas[0];
            alan.AxisY.Minimum = 0;
            int enBuyuk = satirlar.Count == 0 ? 0 : satirlar.Max(s => s.Sayi);
            alan.AxisY.Maximum = Math.Max(1, enBuyuk + 1);
            alan.AxisY.Interval = Math.Max(1, Math.Ceiling((enBuyuk + 1) / 5.0));
            alan.AxisX.Interval = 1;
            alan.AxisX.LabelStyle.Angle = tur == SeriesChartType.Column && satirlar.Count > 12 ? -90 : 0;
        }

        // ============================================================ CSV

        private void CsvKaydet(bool uyarilar)
        {
            if (_pano == null) return;
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Filter = "CSV dosyası (*.csv)|*.csv";
                dlg.FileName = (uyarilar ? "uyari-erisim-" : "bolge-istatistik-") + _pano.OlusturmaZamani.ToString("yyyyMMdd-HHmm") + ".csv";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                string csv = uyarilar ? IstatistikManager.UyariCsv(_pano) : IstatistikManager.BolgeCsv(_pano);
                if (ArayuzYardimci.Calistir(this, () => File.WriteAllText(dlg.FileName, csv, new UTF8Encoding(true))))
                    ArayuzYardimci.Bilgi("Dosya kaydedildi:\n" + dlg.FileName);
            }
        }

        // ============================================================ arayüz yardımcıları

        private Panel GostergeKarti(string ad, int i)
        {
            Panel kart = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(4), BorderStyle = BorderStyle.FixedSingle };
            _gostergeDeger[i] = new Label
            {
                Text = "—",
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                ForeColor = ArayuzYardimci.KoyuRenk,
                AutoSize = true,
                Location = new Point(8, 2)
            };
            Label lblAd = new Label { Text = ad, Font = new Font("Segoe UI", 9F, FontStyle.Bold), AutoSize = true, Location = new Point(10, 38) };
            _gostergeAlt[i] = new Label { ForeColor = Color.DimGray, AutoSize = true, Location = new Point(10, 56), Font = new Font("Segoe UI", 8F) };
            kart.Controls.AddRange(new Control[] { _gostergeDeger[i], lblAd, _gostergeAlt[i] });
            return kart;
        }

        private static Button UstButon(string metin, int x, int genislik)
        {
            return new Button
            {
                Text = metin,
                Location = new Point(x, 9),
                Size = new Size(genislik, 28),
                BackColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
        }

        private static Chart GrafikOlustur()
        {
            Chart c = new Chart { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(4) };
            ChartArea alan = new ChartArea();
            alan.AxisX.MajorGrid.Enabled = false;
            alan.AxisY.MajorGrid.LineColor = Color.Gainsboro;
            alan.AxisX.LabelStyle.Font = new Font("Segoe UI", 8F);
            alan.AxisY.LabelStyle.Font = new Font("Segoe UI", 8F);
            alan.AxisX.IsLabelAutoFit = true;
            c.ChartAreas.Add(alan);
            return c;
        }

        private void UyariIzgarasiHazirla()
        {
            _dgvUyari.Dock = DockStyle.Fill;
            _dgvUyari.RowPrePaint += (s, e) =>
            {
                UyariErisimi u = _dgvUyari.Rows[e.RowIndex].DataBoundItem as UyariErisimi;
                if (u != null && u.UlasilanKisi == 0) _dgvUyari.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.FromArgb(255, 243, 191);
            };
            ArayuzYardimci.IzgaraHazirla(_dgvUyari);
            ArayuzYardimci.Kolon(_dgvUyari, "UyariId", "No", 45);
            ArayuzYardimci.Kolon(_dgvUyari, "YayinTarihi", "Yayın", 110, "dd.MM.yyyy HH:mm");
            ArayuzYardimci.Kolon(_dgvUyari, "Baslik", "Başlık", 0);
            ArayuzYardimci.Kolon(_dgvUyari, "AfetTuru", "Tür", 70);
            ArayuzYardimci.Kolon(_dgvUyari, "SeviyeAdi", "Seviye", 65);
            ArayuzYardimci.Kolon(_dgvUyari, "DurumAdi", "Durum", 85);
            ArayuzYardimci.Kolon(_dgvUyari, "BolgeSayisi", "Bölge", 50);
            ArayuzYardimci.Kolon(_dgvUyari, "BolgeAbonesi", "Bölgedeki abone", 95);
            ArayuzYardimci.Kolon(_dgvUyari, "UlasilanKisi", "Ulaşılan", 65);
            ArayuzYardimci.Kolon(_dgvUyari, "FiltrelenenKisi", "Filtrelenen", 75);
            ArayuzYardimci.Kolon(_dgvUyari, "EpostaOzeti", "E-posta (başarılı / toplam)", 150);
        }

        private void BolgeIzgarasiHazirla()
        {
            _dgvBolge.Dock = DockStyle.Fill;
            _dgvBolge.RowPrePaint += (s, e) =>
            {
                BolgeIstatistigi b = _dgvBolge.Rows[e.RowIndex].DataBoundItem as BolgeIstatistigi;
                if (b != null && (b.AktifAbone == 0 || b.AlanSayisi == 0))
                    _dgvBolge.Rows[e.RowIndex].DefaultCellStyle.ForeColor = Color.FromArgb(176, 42, 55);
            };
            ArayuzYardimci.IzgaraHazirla(_dgvBolge);
            ArayuzYardimci.Kolon(_dgvBolge, "BolgeAdi", "Bölge", 0);
            ArayuzYardimci.Kolon(_dgvBolge, "RiskSeviyesi", "Risk (1-5)", 80);
            ArayuzYardimci.Kolon(_dgvBolge, "AktifAbone", "Aktif abone", 90);
            ArayuzYardimci.Kolon(_dgvBolge, "UyariSayisi", "Dönemdeki uyarı", 110);
            ArayuzYardimci.Kolon(_dgvBolge, "AlanSayisi", "Toplanma alanı", 105);
            ArayuzYardimci.Kolon(_dgvBolge, "ToplamKapasite", "Toplam kapasite", 110, "N0");
        }

        /// <summary>Dönem açılır listesindeki bir seçenek.</summary>
        private class DonemSecenegi
        {
            public DonemSecenegi(int gun) { Gun = gun; }
            public int Gun { get; private set; }
            public override string ToString() { return IstatistikDonemleri.Ad(Gun); }
        }
    }
}
