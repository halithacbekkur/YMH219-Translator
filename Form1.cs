namespace YMH219_Translator
{
    public partial class Form1 : Form
    {
        // ── Servisler ve Durum ──────────────────────────────────────
        private readonly CeviriServisi _servis;
        private readonly GecmisYoneticisi _gecmis = new();
        private readonly SesliOkuyucu _sesliOkuyucu = new();
        private CancellationTokenSource? _iptal;
        private bool _ceviriyor;
        private bool _hedefOkunuyor;

        // ── Renk Paleti ─────────────────────────────────────────────
        static readonly Color Arka        = Color.FromArgb(17, 17, 23);
        static readonly Color Pan         = Color.FromArgb(24, 24, 32);
        static readonly Color Kutu        = Color.FromArgb(36, 36, 48);
        static readonly Color Kenar       = Color.FromArgb(52, 52, 68);
        static readonly Color Vurgu       = Color.FromArgb(99, 102, 241);
        static readonly Color Yesil       = Color.FromArgb(52, 211, 153);
        static readonly Color Kirmizi     = Color.FromArgb(248, 113, 113);
        static readonly Color HataArka    = Color.FromArgb(65, 24, 30);
        static readonly Color Sari        = Color.FromArgb(251, 191, 36);
        static readonly Color Yazi        = Color.FromArgb(235, 235, 250);
        static readonly Color Soluk       = Color.FromArgb(135, 135, 165);

        // ── Kontroller ──────────────────────────────────────────────
        private ComboBox _kaynakDilCmb = null!, _hedefDilCmb = null!;
        private Button _degistirBtn = null!, _cevirBtn = null!, _iptalBtn = null!;
        private TextBox _kaynakTxt = null!, _hedefTxt = null!;
        private Label _karakterLbl = null!, _eslesmeLbl = null!, _durumLbl = null!;
        private Button _temizleBtn = null!, _kaynakOkuBtn = null!, _kopyalaBtn = null!, _hedefOkuBtn = null!;
        private Button _gecmisKaydetBtn = null!, _gecmisTemizleBtn = null!;
        private ListView _alternatifListe = null!, _gecmisListe = null!;
        private ProgressBar _ilerleme = null!;
        private Panel _hataPanel = null!;
        private Label _hataLbl = null!;

        public Form1(CeviriServisi? servis = null)
        {
            _servis = servis ?? new CeviriServisi();
            _sesliOkuyucu.OkumaTamamlandi += (_, _) =>
            {
                if (IsDisposed) return;
                BeginInvoke(() =>
                {
                    _hedefOkunuyor = false;
                    _hedefOkuBtn.Text = "🔊 Sesli Oku";
                    _kaynakOkuBtn.Text = "🔊 Kaynağı Oku";
                });
            };
            InitUI();
        }

        // ════════════════════════════════════════════════════════════
        //  ARAYÜZ KURULUMU
        // ════════════════════════════════════════════════════════════
        private void InitUI()
        {
            Text = "Çok Dilli Sözlük ve Çeviri — YMH219";
            Size = new Size(1120, 780);
            MinimumSize = new Size(920, 680);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Arka;
            ForeColor = Yazi;
            Font = new Font("Segoe UI", 9.5f);

            // ── Menü Çubuğu ────────────────────────────────────────
            var menu = MenuOlustur();

            // ── Üst Başlık ─────────────────────────────────────────
            var ust = new Panel { Dock = DockStyle.Top, Height = 52, BackColor = Pan };
            ust.Controls.Add(new Label
            {
                Text = "🌐  Çok Dilli Sözlük ve Çeviri",
                Font = new Font("Segoe UI", 14.5f, FontStyle.Bold),
                ForeColor = Yazi,
                AutoSize = true,
                Location = new Point(16, 12)
            });
            ust.Controls.Add(new Label
            {
                Text = "Halid Hacbekkur · 250541608",
                ForeColor = Soluk,
                Dock = DockStyle.Right,
                Width = 230,
                TextAlign = ContentAlignment.MiddleRight,
                Padding = new Padding(0, 0, 18, 0),
                Font = new Font("Segoe UI", 9f)
            });

            // ── Satır İçi Hata / Çevrimdışı Uyarı Şeridi ───────────
            _hataPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 40,
                BackColor = HataArka,
                Visible = false,
                Padding = new Padding(16, 0, 10, 0)
            };
            var hataKapatBtn = new Button
            {
                Text = "✕",
                Dock = DockStyle.Right,
                Width = 34,
                FlatStyle = FlatStyle.Flat,
                BackColor = HataArka,
                ForeColor = Kirmizi,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            hataKapatBtn.FlatAppearance.BorderSize = 0;
            hataKapatBtn.Click += (_, _) => HatayiGizle();

            _hataLbl = new Label
            {
                Dock = DockStyle.Fill,
                ForeColor = Kirmizi,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            };
            _hataPanel.Controls.Add(_hataLbl);
            _hataPanel.Controls.Add(hataKapatBtn);

            // ── Dil Seçim ve İşlem Çubuğu ──────────────────────────
            var dilBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 56,
                BackColor = Arka,
                Padding = new Padding(14, 10, 14, 6)
            };

            var dilAkis = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Arka
            };

            _kaynakDilCmb = DilComboOlustur(0); // Türkçe
            _degistirBtn = KucukBtn("⇄", Kutu, Yazi, 44, 34);
            _degistirBtn.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            _degistirBtn.Margin = new Padding(8, 2, 8, 0);
            _degistirBtn.Click += (_, _) => DilleriDegistir();

            _hedefDilCmb = DilComboOlustur(1); // İngilizce

            _cevirBtn = KucukBtn("⚡ Çevir", Vurgu, Color.White, 138, 34);
            _cevirBtn.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            _cevirBtn.Margin = new Padding(16, 2, 8, 0);
            _cevirBtn.Click += async (_, _) => await CevirAsync();

            _iptalBtn = KucukBtn("İptal", Kutu, Soluk, 82, 34);
            _iptalBtn.Margin = new Padding(0, 2, 0, 0);
            _iptalBtn.Enabled = false;
            _iptalBtn.Click += (_, _) => CeviriyiIptalEt();

            dilAkis.Controls.AddRange([_kaynakDilCmb, _degistirBtn, _hedefDilCmb, _cevirBtn, _iptalBtn]);
            dilBar.Controls.Add(dilAkis);

            // ── Alt Durum Çubuğu ───────────────────────────────────
            var alt = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 30,
                BackColor = Pan,
                Padding = new Padding(14, 0, 14, 0)
            };
            _durumLbl = new Label
            {
                Dock = DockStyle.Fill,
                ForeColor = Soluk,
                TextAlign = ContentAlignment.MiddleLeft,
                Text = "Hazır · MyMemory API (ücretsiz / anahtarsız) · Kısayol: Ctrl+Enter"
            };
            _ilerleme = new ProgressBar
            {
                Dock = DockStyle.Right,
                Width = 170,
                Style = ProgressBarStyle.Marquee,
                Visible = false
            };
            alt.Controls.Add(_durumLbl);
            alt.Controls.Add(_ilerleme);

            // ── Orta Alan (Üst: Metin Kutuları | Alt: Sözlük + Geçmiş) ──
            var orta = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Arka,
                Padding = new Padding(14, 4, 14, 10),
                ColumnCount = 1,
                RowCount = 2
            };
            orta.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            orta.RowStyles.Add(new RowStyle(SizeType.Percent, 45f));
            orta.RowStyles.Add(new RowStyle(SizeType.Percent, 55f));

            // Üst Satır: Kaynak ve Çeviri Kutuları
            var ustSplit = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, 8)
            };
            ustSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            ustSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            ustSplit.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            ustSplit.Controls.Add(KaynakKutuOlustur(), 0, 0);
            ustSplit.Controls.Add(HedefKutuOlustur(), 1, 0);

            // Alt Satır: Alternatif Eşleşmeler + Çeviri Geçmişi
            var altSplit = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0)
            };
            altSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45f));
            altSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55f));
            altSplit.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            altSplit.Controls.Add(AlternatifPanelOlustur(), 0, 0);
            altSplit.Controls.Add(GecmisPanelOlustur(), 1, 0);

            orta.Controls.Add(ustSplit, 0, 0);
            orta.Controls.Add(altSplit, 0, 1);

            // Yerleşim sırası: önce Fill, sonra Bottom, en son Top (içten dışa)
            Controls.Add(orta);
            Controls.Add(alt);
            Controls.Add(dilBar);
            Controls.Add(_hataPanel);
            Controls.Add(ust);
            Controls.Add(menu);
            MainMenuStrip = menu;
        }

        private MenuStrip MenuOlustur()
        {
            var menu = new MenuStrip
            {
                BackColor = Pan,
                ForeColor = Yazi,
                Renderer = new KoyuMenuRenderer(),
                Padding = new Padding(8, 3, 0, 3)
            };

            var dosyaMenu = new ToolStripMenuItem("Dosya");
            var kaydetItem = new ToolStripMenuItem("Geçmişi Kaydet (CSV / TXT / JSON)…");
            kaydetItem.Click += (_, _) => GecmisiKaydet();
            var temizleItem = new ToolStripMenuItem("Geçmişi Temizle");
            temizleItem.Click += (_, _) => GecmisiTemizle();
            var cikisItem = new ToolStripMenuItem("Çıkış");
            cikisItem.Click += (_, _) => Close();
            dosyaMenu.DropDownItems.AddRange([kaydetItem, temizleItem, new ToolStripSeparator(), cikisItem]);

            var hizliMenu = new ToolStripMenuItem("Hızlı Diller");
            foreach (var (kaynak, hedef, etiket) in DilListesi.HazirCiftler)
            {
                var item = new ToolStripMenuItem(etiket);
                item.Click += (_, _) => HazirDilSec(kaynak, hedef);
                hizliMenu.DropDownItems.Add(item);
            }

            var yardimMenu = new ToolStripMenuItem("Yardım");
            var hakkindaItem = new ToolStripMenuItem("API ve Uygulama Hakkında");
            hakkindaItem.Click += (_, _) => HakkindaGoster();
            yardimMenu.DropDownItems.Add(hakkindaItem);

            menu.Items.AddRange([dosyaMenu, hizliMenu, yardimMenu]);
            return menu;
        }

        private ComboBox DilComboOlustur(int varsayilanIndex)
        {
            var cmb = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 200,
                BackColor = Kutu,
                ForeColor = Yazi,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10f),
                Margin = new Padding(0, 4, 0, 0)
            };
            foreach (var dil in DilListesi.TumDiller)
                cmb.Items.Add(dil);
            cmb.SelectedIndex = varsayilanIndex;
            return cmb;
        }

        private Panel KaynakKutuOlustur()
        {
            var kart = KartPanel(new Padding(0, 0, 6, 0));

            var baslikBar = new Panel { Dock = DockStyle.Top, Height = 28 };
            baslikBar.Controls.Add(new Label
            {
                Text = "KAYNAK METİN",
                Dock = DockStyle.Left,
                AutoSize = true,
                ForeColor = Soluk,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            });
            _karakterLbl = new Label
            {
                Text = $"0 / {CeviriServisi.MaxKarakter}",
                Dock = DockStyle.Right,
                AutoSize = true,
                ForeColor = Soluk,
                Font = new Font("Segoe UI", 8.5f)
            };
            baslikBar.Controls.Add(_karakterLbl);

            _kaynakTxt = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Kutu,
                ForeColor = Yazi,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 11f),
                MaxLength = CeviriServisi.MaxKarakter,
                PlaceholderText = "Çevrilecek kelime veya cümleyi yazın (Ctrl+Enter ile çevir)…"
            };
            _kaynakTxt.TextChanged += (_, _) =>
            {
                int uzunluk = _kaynakTxt.Text.Length;
                _karakterLbl.Text = $"{uzunluk} / {CeviriServisi.MaxKarakter}";
                _karakterLbl.ForeColor = uzunluk >= CeviriServisi.MaxKarakter - 30 ? Sari : Soluk;
            };
            _kaynakTxt.KeyDown += async (_, e) =>
            {
                if (e.Control && e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    await CevirAsync();
                }
            };

            var altBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 36,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(0, 6, 0, 0),
                BackColor = Pan
            };
            _kaynakOkuBtn = KucukBtn("🔊 Kaynağı Oku", Kutu, Yazi, 128, 28);
            _kaynakOkuBtn.Click += (_, _) => SesliOkuToggle(kaynakMi: true);
            _temizleBtn = KucukBtn("Temizle", Kutu, Soluk, 82, 28);
            _temizleBtn.Margin = new Padding(0, 0, 8, 0);
            _temizleBtn.Click += (_, _) => MetinleriTemizle();
            altBar.Controls.AddRange([_kaynakOkuBtn, _temizleBtn]);

            kart.Controls.Add(_kaynakTxt);
            kart.Controls.Add(altBar);
            kart.Controls.Add(baslikBar);
            return kart;
        }

        private Panel HedefKutuOlustur()
        {
            var kart = KartPanel(new Padding(6, 0, 0, 0));

            var baslikBar = new Panel { Dock = DockStyle.Top, Height = 28 };
            baslikBar.Controls.Add(new Label
            {
                Text = "ÇEVİRİ SONUCU",
                Dock = DockStyle.Left,
                AutoSize = true,
                ForeColor = Soluk,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            });
            _eslesmeLbl = new Label
            {
                Text = "",
                Dock = DockStyle.Right,
                AutoSize = true,
                ForeColor = Yesil,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            baslikBar.Controls.Add(_eslesmeLbl);

            _hedefTxt = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Kutu,
                ForeColor = Yazi,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 11f),
                PlaceholderText = "Çeviri sonucu burada görünecek…"
            };

            var altBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 36,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(0, 6, 0, 0),
                BackColor = Pan
            };
            _hedefOkuBtn = KucukBtn("🔊 Sesli Oku", Kutu, Yazi, 120, 28);
            _hedefOkuBtn.Click += (_, _) => SesliOkuToggle(kaynakMi: false);
            _kopyalaBtn = KucukBtn("📋 Kopyala", Kutu, Yazi, 102, 28);
            _kopyalaBtn.Margin = new Padding(0, 0, 8, 0);
            _kopyalaBtn.Click += (_, _) => SonucuKopyala();
            altBar.Controls.AddRange([_hedefOkuBtn, _kopyalaBtn]);

            kart.Controls.Add(_hedefTxt);
            kart.Controls.Add(altBar);
            kart.Controls.Add(baslikBar);
            return kart;
        }

        private Panel AlternatifPanelOlustur()
        {
            var kart = KartPanel(new Padding(0, 0, 6, 0));

            var baslik = new Label
            {
                Text = "SÖZLÜK / ALTERNATİF EŞLEŞMELER",
                Dock = DockStyle.Top,
                Height = 26,
                ForeColor = Soluk,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };

            _alternatifListe = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                MultiSelect = false,
                BackColor = Kutu,
                ForeColor = Yazi,
                BorderStyle = BorderStyle.None,
                HideSelection = false
            };
            _alternatifListe.Columns.Add("Kaynak", 130);
            _alternatifListe.Columns.Add("Çeviri", 155);
            _alternatifListe.Columns.Add("Uyum", 56, HorizontalAlignment.Right);
            _alternatifListe.Columns.Add("Sağlayıcı", 88);
            _alternatifListe.SelectedIndexChanged += (_, _) => AlternatifSecildi();

            kart.Controls.Add(_alternatifListe);
            kart.Controls.Add(baslik);
            return kart;
        }

        private Panel GecmisPanelOlustur()
        {
            var kart = KartPanel(new Padding(6, 0, 0, 0));

            var baslikBar = new Panel { Dock = DockStyle.Top, Height = 36 };
            baslikBar.Controls.Add(new Label
            {
                Text = "ÇEVİRİ GEÇMİŞİ",
                Dock = DockStyle.Left,
                AutoSize = true,
                ForeColor = Soluk,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Padding = new Padding(0, 6, 0, 0)
            });

            var butonAkis = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                Width = 210,
                FlowDirection = FlowDirection.RightToLeft,
                BackColor = Pan,
                Padding = new Padding(0),
                Margin = new Padding(0)
            };
            _gecmisTemizleBtn = KucukBtn("🗑 Temizle", Kutu, Soluk, 96, 28);
            _gecmisTemizleBtn.Margin = new Padding(0, 1, 0, 0);
            _gecmisTemizleBtn.Click += (_, _) => GecmisiTemizle();
            _gecmisKaydetBtn = KucukBtn("💾 Kaydet", Kutu, Yazi, 96, 28);
            _gecmisKaydetBtn.Margin = new Padding(0, 1, 6, 0);
            _gecmisKaydetBtn.Click += (_, _) => GecmisiKaydet();
            butonAkis.Controls.AddRange([_gecmisTemizleBtn, _gecmisKaydetBtn]);
            baslikBar.Controls.Add(butonAkis);

            _gecmisListe = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                MultiSelect = false,
                BackColor = Kutu,
                ForeColor = Yazi,
                BorderStyle = BorderStyle.None,
                HideSelection = false
            };
            _gecmisListe.Columns.Add("#", 34);
            _gecmisListe.Columns.Add("Diller", 72);
            _gecmisListe.Columns.Add("Kaynak", 165);
            _gecmisListe.Columns.Add("Çeviri", 180);
            _gecmisListe.Columns.Add("Zaman", 82);
            _gecmisListe.SelectedIndexChanged += (_, _) => GecmisSecildi();

            kart.Controls.Add(_gecmisListe);
            kart.Controls.Add(baslikBar);
            return kart;
        }

        private static Panel KartPanel(Padding disBosluk) => new()
        {
            Dock = DockStyle.Fill,
            BackColor = Pan,
            Padding = new Padding(12),
            Margin = disBosluk
        };

        private static Button KucukBtn(string metin, Color arka, Color yazi, int genislik, int yukseklik)
        {
            var b = new Button
            {
                Text = metin,
                Size = new Size(genislik, yukseklik),
                FlatStyle = FlatStyle.Flat,
                BackColor = arka,
                ForeColor = yazi,
                Font = new Font("Segoe UI", 9f),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = Kenar;
            return b;
        }

        // ════════════════════════════════════════════════════════════
        //  ASENKRON ÇEVİRİ AKIŞI
        // ════════════════════════════════════════════════════════════
        internal Task CevirTestIcinAsync() => CevirAsync();

        private async Task CevirAsync()
        {
            if (_ceviriyor) return;
            if (_kaynakDilCmb.SelectedItem is not DilSecenegi kaynakDil ||
                _hedefDilCmb.SelectedItem is not DilSecenegi hedefDil)
                return;

            HatayiGizle();
            _iptal?.Dispose();
            _iptal = new CancellationTokenSource();

            Mesgul(true, $"{kaynakDil.Ad} → {hedefDil.Ad} çevriliyor…");
            try
            {
                var sonuc = await _servis.CevirAsync(_kaynakTxt.Text, kaynakDil, hedefDil, _iptal.Token);
                SonucuGoster(sonuc);
                GecmiseEkle(sonuc);
                Durum($"Çeviri tamamlandı ({sonuc.KaynakDil.Kod.ToUpperInvariant()} → {sonuc.HedefDil.Kod.ToUpperInvariant()}, " +
                      $"%{sonuc.EslesmeOrani * 100:0} eşleşme).", Yesil);
            }
            catch (OperationCanceledException)
            {
                Durum("Çeviri isteği kullanıcı tarafından iptal edildi.", Sari);
            }
            catch (CeviriHatasi ex)
            {
                HatayiGoster(ex.Message);
            }
            catch (Exception ex)
            {
                HatayiGoster($"Beklenmeyen bir hata oluştu: {ex.Message}");
            }
            finally
            {
                _iptal?.Dispose();
                _iptal = null;
                Mesgul(false);
            }
        }

        private void CeviriyiIptalEt()
        {
            if (!_ceviriyor) return;
            _iptal?.Cancel();
        }

        private void SonucuGoster(CeviriSonucu s)
        {
            _hedefTxt.Text = s.CevrilenMetin;
            _eslesmeLbl.Text = s.EslesmeOrani > 0 ? $"Eşleşme: %{s.EslesmeOrani * 100:0}" : string.Empty;
            _eslesmeLbl.ForeColor = s.EslesmeOrani >= 0.7 ? Yesil : Sari;
            AlternatifleriListele(s.Alternatifler);
        }

        private void AlternatifleriListele(IReadOnlyList<AlternatifEslesme> alternatifler)
        {
            _alternatifListe.BeginUpdate();
            _alternatifListe.Items.Clear();
            foreach (var a in alternatifler)
            {
                var item = new ListViewItem([
                    a.KaynakMetin,
                    a.Ceviri,
                    $"%{a.EslesmeOrani * 100:0}",
                    a.Saglayici
                ])
                { Tag = a };
                _alternatifListe.Items.Add(item);
            }
            _alternatifListe.EndUpdate();
        }

        // ════════════════════════════════════════════════════════════
        //  DİL SEÇİMİ VE METİN ARAÇLARI
        // ════════════════════════════════════════════════════════════
        private void DilleriDegistir()
        {
            int k = _kaynakDilCmb.SelectedIndex;
            int h = _hedefDilCmb.SelectedIndex;
            _kaynakDilCmb.SelectedIndex = h;
            _hedefDilCmb.SelectedIndex = k;

            if (!string.IsNullOrWhiteSpace(_hedefTxt.Text))
            {
                _kaynakTxt.Text = _hedefTxt.Text;
                _hedefTxt.Clear();
                _eslesmeLbl.Text = string.Empty;
                _alternatifListe.Items.Clear();
            }
            Durum("Kaynak ve hedef diller yer değiştirildi.", Soluk);
        }

        private void HazirDilSec(string kaynakKod, string hedefKod)
        {
            _kaynakDilCmb.SelectedItem = DilListesi.Bul(kaynakKod);
            _hedefDilCmb.SelectedItem = DilListesi.Bul(hedefKod);
            Durum($"Dil çifti seçildi: {kaynakKod.ToUpperInvariant()} → {hedefKod.ToUpperInvariant()}", Soluk);
        }

        private void MetinleriTemizle()
        {
            HatayiGizle();
            _kaynakTxt.Clear();
            _hedefTxt.Clear();
            _eslesmeLbl.Text = string.Empty;
            _alternatifListe.Items.Clear();
            Durum("Metin alanları temizlendi.", Soluk);
        }

        private void SonucuKopyala()
        {
            if (string.IsNullOrWhiteSpace(_hedefTxt.Text))
            {
                Durum("Kopyalanacak çeviri metni yok.", Sari);
                return;
            }
            Clipboard.SetText(_hedefTxt.Text);
            Durum("Çeviri metni panoya kopyalandı.", Yesil);
        }

        private void SesliOkuToggle(bool kaynakMi)
        {
            if (_sesliOkuyucu.OkuyorMu && _hedefOkunuyor == !kaynakMi)
            {
                _sesliOkuyucu.Durdur();
                _hedefOkunuyor = false;
                _hedefOkuBtn.Text = "🔊 Sesli Oku";
                _kaynakOkuBtn.Text = "🔊 Kaynağı Oku";
                Durum("Sesli okuma durduruldu.", Soluk);
                return;
            }

            string metin = kaynakMi ? _kaynakTxt.Text : _hedefTxt.Text;
            var dil = (kaynakMi ? _kaynakDilCmb.SelectedItem : _hedefDilCmb.SelectedItem) as DilSecenegi;
            if (dil is null) return;

            try
            {
                HatayiGizle();
                string bilgi = _sesliOkuyucu.Oku(metin, dil.KulturKodu);
                _hedefOkunuyor = !kaynakMi;
                _hedefOkuBtn.Text = kaynakMi ? "🔊 Sesli Oku" : "⏹ Durdur";
                _kaynakOkuBtn.Text = kaynakMi ? "⏹ Durdur" : "🔊 Kaynağı Oku";
                Durum(bilgi, Yesil);
            }
            catch (CeviriHatasi ex)
            {
                HatayiGoster(ex.Message);
            }
        }

        // ════════════════════════════════════════════════════════════
        //  SÖZLÜK VE GEÇMİŞ YÖNETİMİ
        // ════════════════════════════════════════════════════════════
        private void AlternatifSecildi()
        {
            if (_alternatifListe.SelectedItems.Count == 0) return;
            if (_alternatifListe.SelectedItems[0].Tag is not AlternatifEslesme alt) return;
            _hedefTxt.Text = alt.Ceviri;
            _eslesmeLbl.Text = $"Eşleşme: %{alt.EslesmeOrani * 100:0} ({alt.Saglayici})";
            Durum("Alternatif çeviri seçildi.", Soluk);
        }

        private void GecmiseEkle(CeviriSonucu s)
        {
            _gecmis.Ekle(s);
            var item = new ListViewItem([
                _gecmis.Kayitlar.Count.ToString(),
                $"{s.KaynakDil.Kod.ToUpperInvariant()}→{s.HedefDil.Kod.ToUpperInvariant()}",
                s.KaynakMetin,
                s.CevrilenMetin,
                s.Zaman.ToString("HH:mm:ss")
            ])
            { Tag = s };

            _gecmisListe.Items.Add(item);
            item.EnsureVisible();
        }

        private void GecmisSecildi()
        {
            if (_ceviriyor || _gecmisListe.SelectedItems.Count == 0) return;
            if (_gecmisListe.SelectedItems[0].Tag is not CeviriSonucu s) return;

            _kaynakDilCmb.SelectedItem = s.KaynakDil;
            _hedefDilCmb.SelectedItem = s.HedefDil;
            _kaynakTxt.Text = s.KaynakMetin;
            SonucuGoster(s);
            Durum("Geçmiş kaydı yüklendi.", Soluk);
        }

        private void GecmisiTemizle()
        {
            if (_gecmis.Kayitlar.Count == 0)
            {
                Durum("Geçmiş zaten boş.", Soluk);
                return;
            }
            _gecmis.Temizle();
            _gecmisListe.Items.Clear();
            Durum("Çeviri geçmişi temizlendi.", Soluk);
        }

        private void GecmisiKaydet()
        {
            if (_gecmis.Kayitlar.Count == 0)
            {
                MessageBox.Show(this, "Kaydedilecek çeviri geçmişi yok. Önce çeviri yapın.", "Bilgi",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using var dlg = new SaveFileDialog
            {
                Title = "Çeviri geçmişini kaydet",
                Filter = "CSV Dosyası (*.csv)|*.csv|Metin Dosyası (*.txt)|*.txt|JSON Dosyası (*.json)|*.json",
                FileName = $"ceviri_gecmisi_{DateTime.Now:yyyyMMdd_HHmm}"
            };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                switch (Path.GetExtension(dlg.FileName).ToLowerInvariant())
                {
                    case ".txt": _gecmis.TxtKaydet(dlg.FileName); break;
                    case ".json": _gecmis.JsonKaydet(dlg.FileName); break;
                    default: _gecmis.CsvKaydet(dlg.FileName); break;
                }
                Durum($"{_gecmis.Kayitlar.Count} kayıt kaydedildi: {Path.GetFileName(dlg.FileName)}", Yesil);
            }
            catch (CeviriHatasi ex)
            {
                HatayiGoster(ex.Message);
            }
        }

        // ════════════════════════════════════════════════════════════
        //  YARDIMCILAR VE HATA GÖSTERİMİ
        // ════════════════════════════════════════════════════════════
        private void Mesgul(bool mesgul, string? mesaj = null)
        {
            _ceviriyor = mesgul;
            _cevirBtn.Enabled = !mesgul;
            _degistirBtn.Enabled = !mesgul;
            _kaynakDilCmb.Enabled = !mesgul;
            _hedefDilCmb.Enabled = !mesgul;
            _iptalBtn.Enabled = mesgul;
            _ilerleme.Visible = mesgul;
            UseWaitCursor = mesgul;
            if (mesaj != null) Durum(mesaj, Soluk);
        }

        private void Durum(string mesaj, Color renk)
        {
            _durumLbl.Text = mesaj;
            _durumLbl.ForeColor = renk;
        }

        private void HatayiGoster(string mesaj)
        {
            _hataLbl.Text = $"⚠  {mesaj}";
            _hataPanel.Visible = true;
            Durum(mesaj, Kirmizi);
        }

        private void HatayiGizle()
        {
            _hataPanel.Visible = false;
            _hataLbl.Text = string.Empty;
        }

        private void HakkindaGoster()
        {
            MessageBox.Show(this,
                "YMH219 — Çok Dilli Sözlük ve Çeviri Uygulaması\n" +
                "Öğrenci: Halid Hacbekkur (250541608)\n\n" +
                "API: MyMemory Translation API (ücretsiz ve anahtarsız)\n" +
                "Teknolojiler: .NET 10 Windows Forms, HttpClient (async/await), System.Text.Json, System.Speech",
                "Hakkında",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        // ── Koyu Tema Menü Çizicisi ─────────────────────────────────
        private sealed class KoyuMenuRenderer : ToolStripProfessionalRenderer
        {
            public KoyuMenuRenderer() : base(new KoyuRenkTablosu()) { }
            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                e.TextColor = Yazi;
                base.OnRenderItemText(e);
            }
        }

        private sealed class KoyuRenkTablosu : ProfessionalColorTable
        {
            public override Color MenuStripGradientBegin => Pan;
            public override Color MenuStripGradientEnd => Pan;
            public override Color ToolStripDropDownBackground => Kutu;
            public override Color ImageMarginGradientBegin => Kutu;
            public override Color ImageMarginGradientMiddle => Kutu;
            public override Color ImageMarginGradientEnd => Kutu;
            public override Color MenuItemSelected => Vurgu;
            public override Color MenuItemSelectedGradientBegin => Vurgu;
            public override Color MenuItemSelectedGradientEnd => Vurgu;
            public override Color MenuItemPressedGradientBegin => Kutu;
            public override Color MenuItemPressedGradientEnd => Kutu;
            public override Color MenuBorder => Kenar;
            public override Color MenuItemBorder => Vurgu;
            public override Color SeparatorDark => Kenar;
        }
    }
}
