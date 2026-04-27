using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace SystemHotelowy
{

    public class FormUslugi : Form
    {
        // ADO.NET / wiązania
        private BindingSource    bs;
        private BindingNavigator navigator;

        // UI
        private DataGridView dgv;
        private CheckBox     chkAktywne;
        private Button       btnDodaj, btnEdytuj, btnUsun, btnOdswiez, btnZamknij;
        private Label        lblCount;

        public FormUslugi()
        {
            InitializeComponent();
            this.Load += FormUslugi_Load;
        }

        private void FormUslugi_Load(object sender, EventArgs e)
        {
            LoadData();
        }

        private void LoadData()
        {
            try
            {
                DataManager.Instance.RefreshUslugi();
                bs.DataSource = DataManager.Instance.Uslugi;
                ApplyFilter();
                ConfigureColumns();
                UpdateCount();
            }
            catch (Exception ex)
            {
                UIHelper.ShowError("Błąd ładowania usług:\n" + ex.Message);
            }
        }

        private void ApplyFilter()
        {
            if (chkAktywne?.Checked == true)
                bs.Filter = "CzyAktywna = true";
            else
                bs.RemoveFilter();
            UpdateCount();
        }

        private void ConfigureColumns()
        {
            dgv.DataSource = bs;
            if (dgv.Columns.Contains("UslugaID"))    { dgv.Columns["UslugaID"].HeaderText = "ID"; dgv.Columns["UslugaID"].FillWeight = 5; }
            if (dgv.Columns.Contains("NazwaUslugi")) { dgv.Columns["NazwaUslugi"].HeaderText = "Nazwa usługi"; dgv.Columns["NazwaUslugi"].FillWeight = 25; }
            if (dgv.Columns.Contains("OpisUslugi"))  { dgv.Columns["OpisUslugi"].HeaderText = "Opis"; dgv.Columns["OpisUslugi"].FillWeight = 40; }
            if (dgv.Columns.Contains("CenaUslugi"))
            {
                dgv.Columns["CenaUslugi"].HeaderText = "Cena";
                dgv.Columns["CenaUslugi"].DefaultCellStyle.Format = "C2";
                dgv.Columns["CenaUslugi"].FillWeight = 15;
            }
            if (dgv.Columns.Contains("CzyAktywna")) { dgv.Columns["CzyAktywna"].HeaderText = "Aktywna"; dgv.Columns["CzyAktywna"].FillWeight = 10; }
        }

        private void UpdateCount()
        {
            lblCount.Text = $"Usług: {bs?.Count ?? 0}";
        }

        #region CRUD

        private void BtnDodaj_Click(object sender, EventArgs e)
        {
            using (var dlg = new DialogUsluga(null))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        var row = DataManager.Instance.Uslugi.NewRow();
                        dlg.FillRow(row);
                        DataManager.Instance.Uslugi.Rows.Add(row);
                        DataManager.Instance.SaveUslugi();
                        DataManager.Instance.RefreshUslugi();
                        bs.DataSource = DataManager.Instance.Uslugi;
                        ApplyFilter();
                        UIHelper.ShowSuccess("Usługa dodana.");
                    }
                    catch (Exception ex) { UIHelper.ShowError("Błąd dodawania:\n" + ex.Message); }
                }
            }
        }

        private void BtnEdytuj_Click(object sender, EventArgs e)
        {
            if (bs.Current == null) { UIHelper.ShowError("Wybierz usługę do edycji."); return; }
            var drv = (DataRowView)bs.Current;

            using (var dlg = new DialogUsluga(drv.Row))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        dlg.FillRow(drv.Row);
                        DataManager.Instance.SaveUslugi();
                        DataManager.Instance.RefreshUslugi();
                        bs.DataSource = DataManager.Instance.Uslugi;
                        ApplyFilter();
                        UIHelper.ShowSuccess("Usługa zaktualizowana.");
                    }
                    catch (Exception ex) { UIHelper.ShowError("Błąd edycji:\n" + ex.Message); }
                }
            }
        }

        private void BtnUsun_Click(object sender, EventArgs e)
        {
            if (bs.Current == null) { UIHelper.ShowError("Wybierz usługę do usunięcia."); return; }
            var drv = (DataRowView)bs.Current;
            if (!UIHelper.Confirm($"Usunąć usługę \"{drv["NazwaUslugi"]}\"?\n\nNiemożliwe jeśli usługa jest używana w rezerwacjach.")) return;

            try
            {
                drv.Row.Delete();
                DataManager.Instance.SaveUslugi();
                DataManager.Instance.RefreshUslugi();
                bs.DataSource = DataManager.Instance.Uslugi;
                ApplyFilter();
                UIHelper.ShowSuccess("Usługa usunięta.");
            }
            catch (Exception ex)
            {
                UIHelper.ShowError("Nie można usunąć usługi.\n" + ex.Message);
                DataManager.Instance.RefreshUslugi();
                bs.DataSource = DataManager.Instance.Uslugi;
            }
        }

        private void BtnOdswiez_Click(object sender, EventArgs e)    => LoadData();
        private void BtnZamknij_Click(object sender, EventArgs e)    => this.Close();
        private void ChkAktywne_Changed(object sender, EventArgs e)  => ApplyFilter();
        private void Dgv_DoubleClick(object sender, EventArgs e)     => BtnEdytuj_Click(sender, e);

        #endregion

        #region InitializeComponent

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.Text          = "Zarządzanie Usługami Dodatkowymi";
            this.ClientSize    = new Size(900, 620);
            this.MinimumSize   = new Size(800, 560);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor     = Color.FromArgb(245, 247, 250);


            var panelHeader = new Panel { Dock = DockStyle.Top, Height = 55, BackColor = UIHelper.ColorPurple };
            panelHeader.Controls.Add(new Label
            {
                Text      = "⭐  Zarządzanie Usługami Dodatkowymi",
                Font      = new Font("Segoe UI", 14f, FontStyle.Bold),
                ForeColor = Color.White,
                Location  = new Point(15, 12),
                AutoSize  = true
            });


            var panelToolbar = new Panel { Location = new Point(0, 55), Size = new Size(910, 50), BackColor = Color.White };

            chkAktywne = new CheckBox
            {
                Text     = "Tylko aktywne",
                Font     = UIHelper.FontNormal,
                Location = new Point(10, 14),
                AutoSize = true,
                Checked  = false
            };
            chkAktywne.CheckedChanged += ChkAktywne_Changed;

            btnDodaj   = UIHelper.MakeButton("➕ Dodaj",    UIHelper.ColorSuccess, 115);
            btnEdytuj  = UIHelper.MakeButton("✏️ Edytuj",   UIHelper.ColorPrimary, 115);
            btnUsun    = UIHelper.MakeButton("🗑️ Usuń",     UIHelper.ColorDanger,  110);
            btnOdswiez = UIHelper.MakeButton("🔄 Odśwież", UIHelper.ColorDark,    110);

            btnDodaj.Location   = new Point(150, 8);
            btnEdytuj.Location  = new Point(273, 8);
            btnUsun.Location    = new Point(396, 8);
            btnOdswiez.Location = new Point(514, 8);

            btnDodaj.Click   += BtnDodaj_Click;
            btnEdytuj.Click  += BtnEdytuj_Click;
            btnUsun.Click    += BtnUsun_Click;
            btnOdswiez.Click += BtnOdswiez_Click;

            var lblHint = new Label
            {
                Text      = "ℹ️ Aktywność usługi możesz zmienić w oknie edycji (✏️ Edytuj).",
                Font      = UIHelper.FontSmall,
                ForeColor = Color.FromArgb(100, 100, 100),
                Location  = new Point(640, 16),
                AutoSize  = true
            };

            panelToolbar.Controls.AddRange(new Control[] { chkAktywne, btnDodaj, btnEdytuj, btnUsun, btnOdswiez, lblHint });

            bs = new BindingSource();


            var panelNav = new Panel { Location = new Point(0, 105), Height = 32, BackColor = Color.FromArgb(240, 230, 248) };
            panelNav.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            navigator = new BindingNavigator(bs) { Dock = DockStyle.Fill, BackColor = Color.FromArgb(240, 230, 248) };
            panelNav.Controls.Add(navigator);

            dgv = new DataGridView { Location = new Point(0, 137), Size = new Size(900, 430) };
            dgv.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            UIHelper.StyleGrid(dgv);
            dgv.DataSource   = bs;
            dgv.DoubleClick += Dgv_DoubleClick;

            var panelFooter = new Panel { Dock = DockStyle.Bottom, Height = 36, BackColor = Color.White };
            lblCount          = new Label { Text = "Usług: 0", Font = UIHelper.FontSmall, ForeColor = Color.Gray, Location = new Point(10, 10), AutoSize = true };
            btnZamknij        = UIHelper.MakeButton("❌ Zamknij", UIHelper.ColorDanger, 110, 28);
            btnZamknij.Location = new Point(775, 4);
            btnZamknij.Click  += BtnZamknij_Click;
            panelFooter.Controls.AddRange(new Control[] { lblCount, btnZamknij });

            this.Controls.AddRange(new Control[] { panelHeader, panelToolbar, panelNav, dgv, panelFooter });
            this.ResumeLayout(false);
        }

        #endregion
    }

    public class DialogUsluga : Form
    {
        private TextBox  txtNazwa, txtOpis, txtCena;
        private CheckBox chkAktywna;
        private Button   btnOK, btnAnuluj;
        private DataRow  _editRow;

        public DialogUsluga(DataRow editRow)
        {
            _editRow = editRow;
            InitializeComponent();
            if (editRow != null) LoadRow(editRow);
        }

        private void LoadRow(DataRow row)
        {
            this.Text     = "Edytuj usługę";
            txtNazwa.Text = row["NazwaUslugi"].ToString();
            txtOpis.Text  = row["OpisUslugi"].ToString();
            txtCena.Text  = row["CenaUslugi"].ToString();
            chkAktywna.Checked = row["CzyAktywna"] != DBNull.Value && (bool)row["CzyAktywna"];
        }

        public void FillRow(DataRow row)
        {
            row["NazwaUslugi"] = txtNazwa.Text.Trim();
            row["OpisUslugi"]  = string.IsNullOrWhiteSpace(txtOpis.Text) ? (object)DBNull.Value : txtOpis.Text.Trim();
            string cenaStr     = txtCena.Text.Trim().Replace(",", ".");
            row["CenaUslugi"]  = decimal.Parse(cenaStr, System.Globalization.CultureInfo.InvariantCulture);
            row["CzyAktywna"]  = chkAktywna.Checked;
        }

        private bool Validate2()
        {
            if (string.IsNullOrWhiteSpace(txtNazwa.Text)) { UIHelper.ShowError("Podaj nazwę usługi."); return false; }
            string cenaStr = txtCena.Text.Trim().Replace(",", ".");
            if (!decimal.TryParse(cenaStr, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out decimal c) || c < 0)
            { UIHelper.ShowError("Podaj poprawną cenę (>= 0)."); return false; }
            return true;
        }

        private void BtnOK_Click(object sender, EventArgs e)
        {
            if (!Validate2()) return;
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.Text            = "Nowa usługa";
            this.ClientSize      = new Size(380, 295);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox     = false;
            this.MinimizeBox     = false;
            this.StartPosition   = FormStartPosition.CenterParent;
            this.BackColor       = Color.White;

            int lx = 15, cx = 130, y = 20, dy = 50;

            AddField("Nazwa *", lx, y, cx, out txtNazwa, 230); y += dy;
            AddField("Cena *",  lx, y, cx, out txtCena,  120); y += dy;

            var lblOpis = new Label { Text = "Opis", Font = UIHelper.FontBold, Location = new Point(lx, y + 4), AutoSize = true };
            txtOpis = new TextBox { Multiline = true, Font = UIHelper.FontNormal, Location = new Point(cx, y), Size = new Size(230, 55), BorderStyle = BorderStyle.FixedSingle };
            this.Controls.Add(lblOpis);
            this.Controls.Add(txtOpis);
            y += 65;

            chkAktywna = new CheckBox
            {
                Text     = "Usługa aktywna (dostępna do rezerwacji)",
                Font     = UIHelper.FontNormal,
                Location = new Point(cx, y),
                Checked  = true,
                AutoSize = true
            };
            this.Controls.Add(chkAktywna);
            y += 40;

            btnOK          = UIHelper.MakeButton("✔ Zapisz", UIHelper.ColorSuccess, 110);
            btnOK.Location = new Point(130, y);
            btnOK.Click   += BtnOK_Click;

            btnAnuluj              = UIHelper.MakeButton("✘ Anuluj", UIHelper.ColorDanger, 110);
            btnAnuluj.Location     = new Point(248, y);
            btnAnuluj.DialogResult = DialogResult.Cancel;

            this.Controls.AddRange(new Control[] { btnOK, btnAnuluj });
            this.AcceptButton = btnOK;
            this.CancelButton = btnAnuluj;
            this.ResumeLayout(false);
        }

        private void AddField(string label, int lx, int y, int cx, out TextBox txt, int width = 230)
        {
            this.Controls.Add(new Label { Text = label, Font = UIHelper.FontBold, Location = new Point(lx, y + 4), AutoSize = true });
            txt          = UIHelper.MakeTextBox(width);
            txt.Location = new Point(cx, y);
            this.Controls.Add(txt);
        }
    }
}
