using System.Diagnostics;
using NotepadApp.Models;
using NotepadApp.Services;

namespace NotepadApp;

/// <summary>
/// Ana pencere. Arayüz kod ile oluşturulur (Designer dosyası yoktur).
/// Not verileri NotDeposu üzerinden yönetilir; form yalnızca kullanıcı etkileşiminden sorumludur.
/// </summary>
public class MainForm : Form
{
    private static readonly string[] VarsayilanKategoriler = { "Genel", "Okul", "İş", "Kişisel", "Fikir" };

    private readonly NotDeposu _depo;
    private readonly TxtDisaAktarici _txtAktarici = new();

    private Not _seciliNot;              // düzenleyicide açık olan not (null = yeni, kaydedilmemiş not)
    private bool _degisiklikVar;         // düzenleyicide kaydedilmemiş değişiklik var mı
    private bool _dosyaKaydedilmedi;     // otomatik kayıt kapalıyken dosyaya yazılmamış değişiklik var mı
    private bool _duzenleyiciDolduruluyor;
    private bool _listeGuncelleniyor;

    // --- Kontroller ---
    private TextBox txtAra;
    private ComboBox cmbFiltre;
    private ListBox lstNotlar;
    private Label lblSayi;

    private TextBox txtBaslik;
    private ComboBox cmbKategori;
    private RichTextBox rtbIcerik;
    private Label lblTarihler;

    private Button btnYeni, btnKaydet, btnSil, btnDisaAktar;
    private ToolStripMenuItem mnuOtomatikKaydet;
    private ToolStripStatusLabel lblDurum, lblDosya;

    public MainForm()
    {
        _depo = new NotDeposu(new NotDosyaServisi(), NotDosyaServisi.VarsayilanDosyaYolu);
        ArayuzuOlustur();
    }

    // =====================================================================
    //  Arayüz
    // =====================================================================

    private void ArayuzuOlustur()
    {
        Text = "Not Defteri - YMH219";
        Font = new Font("Segoe UI", 10f);
        ClientSize = new Size(1000, 620);
        MinimumSize = new Size(820, 480);
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;

        // ---- Menü ----
        var menu = new MenuStrip();

        var mnuDosya = new ToolStripMenuItem("&Dosya");
        mnuDosya.DropDownItems.Add(MenuOgesi("Yeni Not", Keys.Control | Keys.N, (s, e) => YeniNot()));
        mnuDosya.DropDownItems.Add(MenuOgesi("Notu Kaydet", Keys.Control | Keys.S, (s, e) => NotuKaydet()));
        mnuDosya.DropDownItems.Add(MenuOgesi("Notu Sil", Keys.None, (s, e) => NotuSil()));
        mnuDosya.DropDownItems.Add(new ToolStripSeparator());
        mnuDosya.DropDownItems.Add(MenuOgesi("Tüm Notları Dosyaya Kaydet", Keys.Control | Keys.Shift | Keys.S, (s, e) => DosyayaKaydet(true)));
        mnuDosya.DropDownItems.Add(MenuOgesi("JSON Olarak Farklı Kaydet...", Keys.None, (s, e) => FarkliKaydet()));
        mnuDosya.DropDownItems.Add(MenuOgesi("JSON Dosyasından Yükle...", Keys.Control | Keys.O, (s, e) => DosyadanYukle()));
        mnuDosya.DropDownItems.Add(new ToolStripSeparator());
        mnuDosya.DropDownItems.Add(MenuOgesi("Seçili Notu TXT Olarak Dışa Aktar...", Keys.Control | Keys.E, (s, e) => TxtDisaAktar()));
        mnuDosya.DropDownItems.Add(MenuOgesi("Kayıt Klasörünü Aç", Keys.None, (s, e) => KayitKlasorunuAc()));
        mnuDosya.DropDownItems.Add(new ToolStripSeparator());
        mnuDosya.DropDownItems.Add(MenuOgesi("Çıkış", Keys.None, (s, e) => Close()));

        var mnuBicim = new ToolStripMenuItem("&Biçim");
        mnuBicim.DropDownItems.Add(MenuOgesi("Kalın", Keys.Control | Keys.B, (s, e) => StilDegistir(FontStyle.Bold)));
        mnuBicim.DropDownItems.Add(MenuOgesi("İtalik", Keys.Control | Keys.I, (s, e) => StilDegistir(FontStyle.Italic)));
        mnuBicim.DropDownItems.Add(MenuOgesi("Altı Çizili", Keys.Control | Keys.U, (s, e) => StilDegistir(FontStyle.Underline)));

        var mnuAyarlar = new ToolStripMenuItem("&Ayarlar");
        mnuOtomatikKaydet = new ToolStripMenuItem("Her işlemden sonra otomatik kaydet") { CheckOnClick = true, Checked = true };
        mnuOtomatikKaydet.CheckedChanged += (s, e) =>
            DurumYaz(mnuOtomatikKaydet.Checked ? "Otomatik kaydetme açık." : "Otomatik kaydetme kapalı. Dosyaya kaydetmek için Ctrl+Shift+S.");
        mnuAyarlar.DropDownItems.Add(mnuOtomatikKaydet);

        menu.Items.AddRange(new ToolStripItem[] { mnuDosya, mnuBicim, mnuAyarlar });

        // ---- Durum çubuğu ----
        var durum = new StatusStrip();
        lblDurum = new ToolStripStatusLabel("Hazır") { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
        lblDosya = new ToolStripStatusLabel { ForeColor = Color.DimGray };
        durum.Items.AddRange(new ToolStripItem[] { lblDurum, lblDosya });

        // ---- Bölünmüş alan ----
        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            FixedPanel = FixedPanel.Panel1,
            Panel1MinSize = 250,
            Padding = new Padding(8)
        };
        split.Panel1.Controls.Add(SolPaneliOlustur());
        split.Panel2.Controls.Add(SagPaneliOlustur());

        Controls.Add(split);
        Controls.Add(durum);
        Controls.Add(menu);
        MainMenuStrip = menu;

        Load += (s, e) =>
        {
            split.SplitterDistance = 330;
            Baslat();
        };
        FormClosing += MainForm_FormClosing;
    }

