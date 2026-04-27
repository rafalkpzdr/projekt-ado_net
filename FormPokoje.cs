using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace SystemHotelowy
{
    public class FormPokoje : Form
    {
        // ADO.NET / wiązania
        private BindingSource    bs;
        private BindingNavigator navigator;

        // UI
        private DataGridView dgv;
        private ComboBox     cboFilterStatus;
        private Button       btnDodaj, btnEdytuj, btnUsun, btnOdswiez, btnZamknij;
        private Label        lblCount;

        public FormPokoje()
        {
            InitializeComponent();
            this.Load += FormPokoje_Load;
        }

        private void FormPokoje_Load(object sender, EventArgs e)
        {
            LoadStatusFilter();
            LoadData();
        }

        private void LoadStatusFilter()
        {
            cboFilterStatus.Items.Clear();
            cboFilterStatus.Items.Add("– Wszystkie statusy –");
            foreach (DataRow row in DataManager.Instance.Statusy.Rows)
                cboFilterStatus.Items.Add(row["NazwaStatusu"].ToString());
            cboFilterStatus.SelectedIndex = 0;
        }

        private void LoadData()
        {
            try
            {
                DataManager.Instance.RefreshPokoje();
                bs.DataSource = DataManager.Instance.Pokoje;
                ApplyFilter();
                ConfigureColumns();
                UpdateCount();
            }
            catch (Exception ex)
            {
                UIHelper.ShowError("Błąd ładowania pokoi:\n" + ex.Message);
            }
        }

        private void ApplyFilter()
        {
            if (cboFilterStatus == null) return;
            if (cboFilterStatus.SelectedIndex <= 0)
            {
                bs.RemoveFilter();
            }
            else
            {
                string status = cboFilterStatus.SelectedItem.ToString();
                var rows = DataManager.Instance.Statusy.Select($"NazwaStatusu = '{status}'");
                if (rows.Length > 0)
                {
                    int sid = (int)rows[0]["StatusID"];
                    bs.Filter = $"StatusID = {sid}";
                }
            }
            UpdateCount();
        }

        private void ConfigureColumns()
        {
            if (dgv.DataSource == null) return;
            if (dgv.Columns.Contains("PokojeID"))       { dgv.Columns["PokojeID"].HeaderText = "ID"; dgv.Columns["PokojeID"].FillWeight = 5; }
            if (dgv.Columns.Contains("NumerPokoju"))    { dgv.Columns["NumerPokoju"].HeaderText = "Nr pokoju"; dgv.Columns["NumerPokoju"].FillWeight = 8; }
            if (dgv.Columns.Contains("RodzajPokoju"))   { dgv.Columns["RodzajPokoju"].HeaderText = "Rodzaj"; dgv.Columns["RodzajPokoju"].FillWeight = 15; }
            if (dgv.Columns.Contains("IloscOsob"))      { dgv.Columns["IloscOsob"].HeaderText = "Max osób"; dgv.Columns["IloscOsob"].FillWeight = 8; }
            if (dgv.Columns.Contains("CenaZaDobe"))
            {
                dgv.Columns["CenaZaDobe"].HeaderText = "Cena/dobę";
                dgv.Columns["CenaZaDobe"].DefaultCellStyle.Format = "C2";
                dgv.Columns["CenaZaDobe"].FillWeight = 10;
            }
            if (dgv.Columns.Contains("StatusID"))  { dgv.Columns["StatusID"].HeaderText = "Status ID"; dgv.Columns["StatusID"].FillWeight = 8; }
            if (dgv.Columns.Contains("Pietro"))    { dgv.Columns["Pietro"].HeaderText = "Piętro"; dgv.Columns["Pietro"].FillWeight = 6; }
            if (dgv.Columns.Contains("Opis"))      { dgv.Columns["Opis"].FillWeight = 30; }
        }

        private void UpdateCount()
        {
            lblCount.Text = $"Pokoi: {bs?.Count ?? 0}";
        }

        #region CRUD

        private void BtnDodaj_Click(object sender, EventArgs e)
        {
            using (var dlg = new DialogPokoj(null))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        var row = DataManager.Instance.Pokoje.NewRow();
                        dlg.FillRow(row);
                        DataManager.Instance.Pokoje.Rows.Add(row);
                        DataManager.Instance.SavePokoje();
                        DataManager.Instance.RefreshPokoje();
                        bs.DataSource = DataManager.Instance.Pokoje;
                        ApplyFilter();
                        UIHelper.ShowSuccess("Pokój dodany pomyślnie.");
                    }
                    catch (Exception ex) { UIHelper.ShowError("Błąd dodawania:\n" + ex.Message); }
                }
            }
        }

        private void BtnEdytuj_Click(object sender, EventArgs e)
        {
            if (bs.Current == null) { UIHelper.ShowError("Wybierz pokój do edycji."); return; }
            var drv = (DataRowView)bs.Current;
            using (var dlg = new DialogPokoj(drv.Row))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        dlg.FillRow(drv.Row);
                        DataManager.Instance.SavePokoje();
                        DataManager.Instance.RefreshPokoje();
                        bs.DataSource = DataManager.Instance.Pokoje;
                        ApplyFilter();
                        UIHelper.ShowSuccess("Pokój zaktualizowany.");
                    }
                    catch (Exception ex) { UIHelper.ShowError("Błąd edycji:\n" + ex.Message); }
                }
            }
        }

        private void BtnUsun_Click(object sender, EventArgs e)
        {
            if (bs.Current == null) { UIHelper.ShowError("Wybierz pokój do usunięcia."); return; }
            var drv = (DataRowView)bs.Current;
            if (!UIHelper.Confirm($"Usunąć pokój {drv["NumerPokoju"]}?\n\nNiemożliwe jeśli pokój ma rezerwacje.")) return;

            try
            {
                drv.Row.Delete();
                DataManager.Instance.SavePokoje();
                DataManager.Instance.RefreshPokoje();
                bs.DataSource = DataManager.Instance.Pokoje;
                ApplyFilter();
                UIHelper.ShowSuccess("Pokój usunięty.");
            }
            catch (Exception ex)
            {
                UIHelper.ShowError("Nie można usunąć pokoju.\n" + ex.Message);
                DataManager.Instance.RefreshPokoje();
                bs.DataSource = DataManager.Instance.Pokoje;
            }
        }

        private void BtnOdswiez_Click(object sender, EventArgs e) => LoadData();
        private void BtnZamknij_Click(object sender, EventArgs e) => this.Close();
        private void CboFilterStatus_Changed(object sender, EventArgs e) => ApplyFilter();
        private void Dgv_DoubleClick(object sender, EventArgs e) => BtnEdytuj_Click(sender, e);

        #endregion

        #region InitializeComponent

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.Text          = "Zarządzanie Pokojami";
            this.ClientSize    = new Size(1050, 660);
            this.MinimumSize   = new Size(900, 580);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor     = Color.FromArgb(245, 247, 250);

            var panelHeader = new Panel { Dock = DockStyle.Top, Height = 55, BackColor = Color.FromArgb(39, 174, 96) };
            panelHeader.Controls.Add(new Label
            {
                Text      = "🏨  Zarządzanie Pokojami",
                Font      = new Font("Segoe UI", 14f, FontStyle.Bold),
                ForeColor = Color.White,
                Location  = new Point(15, 12),
                AutoSize  = true
            });

            var panelToolbar = new Panel { Location = new Point(0, 55), Size = new Size(1060, 50), BackColor = Color.White };
            var lblFilter = new Label { Text = "Filtr statusu:", Font = UIHelper.FontBold, Location = new Point(10, 15), AutoSize = true };
            cboFilterStatus = UIHelper.MakeComboBox(200);
            cboFilterStatus.Location             = new Point(95, 12);
            cboFilterStatus.SelectedIndexChanged += CboFilterStatus_Changed;

            btnDodaj   = UIHelper.MakeButton("➕ Dodaj",    UIHelper.ColorSuccess, 110);
            btnEdytuj  = UIHelper.MakeButton("✏️ Edytuj",   UIHelper.ColorPrimary, 110);
            btnUsun    = UIHelper.MakeButton("🗑️ Usuń",     UIHelper.ColorDanger,  110);
            btnOdswiez = UIHelper.MakeButton("🔄 Odśwież",  UIHelper.ColorDark,    110);

            btnDodaj.Location   = new Point(320, 8);
            btnEdytuj.Location  = new Point(438, 8);
            btnUsun.Location    = new Point(556, 8);
            btnOdswiez.Location = new Point(674, 8);

            btnDodaj.Click   += BtnDodaj_Click;
            btnEdytuj.Click  += BtnEdytuj_Click;
            btnUsun.Click    += BtnUsun_Click;
            btnOdswiez.Click += BtnOdswiez_Click;

            panelToolbar.Controls.AddRange(new Control[] { lblFilter, cboFilterStatus, btnDodaj, btnEdytuj, btnUsun, btnOdswiez });


            bs = new BindingSource();


            var panelNav = new Panel { Location = new Point(0, 105), Height = 32, BackColor = Color.FromArgb(230, 242, 235) };
            panelNav.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            navigator = new BindingNavigator(bs) { Dock = DockStyle.Fill, BackColor = Color.FromArgb(230, 242, 235) };
            panelNav.Controls.Add(navigator);


            dgv = new DataGridView { Location = new Point(0, 137), Size = new Size(1050, 470) };
            dgv.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            UIHelper.StyleGrid(dgv);
            dgv.DataSource   = bs;
            dgv.DoubleClick += Dgv_DoubleClick;


            var panelFooter = new Panel { Dock = DockStyle.Bottom, Height = 36, BackColor = Color.White };
            lblCount          = new Label { Text = "Pokoi: 0", Font = UIHelper.FontSmall, ForeColor = Color.Gray, Location = new Point(10, 10), AutoSize = true };
            btnZamknij        = UIHelper.MakeButton("❌ Zamknij", UIHelper.ColorDanger, 110, 28);
            btnZamknij.Location = new Point(925, 4);
            btnZamknij.Click  += BtnZamknij_Click;
            panelFooter.Controls.AddRange(new Control[] { lblCount, btnZamknij });

            this.Controls.AddRange(new Control[] { panelHeader, panelToolbar, panelNav, dgv, panelFooter });
            this.ResumeLayout(false);
        }

        #endregion
    }

    public class DialogPokoj : Form
    {
        private TextBox  txtNumer, txtRodzaj, txtIlosc, txtCena, txtPietro, txtOpis;
        private ComboBox cboStatus;
        private Button   btnOK, btnAnuluj;
        private DataRow  _editRow;

        public DialogPokoj(DataRow editRow)
        {
            _editRow = editRow;
            InitializeComponent();
            LoadStatuses();
            if (editRow != null) LoadRow(editRow);
        }

        private void LoadStatuses()
        {
            cboStatus.Items.Clear();
            foreach (DataRow r in DataManager.Instance.Statusy.Rows)
                cboStatus.Items.Add(new StatusItem((int)r["StatusID"], r["NazwaStatusu"].ToString()));
            if (cboStatus.Items.Count > 0) cboStatus.SelectedIndex = 0;
        }

        private void LoadRow(DataRow row)
        {
            this.Text      = "Edytuj pokój";
            txtNumer.Text  = row["NumerPokoju"].ToString();
            txtRodzaj.Text = row["RodzajPokoju"].ToString();
            txtIlosc.Text  = row["IloscOsob"].ToString();
            txtCena.Text   = row["CenaZaDobe"].ToString();
            txtPietro.Text = row["Pietro"].ToString();
            txtOpis.Text   = row["Opis"].ToString();
            int sid = (int)row["StatusID"];
            foreach (StatusItem item in cboStatus.Items)
                if (item.Id == sid) { cboStatus.SelectedItem = item; break; }
        }

        public void FillRow(DataRow row)
        {
            row["NumerPokoju"]  = txtNumer.Text.Trim();
            row["RodzajPokoju"] = txtRodzaj.Text.Trim();
            row["IloscOsob"]    = int.Parse(txtIlosc.Text.Trim());
            row["CenaZaDobe"]   = decimal.Parse(txtCena.Text.Trim().Replace(",", "."),
                                   System.Globalization.CultureInfo.InvariantCulture);
            row["Pietro"]       = int.Parse(txtPietro.Text.Trim());
            row["Opis"]         = string.IsNullOrWhiteSpace(txtOpis.Text) ? (object)DBNull.Value : txtOpis.Text.Trim();
            row["StatusID"]     = ((StatusItem)cboStatus.SelectedItem).Id;
        }

        private bool Validate2()
        {
            if (string.IsNullOrWhiteSpace(txtNumer.Text))  { UIHelper.ShowError("Podaj numer pokoju."); return false; }
            if (string.IsNullOrWhiteSpace(txtRodzaj.Text)) { UIHelper.ShowError("Podaj rodzaj pokoju."); return false; }
            if (!int.TryParse(txtIlosc.Text, out int il) || il <= 0) { UIHelper.ShowError("Podaj poprawną liczbę osób (> 0)."); return false; }
            string cenaStr = txtCena.Text.Trim().Replace(",", ".");
            if (!decimal.TryParse(cenaStr, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out decimal c) || c < 0)
            { UIHelper.ShowError("Podaj poprawną cenę (>= 0)."); return false; }
            if (!int.TryParse(txtPietro.Text, out int p) || p < 0) { UIHelper.ShowError("Podaj poprawne piętro (>= 0)."); return false; }
            if (cboStatus.SelectedItem == null) { UIHelper.ShowError("Wybierz status."); return false; }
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
            this.Text            = "Nowy pokój";
            this.ClientSize      = new Size(400, 420);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox     = false;
            this.MinimizeBox     = false;
            this.StartPosition   = FormStartPosition.CenterParent;
            this.BackColor       = Color.White;

            int lx = 15, cx = 145, y = 15, dy = 45;

            AddField("Nr pokoju *",  lx, y, cx, out txtNumer,  100); y += dy;
            AddField("Rodzaj *",     lx, y, cx, out txtRodzaj, 225); y += dy;
            AddField("Max osób *",   lx, y, cx, out txtIlosc,  80);  y += dy;
            AddField("Cena/dobę *",  lx, y, cx, out txtCena,   120); y += dy;
            AddField("Piętro *",     lx, y, cx, out txtPietro, 80);  y += dy;

            var lblStatus = new Label { Text = "Status *", Font = UIHelper.FontBold, Location = new Point(lx, y + 4), AutoSize = true };
            cboStatus          = UIHelper.MakeComboBox(225);
            cboStatus.Location = new Point(cx, y);
            this.Controls.Add(lblStatus);
            this.Controls.Add(cboStatus);
            y += dy;

            var lblOpis = new Label { Text = "Opis", Font = UIHelper.FontBold, Location = new Point(lx, y + 4), AutoSize = true };
            txtOpis = new TextBox { Multiline = true, Font = UIHelper.FontNormal, Location = new Point(cx, y), Size = new Size(225, 55), BorderStyle = BorderStyle.FixedSingle };
            this.Controls.Add(lblOpis);
            this.Controls.Add(txtOpis);
            y += 65;

            btnOK          = UIHelper.MakeButton("✔ Zapisz", UIHelper.ColorSuccess, 110);
            btnOK.Location = new Point(145, y);
            btnOK.Click   += BtnOK_Click;

            btnAnuluj              = UIHelper.MakeButton("✘ Anuluj", UIHelper.ColorDanger, 110);
            btnAnuluj.Location     = new Point(263, y);
            btnAnuluj.DialogResult = DialogResult.Cancel;

            this.Controls.AddRange(new Control[] { btnOK, btnAnuluj });
            this.AcceptButton = btnOK;
            this.CancelButton = btnAnuluj;
            this.ResumeLayout(false);
        }

        private void AddField(string label, int lx, int y, int cx, out TextBox txt, int width = 225)
        {
            this.Controls.Add(new Label { Text = label, Font = UIHelper.FontBold, Location = new Point(lx, y + 4), AutoSize = true });
            txt          = UIHelper.MakeTextBox(width);
            txt.Location = new Point(cx, y);
            this.Controls.Add(txt);
        }
    }

    // Pomocniczy typ dla ComboBox statusów
    public class StatusItem
    {
        public int    Id   { get; }
        public string Name { get; }
        public StatusItem(int id, string name) { Id = id; Name = name; }
        public override string ToString() => Name;
    }
}
