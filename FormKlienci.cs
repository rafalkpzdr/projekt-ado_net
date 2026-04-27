using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace SystemHotelowy
{
    public class FormKlienci : Form
    {
        //Komponenty ADO.NET / wiązania danych
        private BindingSource      bs;               
        private BindingNavigator   navigator;         

        //UI
        private DataGridView dgv;
        private TextBox      txtSearch;
        private Button       btnDodaj, btnZapisz, btnAnulujZmiany, btnUsun, btnOdswiez, btnZamknij;
        private Label        lblCount, lblInfo;
        private Panel        panelHeader, panelToolbar, panelNav, panelFooter;

        public FormKlienci()
        {
            InitializeComponent();
            this.Load += FormKlienci_Load;
        }


        private void FormKlienci_Load(object sender, EventArgs e)
        {
            LoadData();
        }

        private void LoadData()
        {
            try
            {
                DataManager.Instance.RefreshKlienci();

                // Podłącz DataTable do BindingSource
                bs.DataSource = DataManager.Instance.Klienci;

                ConfigureColumns();
                UpdateCount();
                SetInfoLabel("Dane załadowane. Możesz edytować komórki bezpośrednio w tabeli lub użyć przycisków.");
            }
            catch (Exception ex)
            {
                UIHelper.ShowError("Błąd ładowania klientów:\n" + ex.Message);
            }
        }

        private void ConfigureColumns()
        {
            if (dgv.Columns.Contains("KlientID"))
            {
                dgv.Columns["KlientID"].HeaderText  = "ID";
                dgv.Columns["KlientID"].ReadOnly    = true;   
                dgv.Columns["KlientID"].FillWeight  = 5;
                dgv.Columns["KlientID"].MinimumWidth = 40;
            }
            if (dgv.Columns.Contains("Imie"))
            {
                dgv.Columns["Imie"].HeaderText = "Imię";
                dgv.Columns["Imie"].FillWeight = 12;
            }
            if (dgv.Columns.Contains("Nazwisko"))
            {
                dgv.Columns["Nazwisko"].FillWeight = 14;
            }
            if (dgv.Columns.Contains("Email"))
            {
                dgv.Columns["Email"].FillWeight = 20;
            }
            if (dgv.Columns.Contains("Telefon"))
            {
                dgv.Columns["Telefon"].FillWeight = 12;
            }
            if (dgv.Columns.Contains("Adres"))
            {
                dgv.Columns["Adres"].FillWeight = 22;
            }
            if (dgv.Columns.Contains("DataRejestracji"))
            {
                dgv.Columns["DataRejestracji"].HeaderText = "Data rejestr.";
                dgv.Columns["DataRejestracji"].DefaultCellStyle.Format = "yyyy-MM-dd";
                dgv.Columns["DataRejestracji"].ReadOnly   = true;  
                dgv.Columns["DataRejestracji"].FillWeight = 10;
            }
            if (dgv.Columns.Contains("CzyVIP"))
            {
                dgv.Columns["CzyVIP"].HeaderText = "VIP";
                dgv.Columns["CzyVIP"].FillWeight = 5;
                dgv.Columns["CzyVIP"].MinimumWidth = 45;
            }
        }

        private void TxtSearch_TextChanged(object sender, EventArgs e)
        {
            string q = txtSearch.Text.Trim().Replace("'", "''");
            if (string.IsNullOrEmpty(q))
                bs.RemoveFilter();
            else
                bs.Filter = $"Imie LIKE '%{q}%' OR Nazwisko LIKE '%{q}%' OR Email LIKE '%{q}%' OR Telefon LIKE '%{q}%'";
            UpdateCount();
        }

        private void BtnDodaj_Click(object sender, EventArgs e)
        {
            using (var dlg = new DialogKlient(null))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        // Dodanie nowego wiersza
                        var row = DataManager.Instance.Klienci.NewRow();
                        row["DataRejestracji"] = DateTime.Now;
                        dlg.FillRow(row);
                        DataManager.Instance.Klienci.Rows.Add(row);

                        // Zapis przez SqlDataAdapter
                        DataManager.Instance.SaveKlienci();
                        DataManager.Instance.RefreshKlienci();

                        bs.DataSource = DataManager.Instance.Klienci;
                        UpdateCount();
                        UIHelper.ShowSuccess("Klient dodany pomyślnie.");
                        SetInfoLabel("Klient dodany i zapisany w bazie.");
                    }
                    catch (Exception ex)
                    {
                        UIHelper.ShowError("Błąd dodawania:\n" + ex.Message);
                    }
                }
            }
        }


        private void BtnZapisz_Click(object sender, EventArgs e)
        {
            // Zatwierdzienie 
            dgv.EndEdit();
            bs.EndEdit();

            // Uzupełnienie DataRejestracji
            foreach (DataRow row in DataManager.Instance.Klienci.Rows)
            {
                if (row.RowState == DataRowState.Added && (row["DataRejestracji"] == DBNull.Value || row["DataRejestracji"] == null))
                    row["DataRejestracji"] = DateTime.Now;
            }

            try
            {
                int n = DataManager.Instance.SaveKlienci();
                DataManager.Instance.RefreshKlienci();
                bs.DataSource = DataManager.Instance.Klienci;
                UpdateCount();
                if (n > 0)
                {
                    UIHelper.ShowSuccess($"Zapisano {n} zmian(y) w bazie danych.");
                    SetInfoLabel($"Zapisano {n} zmian(y).");
                }
                else
                {
                    SetInfoLabel("Brak zmian do zapisania.");
                }
            }
            catch (Exception ex)
            {
                UIHelper.ShowError("Błąd zapisu:\n\n" + ex.Message);
                SetInfoLabel("Błąd zapisu – zmiany cofnięte.");
            }
        }

        private void BtnAnulujZmiany_Click(object sender, EventArgs e)
        {
            if (!UIHelper.Confirm("Odrzucić wszystkie niezapisane zmiany?")) return;
            dgv.CancelEdit();
            bs.CancelEdit();
            DataManager.Instance.Klienci.RejectChanges();
            DataManager.Instance.RefreshKlienci();
            bs.DataSource = DataManager.Instance.Klienci;
            UpdateCount();
            SetInfoLabel("Zmiany cofnięte.");
        }

        private void BtnUsun_Click(object sender, EventArgs e)
        {
            if (bs.Current == null)
            {
                UIHelper.ShowError("Wybierz klienta do usunięcia.");
                return;
            }

            var drv = bs.Current as DataRowView;
            if (drv == null) return;

            string nazwa = $"{drv["Imie"]} {drv["Nazwisko"]}";
            if (!UIHelper.Confirm($"Czy na pewno usunąć klienta:\n{nazwa}?\n\nUWAGA: Usunięcie jest niemożliwe jeśli klient ma przypisane rezerwacje."))
                return;

            try
            {
                drv.Row.Delete();
                DataManager.Instance.SaveKlienci();
                DataManager.Instance.RefreshKlienci();
                bs.DataSource = DataManager.Instance.Klienci;
                UpdateCount();
                UIHelper.ShowSuccess("Klient usunięty.");
                SetInfoLabel("Klient usunięty z bazy.");
            }
            catch (Exception ex)
            {
                UIHelper.ShowError("Nie można usunąć klienta.\nPrawdopodobnie ma przypisane rezerwacje.\n\n" + ex.Message);
                DataManager.Instance.RefreshKlienci();
                bs.DataSource = DataManager.Instance.Klienci;
                SetInfoLabel("Błąd usuwania – dane odświeżone.");
            }
        }

        private void BtnOdswiez_Click(object sender, EventArgs e)
        {
            if (DataManager.Instance.Klienci.GetChanges() != null)
            {
                if (!UIHelper.Confirm("Są niezapisane zmiany. Odświeżenie je utraci. Kontynuować?"))
                    return;
            }
            txtSearch.Text = "";
            LoadData();
        }

        private void BtnZamknij_Click(object sender, EventArgs e)
        {
            if (DataManager.Instance.Klienci.GetChanges() != null)
            {
                var res = MessageBox.Show(
                    "Są niezapisane zmiany. Zapisać przed zamknięciem?",
                    "Niezapisane zmiany",
                    MessageBoxButtons.YesNoCancel,
                    MessageBoxIcon.Warning);

                if (res == DialogResult.Yes)
                    BtnZapisz_Click(null, null);
                else if (res == DialogResult.Cancel)
                    return;
            }
            this.Close();
        }

        private void Dgv_DoubleClick(object sender, EventArgs e)
        {
            if (bs.Current == null) return;
            var drv = bs.Current as DataRowView;
            if (drv == null) return;

            using (var dlg = new DialogKlient(drv.Row))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        dlg.FillRow(drv.Row);
                        DataManager.Instance.SaveKlienci();
                        DataManager.Instance.RefreshKlienci();
                        bs.DataSource = DataManager.Instance.Klienci;
                        UIHelper.ShowSuccess("Zaktualizowano klienta.");
                        SetInfoLabel("Klient zaktualizowany.");
                    }
                    catch (Exception ex)
                    {
                        UIHelper.ShowError("Błąd edycji:\n" + ex.Message);
                    }
                }
            }
        }

        private void Dgv_RowPrePaint(object sender, DataGridViewRowPrePaintEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dgv.Rows.Count) return;
            var row = dgv.Rows[e.RowIndex];
            if (row.DataBoundItem is DataRowView drv)
            {
                if (drv.Row.RowState == DataRowState.Modified)
                    row.DefaultCellStyle.BackColor = Color.FromArgb(255, 255, 200);
                else if (drv.Row.RowState == DataRowState.Added)
                    row.DefaultCellStyle.BackColor = Color.FromArgb(220, 255, 220);
                else
                    row.DefaultCellStyle.BackColor = (e.RowIndex % 2 == 0) ? Color.White : Color.FromArgb(248, 249, 250);
            }
        }

        private void UpdateCount()
        {
            lblCount.Text = $"Klientów: {bs?.Count ?? 0}";
        }

        private void SetInfoLabel(string msg)
        {
            lblInfo.Text = msg;
        }
        private void InitializeComponent()
        {
            this.SuspendLayout();

            this.Text          = "Zarządzanie Klientami";
            this.ClientSize    = new Size(1100, 680);
            this.MinimumSize   = new Size(900, 600);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor     = Color.FromArgb(245, 247, 250);

            panelHeader = new Panel { Dock = DockStyle.Top, Height = 55, BackColor = UIHelper.ColorPrimary };
            panelHeader.Controls.Add(new Label
            {
                Text      = "👥  Zarządzanie Klientami",
                Font      = new Font("Segoe UI", 14f, FontStyle.Bold),
                ForeColor = Color.White,
                Location  = new Point(15, 12),
                AutoSize  = true
            });

            panelToolbar = new Panel { Location = new Point(0, 55), Size = new Size(1110, 50), BackColor = Color.White };

            var lblSearch = new Label { Text = "🔍 Szukaj:", Font = UIHelper.FontBold, Location = new Point(10, 15), AutoSize = true };
            txtSearch = UIHelper.MakeTextBox(200);
            txtSearch.Location     = new Point(80, 12);
            txtSearch.TextChanged += TxtSearch_TextChanged;

            btnDodaj        = UIHelper.MakeButton("➕ Dodaj",         UIHelper.ColorSuccess, 110);
            btnZapisz       = UIHelper.MakeButton("💾 Zapisz",         UIHelper.ColorPrimary, 110);
            btnAnulujZmiany = UIHelper.MakeButton("↩ Cofnij",          UIHelper.ColorWarning, 110);
            btnUsun         = UIHelper.MakeButton("🗑️ Usuń",           UIHelper.ColorDanger,  110);
            btnOdswiez      = UIHelper.MakeButton("🔄 Odśwież",        UIHelper.ColorDark,    110);

            btnDodaj.Location        = new Point(298, 8);
            btnZapisz.Location       = new Point(416, 8);
            btnAnulujZmiany.Location = new Point(534, 8);
            btnUsun.Location         = new Point(652, 8);
            btnOdswiez.Location      = new Point(770, 8);

            btnDodaj.Click        += BtnDodaj_Click;
            btnZapisz.Click       += BtnZapisz_Click;
            btnAnulujZmiany.Click += BtnAnulujZmiany_Click;
            btnUsun.Click         += BtnUsun_Click;
            btnOdswiez.Click      += BtnOdswiez_Click;

            panelToolbar.Controls.AddRange(new Control[] {
                lblSearch, txtSearch,
                btnDodaj, btnZapisz, btnAnulujZmiany, btnUsun, btnOdswiez
            });

            bs = new BindingSource();

            panelNav = new Panel { Location = new Point(0, 105), Height = 32, BackColor = Color.FromArgb(230, 235, 242) };
            panelNav.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            navigator = new BindingNavigator(bs)
            {
                Dock      = DockStyle.Fill,
                BackColor = Color.FromArgb(230, 235, 242)
            };
            panelNav.Controls.Add(navigator);

            dgv = new DataGridView
            {
                Location = new Point(0, 137),
                Anchor   = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };
            dgv.Size = new Size(1100, 480);

            UIHelper.StyleGridEditable(dgv);

            // Podłącz BindingSource
            dgv.DataSource       = bs;
            dgv.DoubleClick     += Dgv_DoubleClick;
            dgv.RowPrePaint     += Dgv_RowPrePaint;

            panelFooter = new Panel { Dock = DockStyle.Bottom, Height = 40, BackColor = Color.White };

            lblCount = new Label
            {
                Text      = "Klientów: 0",
                Font      = UIHelper.FontSmall,
                ForeColor = Color.Gray,
                Location  = new Point(10, 12),
                AutoSize  = true
            };

            lblInfo = new Label
            {
                Text      = "Edytuj komórki bezpośrednio lub użyj przycisku Dodaj. Pamiętaj kliknąć 💾 Zapisz.",
                Font      = UIHelper.FontSmall,
                ForeColor = Color.FromArgb(80, 80, 80),
                Location  = new Point(120, 12),
                AutoSize  = true
            };

            btnZamknij          = UIHelper.MakeButton("❌ Zamknij", UIHelper.ColorDanger, 110, 30);
            btnZamknij.Location = new Point(975, 5);
            btnZamknij.Click   += BtnZamknij_Click;

            panelFooter.Controls.AddRange(new Control[] { lblCount, lblInfo, btnZamknij });

            this.Controls.AddRange(new Control[] {
                panelHeader, panelToolbar, panelNav, dgv, panelFooter
            });

            this.ResumeLayout(false);
        }
    }

    public class DialogKlient : Form
    {
        private TextBox  txtImie, txtNazwisko, txtEmail, txtTelefon, txtAdres;
        private CheckBox chkVIP;
        private Button   btnOK, btnAnuluj;
        private DataRow  _editRow;

        public DialogKlient(DataRow editRow)
        {
            _editRow = editRow;
            InitializeComponent();
            if (editRow != null) LoadRow(editRow);
        }

        private void LoadRow(DataRow row)
        {
            this.Text        = "Edytuj klienta";
            txtImie.Text     = row["Imie"].ToString();
            txtNazwisko.Text = row["Nazwisko"].ToString();
            txtEmail.Text    = row["Email"].ToString();
            txtTelefon.Text  = row["Telefon"].ToString();
            txtAdres.Text    = row["Adres"].ToString();
            chkVIP.Checked   = row["CzyVIP"] != DBNull.Value && (bool)row["CzyVIP"];
        }

        public void FillRow(DataRow row)
        {
            row["Imie"]     = txtImie.Text.Trim();
            row["Nazwisko"] = txtNazwisko.Text.Trim();
            row["Email"]    = txtEmail.Text.Trim();
            row["Telefon"]  = txtTelefon.Text.Trim();
            row["Adres"]    = string.IsNullOrWhiteSpace(txtAdres.Text) ? (object)DBNull.Value : txtAdres.Text.Trim();
            row["CzyVIP"]   = chkVIP.Checked;
            if (_editRow == null)
                row["DataRejestracji"] = DateTime.Now;
        }

        private bool Validate2()
        {
            if (string.IsNullOrWhiteSpace(txtImie.Text))     { UIHelper.ShowError("Podaj imię.");         txtImie.Focus();     return false; }
            if (string.IsNullOrWhiteSpace(txtNazwisko.Text)) { UIHelper.ShowError("Podaj nazwisko.");     txtNazwisko.Focus(); return false; }
            if (string.IsNullOrWhiteSpace(txtEmail.Text))    { UIHelper.ShowError("Podaj email.");        txtEmail.Focus();    return false; }
            if (!txtEmail.Text.Contains("@"))                { UIHelper.ShowError("Niepoprawny email.");  txtEmail.Focus();    return false; }
            if (string.IsNullOrWhiteSpace(txtTelefon.Text))  { UIHelper.ShowError("Podaj numer telefonu."); txtTelefon.Focus(); return false; }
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
            this.Text            = "Nowy klient";
            this.ClientSize      = new Size(400, 390);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox     = false;
            this.MinimizeBox     = false;
            this.StartPosition   = FormStartPosition.CenterParent;
            this.BackColor       = Color.White;

            int lx = 20, cx = 130, y = 20, dy = 45;

            AddField("Imię *",     lx, y, cx, out txtImie);     y += dy;
            AddField("Nazwisko *", lx, y, cx, out txtNazwisko); y += dy;
            AddField("Email *",    lx, y, cx, out txtEmail);    y += dy;
            AddField("Telefon *",  lx, y, cx, out txtTelefon);  y += dy;
            AddField("Adres",      lx, y, cx, out txtAdres);    y += dy;

            chkVIP = new CheckBox
            {
                Text     = "Klient VIP",
                Font     = UIHelper.FontNormal,
                Location = new Point(cx, y),
                AutoSize = true
            };
            this.Controls.Add(chkVIP);
            y += 40;

            btnOK = UIHelper.MakeButton("✔ Zapisz", UIHelper.ColorSuccess, 110);
            btnOK.Location = new Point(130, y);
            btnOK.Click   += BtnOK_Click;

            btnAnuluj = UIHelper.MakeButton("✘ Anuluj", UIHelper.ColorDanger, 110);
            btnAnuluj.Location    = new Point(248, y);
            btnAnuluj.DialogResult = DialogResult.Cancel;

            this.Controls.AddRange(new Control[] { btnOK, btnAnuluj });
            this.AcceptButton = btnOK;
            this.CancelButton = btnAnuluj;
            this.ResumeLayout(false);
        }

        private void AddField(string label, int lx, int y, int cx, out TextBox txt)
        {
            this.Controls.Add(new Label
            {
                Text     = label,
                Font     = UIHelper.FontBold,
                Location = new Point(lx, y + 4),
                AutoSize = true
            });
            txt          = UIHelper.MakeTextBox(240);
            txt.Location = new Point(cx, y);
            this.Controls.Add(txt);
        }
    }
}