    private Control SolPaneliOlustur()
    {
        var tablo = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4 };
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        txtAra = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "Başlık veya içerikte ara..." };
        txtAra.TextChanged += (s, e) => ListeyiYenile();

        cmbFiltre = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        cmbFiltre.SelectedIndexChanged += (s, e) => ListeyiYenile();

        lstNotlar = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false, HorizontalScrollbar = true };
        lstNotlar.SelectedIndexChanged += LstNotlar_SelectedIndexChanged;

        lblSayi = new Label { AutoSize = true, ForeColor = Color.DimGray, Margin = new Padding(3, 6, 3, 3) };

        tablo.Controls.Add(Etiket("Ara:"), 0, 0);
        tablo.Controls.Add(txtAra, 1, 0);
        tablo.Controls.Add(Etiket("Kategori:"), 0, 1);
        tablo.Controls.Add(cmbFiltre, 1, 1);
        tablo.Controls.Add(lstNotlar, 0, 2);
        tablo.SetColumnSpan(lstNotlar, 2);
        tablo.Controls.Add(lblSayi, 0, 3);
        tablo.SetColumnSpan(lblSayi, 2);
        return tablo;
    }

    private Control SagPaneliOlustur()
    {
        var tablo = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 5, Padding = new Padding(6, 0, 0, 0) };
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
        tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        txtBaslik = new TextBox { Dock = DockStyle.Fill, MaxLength = 150, PlaceholderText = "Not başlığı" };
        txtBaslik.TextChanged += (s, e) => DegisiklikIsaretle();

        cmbKategori = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown };
        cmbKategori.TextChanged += (s, e) => DegisiklikIsaretle();

        // Biçimlendirme araç çubuğu
        var arac = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden, Dock = DockStyle.Fill, BackColor = SystemColors.Control };
        arac.Items.Add(StilButonu("K", FontStyle.Bold, "Kalın (Ctrl+B)"));
        arac.Items.Add(StilButonu("İ", FontStyle.Italic, "İtalik (Ctrl+I)"));
        arac.Items.Add(StilButonu("A", FontStyle.Underline, "Altı çizili (Ctrl+U)"));
        arac.Items.Add(new ToolStripSeparator());
        arac.Items.Add(new ToolStripLabel("Metni seçip biçimlendirebilirsiniz.") { ForeColor = Color.DimGray });

        rtbIcerik = new RichTextBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 11f),
            AcceptsTab = true,
            DetectUrls = true,
            BorderStyle = BorderStyle.FixedSingle
        };
        rtbIcerik.TextChanged += (s, e) => DegisiklikIsaretle();

        lblTarihler = new Label { AutoSize = true, ForeColor = Color.DimGray, Margin = new Padding(3, 6, 3, 3) };

        btnYeni = Buton("Yeni Not", (s, e) => YeniNot());
        btnKaydet = Buton("Notu Kaydet", (s, e) => NotuKaydet());
        btnKaydet.BackColor = Color.FromArgb(46, 125, 50);
        btnKaydet.ForeColor = Color.White;
        btnSil = Buton("Sil", (s, e) => NotuSil());
        btnDisaAktar = Buton("TXT Dışa Aktar", (s, e) => TxtDisaAktar());

        var butonlar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
        butonlar.Controls.AddRange(new Control[] { btnYeni, btnKaydet, btnSil, btnDisaAktar });

        tablo.Controls.Add(Etiket("Başlık:"), 0, 0);
        tablo.Controls.Add(txtBaslik, 1, 0);
        tablo.Controls.Add(Etiket("Kategori:"), 2, 0);
        tablo.Controls.Add(cmbKategori, 3, 0);
        tablo.Controls.Add(arac, 0, 1);
        tablo.SetColumnSpan(arac, 4);
        tablo.Controls.Add(rtbIcerik, 0, 2);
        tablo.SetColumnSpan(rtbIcerik, 4);
        tablo.Controls.Add(lblTarihler, 0, 3);
        tablo.SetColumnSpan(lblTarihler, 4);
        tablo.Controls.Add(butonlar, 0, 4);
        tablo.SetColumnSpan(butonlar, 4);
        return tablo;
    }

    private static ToolStripMenuItem MenuOgesi(string metin, Keys kisayol, EventHandler tiklama)
    {
        var oge = new ToolStripMenuItem(metin, null, tiklama);
        if (kisayol != Keys.None) oge.ShortcutKeys = kisayol;
        return oge;
    }

    private ToolStripButton StilButonu(string metin, FontStyle stil, string ipucu)
    {
        var b = new ToolStripButton(metin) { ToolTipText = ipucu, Font = new Font("Segoe UI", 10f, stil), AutoSize = false, Width = 30 };
        b.Click += (s, e) => StilDegistir(stil);
        return b;
    }

    private static Label Etiket(string metin) =>
        new() { Text = metin, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 7, 3, 3) };

    private static Button Buton(string metin, EventHandler tiklama)
    {
        var b = new Button { Text = metin, AutoSize = true, Padding = new Padding(8, 3, 8, 3), Margin = new Padding(0, 6, 8, 0) };
        b.Click += tiklama;
        return b;
    }

    // =====================================================================
    //  Başlangıç ve liste
    // =====================================================================

    private void Baslat()
    {
        YuklemeSonucu sonuc = _depo.Yukle();

        if (sonuc.Durum == YuklemeDurumu.DosyaBozuk)
            MessageBox.Show(this, sonuc.Mesaj, "Kayıt dosyası okunamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);

        DurumYaz(sonuc.Mesaj);
        KategorileriYenile();
        ListeyiYenile();

        if (lstNotlar.Items.Count > 0)
            lstNotlar.SelectedIndex = 0;   // en son düzenlenen not açılır
        else
            DuzenleyiciyiDoldur(null);
    }

    /// <summary>ListBox'ı arama metni ve kategori filtresine göre yeniden doldurur.</summary>
    private void ListeyiYenile()
    {
        if (lstNotlar == null) return;

        _listeGuncelleniyor = true;
        try
        {
            List<Not> notlar = _depo.Ara(txtAra.Text, cmbFiltre.SelectedItem as string);
            lstNotlar.BeginUpdate();
            lstNotlar.Items.Clear();
            foreach (Not n in notlar)
                lstNotlar.Items.Add(n);
            lstNotlar.EndUpdate();

            if (_seciliNot != null && lstNotlar.Items.Contains(_seciliNot))
                lstNotlar.SelectedItem = _seciliNot;
            else
                lstNotlar.ClearSelected();

            bool filtreli = !string.IsNullOrWhiteSpace(txtAra.Text) || cmbFiltre.SelectedIndex > 0;
            lblSayi.Text = filtreli
                ? $"{notlar.Count} / {_depo.Sayi} not gösteriliyor"
                : $"Toplam {_depo.Sayi} not";
        }
        finally
        {
            _listeGuncelleniyor = false;
        }

        lblDosya.Text = _depo.DosyaYolu;
    }

    private void KategorileriYenile()
    {
        List<string> kategoriler = VarsayilanKategoriler
            .Concat(_depo.Kategoriler())
            .Distinct(StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        // Düzenleyicideki kategori kutusu (yazılabilir)
        bool eski = _duzenleyiciDolduruluyor;
        _duzenleyiciDolduruluyor = true;
        string mevcutKategori = cmbKategori.Text;
        cmbKategori.Items.Clear();
        cmbKategori.Items.AddRange(kategoriler.ToArray());
        cmbKategori.Text = mevcutKategori;
        _duzenleyiciDolduruluyor = eski;

        // Soldaki filtre kutusu
        string mevcutFiltre = cmbFiltre.SelectedItem as string;
        _listeGuncelleniyor = true;
        cmbFiltre.Items.Clear();
        cmbFiltre.Items.Add(NotDeposu.TumKategoriler);
        cmbFiltre.Items.AddRange(_depo.Kategoriler().ToArray());
        int idx = mevcutFiltre != null ? cmbFiltre.Items.IndexOf(mevcutFiltre) : -1;
        cmbFiltre.SelectedIndex = idx >= 0 ? idx : 0;
        _listeGuncelleniyor = false;
    }

    private void LstNotlar_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (_listeGuncelleniyor) return;

        Not hedef = lstNotlar.SelectedItem as Not;
        if (hedef == null || hedef == _seciliNot) return;

        // Kaydedilmemiş değişiklik varsa sor; vazgeçilirse eski seçime dön
        if (!DegisikligiSorVeDevamEt())
        {
            _listeGuncelleniyor = true;
            if (_seciliNot != null && lstNotlar.Items.Contains(_seciliNot))
                lstNotlar.SelectedItem = _seciliNot;
            else
                lstNotlar.ClearSelected();
            _listeGuncelleniyor = false;
            return;
        }

        DuzenleyiciyiDoldur(hedef);

        _listeGuncelleniyor = true;
        if (lstNotlar.Items.Contains(hedef)) lstNotlar.SelectedItem = hedef;
        _listeGuncelleniyor = false;
    }

    // =====================================================================
    //  Düzenleyici
    // =====================================================================

    private void DuzenleyiciyiDoldur(Not not)
    {
        _duzenleyiciDolduruluyor = true;
        try
        {
            _seciliNot = not;
            txtBaslik.Text = not?.Baslik ?? "";
            cmbKategori.Text = not?.Kategori ?? "Genel";

            rtbIcerik.Clear();
            if (not != null && !string.IsNullOrEmpty(not.IcerikRtf))
            {
                try { rtbIcerik.Rtf = not.IcerikRtf; }
                catch (ArgumentException) { rtbIcerik.Text = not.Icerik; } // RTF bozuksa düz metin
            }
            else
            {
                rtbIcerik.Text = not?.Icerik ?? "";
            }

            TarihleriGoster();
        }
        finally
        {
            _duzenleyiciDolduruluyor = false;
        }

        _degisiklikVar = false;
        BasligiGuncelle();
        btnSil.Enabled = not != null;
        btnDisaAktar.Enabled = not != null;
    }

    private void TarihleriGoster()
    {
        lblTarihler.Text = _seciliNot == null
            ? "Yeni not — henüz kaydedilmedi."
            : $"Oluşturulma: {_seciliNot.OlusturmaTarihi:dd.MM.yyyy HH:mm:ss}     " +
              $"Son düzenleme: {_seciliNot.DuzenlemeTarihi:dd.MM.yyyy HH:mm:ss}";
    }

    private void DegisiklikIsaretle()
    {
        if (_duzenleyiciDolduruluyor || _degisiklikVar) return;
        _degisiklikVar = true;
        BasligiGuncelle();
    }

    private void BasligiGuncelle()
    {
        string ad = _seciliNot?.GorunenBaslik ?? "Yeni not";
        Text = $"{(_degisiklikVar ? "* " : "")}{ad} - Not Defteri - YMH219";
    }

    private void StilDegistir(FontStyle stil)
    {
        Font mevcut = rtbIcerik.SelectionFont ?? rtbIcerik.Font;
        FontStyle yeni = mevcut.Style ^ stil;   // seçili stili aç/kapat
        rtbIcerik.SelectionFont = new Font(mevcut, yeni);
        rtbIcerik.Focus();
    }

    // =====================================================================
    //  Not işlemleri
    // =====================================================================

    private void YeniNot()
    {
        if (!DegisikligiSorVeDevamEt()) return;

        DuzenleyiciyiDoldur(null);
        _listeGuncelleniyor = true;
        lstNotlar.ClearSelected();
        _listeGuncelleniyor = false;
        txtBaslik.Focus();
        DurumYaz("Yeni not oluşturuluyor. Başlık ve içerik yazıp 'Notu Kaydet'e basın.");
    }

    /// <summary>Düzenleyicideki notu listeye ekler veya günceller. Başarılıysa true döner.</summary>
    private bool NotuKaydet()
    {
        string baslik = txtBaslik.Text.Trim();
        string icerik = rtbIcerik.Text;

        if (baslik.Length == 0 && string.IsNullOrWhiteSpace(icerik))
        {
            MessageBox.Show(this, "Boş not kaydedilemez. Lütfen bir başlık veya içerik yazın.",
                "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            txtBaslik.Focus();
            return false;
        }

        if (baslik.Length == 0)
        {
            // Başlık yazılmadıysa içeriğin ilk satırı başlık olur
            baslik = icerik.Split('\n')[0].Trim();
            if (baslik.Length > 40) baslik = baslik.Substring(0, 40) + "...";
        }

        bool yeniMi = _seciliNot == null;
        if (yeniMi)
            _seciliNot = _depo.YeniNotEkle(baslik, icerik, rtbIcerik.Rtf, cmbKategori.Text);
        else
            _depo.Guncelle(_seciliNot, baslik, icerik, rtbIcerik.Rtf, cmbKategori.Text);

        // İçerik yeniden yüklenmez (imleç yerinde kalsın); yalnızca durum bilgileri güncellenir
        _degisiklikVar = false;
        TarihleriGoster();
        BasligiGuncelle();
        btnSil.Enabled = btnDisaAktar.Enabled = true;
        KategorileriYenile();
        ListeyiYenile();

        DurumYaz(yeniMi ? $"\"{_seciliNot.GorunenBaslik}\" eklendi." : $"\"{_seciliNot.GorunenBaslik}\" güncellendi.");
        DegisiklikSonrasiKaydet();
        return true;
    }

    private void NotuSil()
    {
        if (_seciliNot == null)
        {
            DurumYaz("Silmek için listeden bir not seçin.");
            return;
        }

        var cevap = MessageBox.Show(this,
            $"\"{_seciliNot.GorunenBaslik}\" notu silinsin mi?\nBu işlem geri alınamaz.",
            "Notu Sil", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
        if (cevap != DialogResult.Yes) return;

        string ad = _seciliNot.GorunenBaslik;
        _depo.Sil(_seciliNot);
        _seciliNot = null;
        _degisiklikVar = false;   // silinen notun düzenlemeleri artık önemsiz

        KategorileriYenile();
        ListeyiYenile();
        if (lstNotlar.Items.Count > 0)
            lstNotlar.SelectedIndex = 0;
        else
            DuzenleyiciyiDoldur(null);

        DurumYaz($"\"{ad}\" silindi.");
        DegisiklikSonrasiKaydet();
    }

    /// <summary>
    /// Düzenleyicide kaydedilmemiş değişiklik varsa kullanıcıya sorar.
    /// Evet: kaydet, Hayır: değişiklikleri at, İptal: işlemi durdur.
    /// </summary>
    private bool DegisikligiSorVeDevamEt()
    {
        if (!_degisiklikVar) return true;

        var cevap = MessageBox.Show(this,
            "Açık notta kaydedilmemiş değişiklikler var. Kaydedilsin mi?",
            "Kaydedilmemiş değişiklik", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);

        if (cevap == DialogResult.Cancel) return false;
        if (cevap == DialogResult.Yes) return NotuKaydet();

        _degisiklikVar = false;   // Hayır: değişiklikler atılır
        return true;
    }

    // =====================================================================
    //  Dosya işlemleri
    // =====================================================================

    /// <summary>Otomatik kayıt açıksa her ekleme/güncelleme/silme sonrasında dosyaya yazar.</summary>
    private void DegisiklikSonrasiKaydet()
    {
        if (mnuOtomatikKaydet.Checked)
            DosyayaKaydet(false);
        else
            _dosyaKaydedilmedi = true;
    }

    private bool DosyayaKaydet(bool mesajGoster)
    {
        try
        {
            _depo.Kaydet();
            _dosyaKaydedilmedi = false;
            string mesaj = $"{_depo.Sayi} not dosyaya kaydedildi ({DateTime.Now:HH:mm:ss}).";
            if (mesajGoster) DurumYaz(mesaj);
            else lblDurum.Text += "  ✓ Kaydedildi";
            return true;
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            _dosyaKaydedilmedi = true;
            MessageBox.Show(this, "Notlar dosyaya kaydedilemedi:\n" + ex.Message,
                "Kaydetme hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    private void FarkliKaydet()
    {
        using var dlg = new SaveFileDialog
        {
            Title = "Notları JSON olarak kaydet",
            Filter = "JSON dosyası (*.json)|*.json",
            FileName = "notlar.json"
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            _depo.FarkliKaydet(dlg.FileName);
            _dosyaKaydedilmedi = false;
            ListeyiYenile();
            DurumYaz($"{_depo.Sayi} not kaydedildi: {dlg.FileName}");
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            MessageBox.Show(this, "Dosya kaydedilemedi:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void DosyadanYukle()
    {
        if (!DegisikligiSorVeDevamEt()) return;

        using var dlg = new OpenFileDialog
        {
            Title = "JSON not dosyası seç",
            Filter = "JSON dosyası (*.json)|*.json|Tüm dosyalar (*.*)|*.*",
            CheckFileExists = false   // dosya bulunamadı durumunu kendimiz yönetiyoruz
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        YuklemeSonucu sonuc = _depo.DosyadanYukle(dlg.FileName);

        if (sonuc.Durum != YuklemeDurumu.Basarili)
        {
            MessageBox.Show(this, sonuc.Mesaj + "\nMevcut notlarınız değiştirilmedi.",
                sonuc.Durum == YuklemeDurumu.DosyaBulunamadi ? "Dosya bulunamadı" : "Dosya okunamadı",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            DurumYaz("Yükleme başarısız: " + sonuc.Mesaj.Split('\n')[0]);
            return;
        }

        _seciliNot = null;
        _dosyaKaydedilmedi = false;
        KategorileriYenile();
        ListeyiYenile();
        if (lstNotlar.Items.Count > 0) lstNotlar.SelectedIndex = 0;
        else DuzenleyiciyiDoldur(null);
        DurumYaz($"{sonuc.Mesaj} ({Path.GetFileName(dlg.FileName)})");
    }

    private void TxtDisaAktar()
    {
        if (_seciliNot == null)
        {
            MessageBox.Show(this, "Dışa aktarmak için önce notu kaydedin veya listeden bir not seçin.",
                "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (!DegisikligiSorVeDevamEt()) return;

        using var dlg = new SaveFileDialog
        {
            Title = "Notu düz metin olarak dışa aktar",
            Filter = "Metin dosyası (*.txt)|*.txt",
            FileName = TxtDisaAktarici.OnerilenDosyaAdi(_seciliNot)
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            _txtAktarici.DisaAktar(_seciliNot, dlg.FileName);
            DurumYaz($"\"{_seciliNot.GorunenBaslik}\" dışa aktarıldı: {dlg.FileName}");
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            MessageBox.Show(this, "Dosya yazılamadı:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void KayitKlasorunuAc()
    {
        try
        {
            string klasor = Path.GetDirectoryName(_depo.DosyaYolu);
            Directory.CreateDirectory(klasor);
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{klasor}\"") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Klasör açılamadı:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
    {
        if (!DegisikligiSorVeDevamEt())
        {
            e.Cancel = true;
            return;
        }

        if (_dosyaKaydedilmedi)
        {
            var cevap = MessageBox.Show(this, "Notlar dosyaya kaydedilmedi. Çıkmadan önce kaydedilsin mi?",
                "Çıkış", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (cevap == DialogResult.Cancel || (cevap == DialogResult.Yes && !DosyayaKaydet(true)))
                e.Cancel = true;
        }
    }

    private void DurumYaz(string mesaj) => lblDurum.Text = mesaj;
}
