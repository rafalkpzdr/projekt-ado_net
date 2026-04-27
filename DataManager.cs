using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace SystemHotelowy
{
    public class DataManager
    {
        #region Singleton

        private static DataManager _instance;
        private static readonly object _lock = new object();

        public static DataManager Instance
        {
            get
            {
                if (_instance == null)
                    lock (_lock)
                        if (_instance == null)
                            _instance = new DataManager();
                return _instance;
            }
        }

        #endregion

        #region Prywatne pola ADO.NET

        private DataSet _ds;
        private SqlDataAdapter _daKlienci;
        private SqlDataAdapter _daPokoje;
        private SqlDataAdapter _daRezerwacje;
        private SqlDataAdapter _daStatusy;
        private SqlDataAdapter _daUslugi;
        private SqlDataAdapter _daRezerwacjeUslugi;

        #endregion

        #region Właściwości publiczne - DataTable

        public DataTable Klienci          => _ds?.Tables["Klienci"];
        public DataTable Pokoje           => _ds?.Tables["Pokoje"];
        public DataTable Rezerwacje       => _ds?.Tables["Rezerwacje"];
        public DataTable Statusy          => _ds?.Tables["Statusy"];
        public DataTable Uslugi           => _ds?.Tables["Uslugi"];
        public DataTable RezerwacjeUslugi => _ds?.Tables["RezerwacjeUslugi"];

        #endregion

        #region Konstruktor

        private DataManager()
        {
            _ds = new DataSet("HotelDS");
            InitAdapters();
            LoadAll();
        }

        #endregion

        #region Inicjalizacja adapterów

        private void InitAdapters()
        {
            string cs = DatabaseConfig.ConnectionString;

            //Klienci
            _daKlienci = new SqlDataAdapter(
                "SELECT KlientID, Imie, Nazwisko, Email, Telefon, Adres, DataRejestracji, CzyVIP FROM Klienci ORDER BY Nazwisko, Imie",
                cs);
            new SqlCommandBuilder(_daKlienci);
            _ds.Tables.Add("Klienci");

            //Pokoje
            _daPokoje = new SqlDataAdapter(
                "SELECT PokojeID, NumerPokoju, RodzajPokoju, IloscOsob, CenaZaDobe, StatusID, Pietro, Opis FROM Pokoje ORDER BY NumerPokoju",
                cs);
            new SqlCommandBuilder(_daPokoje);
            _ds.Tables.Add("Pokoje");

            //Rezerwacje
            _daRezerwacje = new SqlDataAdapter(
                "SELECT RezerwacjaID, KlientID, PokojeID, DataRozpoczecia, DataZakonczenia, " +
                "DataRezerwacji, CenaCalkowita, RabatProcentowy, StatusRezerwacji, Uwagi FROM Rezerwacje ORDER BY DataRozpoczecia DESC",
                cs);
            new SqlCommandBuilder(_daRezerwacje);
            _ds.Tables.Add("Rezerwacje");

            //StatusyPokoi
            _daStatusy = new SqlDataAdapter(
                "SELECT StatusID, NazwaStatusu, Opis, CzyDostepnyDoRezerwacji FROM StatusyPokoi",
                cs);
            new SqlCommandBuilder(_daStatusy);
            _ds.Tables.Add("Statusy");

            //UslugiDodatkowe
            _daUslugi = new SqlDataAdapter(
                "SELECT UslugaID, NazwaUslugi, OpisUslugi, CenaUslugi, CzyAktywna FROM UslugiDodatkowe ORDER BY NazwaUslugi",
                cs);
            new SqlCommandBuilder(_daUslugi);
            _ds.Tables.Add("Uslugi");

            //RezerwacjeUslugi
            _daRezerwacjeUslugi = new SqlDataAdapter(
                "SELECT RezerwacjaUslugaID, RezerwacjaID, UslugaID, Ilosc, DataDodania FROM RezerwacjeUslugi",
                cs);
            new SqlCommandBuilder(_daRezerwacjeUslugi);
            _ds.Tables.Add("RezerwacjeUslugi");
        }

        #endregion

        #region Ładowanie danych

        public void LoadAll()
        {
            try
            {
                foreach (DataTable t in _ds.Tables)
                    t.Clear();

                _daStatusy.Fill(_ds.Tables["Statusy"]);
                _daKlienci.Fill(_ds.Tables["Klienci"]);
                _daPokoje.Fill(_ds.Tables["Pokoje"]);
                _daRezerwacje.Fill(_ds.Tables["Rezerwacje"]);
                _daUslugi.Fill(_ds.Tables["Uslugi"]);
                _daRezerwacjeUslugi.Fill(_ds.Tables["RezerwacjeUslugi"]);
            }
            catch (Exception ex)
            {
                throw new Exception("Błąd ładowania danych: " + ex.Message, ex);
            }
        }

        public void RefreshKlienci()
        {
            _ds.Tables["Klienci"].Clear();
            _daKlienci.Fill(_ds.Tables["Klienci"]);
        }

        public void RefreshPokoje()
        {
            _ds.Tables["Pokoje"].Clear();
            _daPokoje.Fill(_ds.Tables["Pokoje"]);
        }

        public void RefreshRezerwacje()
        {
            _ds.Tables["Rezerwacje"].Clear();
            _daRezerwacje.Fill(_ds.Tables["Rezerwacje"]);
            _ds.Tables["RezerwacjeUslugi"].Clear();
            _daRezerwacjeUslugi.Fill(_ds.Tables["RezerwacjeUslugi"]);
        }

        public void RefreshUslugi()
        {
            _ds.Tables["Uslugi"].Clear();
            _daUslugi.Fill(_ds.Tables["Uslugi"]);
        }

        #endregion

        #region Zapis danych

        public int SaveKlienci()
        {
            try
            {
                DataTable changes = _ds.Tables["Klienci"].GetChanges();
                if (changes == null || changes.Rows.Count == 0) return 0;
                int n = _daKlienci.Update(changes);
                _ds.Tables["Klienci"].AcceptChanges();
                return n;
            }
            catch (Exception ex)
            {
                _ds.Tables["Klienci"].RejectChanges();
                throw new Exception("Błąd zapisu klientów: " + ex.Message, ex);
            }
        }

        public int SavePokoje()
        {
            try
            {
                DataTable changes = _ds.Tables["Pokoje"].GetChanges();
                if (changes == null || changes.Rows.Count == 0) return 0;
                int n = _daPokoje.Update(changes);
                _ds.Tables["Pokoje"].AcceptChanges();
                return n;
            }
            catch (Exception ex)
            {
                _ds.Tables["Pokoje"].RejectChanges();
                throw new Exception("Błąd zapisu pokoi: " + ex.Message, ex);
            }
        }

        public int SaveRezerwacje()
        {
            try
            {
                DataTable changes = _ds.Tables["Rezerwacje"].GetChanges();
                if (changes == null || changes.Rows.Count == 0) return 0;
                int n = _daRezerwacje.Update(changes);
                _ds.Tables["Rezerwacje"].AcceptChanges();
                // Odśwież po zapisie (trigger mógł zmienić dane)
                RefreshRezerwacje();
                return n;
            }
            catch (SqlException ex)
            {
                _ds.Tables["Rezerwacje"].RejectChanges();
                if (ex.Message.Contains("OVERBOOKING") || ex.Message.Contains("zarezerwowany"))
                    throw new Exception("OVERBOOKING: Pokój jest już zarezerwowany w wybranym terminie!\n\nWybierz inny pokój lub zmień daty.", ex);
                throw new Exception("Błąd SQL podczas zapisu rezerwacji:\n" + ex.Message, ex);
            }
            catch (Exception ex)
            {
                _ds.Tables["Rezerwacje"].RejectChanges();
                throw new Exception("Błąd zapisu rezerwacji: " + ex.Message, ex);
            }
        }

        public int SaveUslugi()
        {
            try
            {
                DataTable changes = _ds.Tables["Uslugi"].GetChanges();
                if (changes == null || changes.Rows.Count == 0) return 0;
                int n = _daUslugi.Update(changes);
                _ds.Tables["Uslugi"].AcceptChanges();
                return n;
            }
            catch (Exception ex)
            {
                _ds.Tables["Uslugi"].RejectChanges();
                throw new Exception("Błąd zapisu usług: " + ex.Message, ex);
            }
        }

        public int SaveRezerwacjeUslugi()
        {
            try
            {
                DataTable changes = _ds.Tables["RezerwacjeUslugi"].GetChanges();
                if (changes == null || changes.Rows.Count == 0) return 0;
                int n = _daRezerwacjeUslugi.Update(changes);
                _ds.Tables["RezerwacjeUslugi"].AcceptChanges();
                return n;
            }
            catch (Exception ex)
            {
                _ds.Tables["RezerwacjeUslugi"].RejectChanges();
                throw new Exception("Błąd zapisu usług rezerwacji: " + ex.Message, ex);
            }
        }

        #endregion

        #region Test połączenia

        public bool TestConnection()
        {
            try
            {
                using (var con = new SqlConnection(DatabaseConfig.ConnectionString))
                {
                    con.Open();
                    return true;
                }
            }
            catch { return false; }
        }

        #endregion

        #region Statystyki (dla dashboardu)

        public (int klienci, int pokoje, int aktywneRez, int uslugi, decimal przychodMies) GetStats()
        {
            try
            {
                using (var con = new SqlConnection(DatabaseConfig.ConnectionString))
                {
                    con.Open();
                    string sql = @"
                        SELECT 
                            (SELECT COUNT(*) FROM Klienci) AS Klienci,
                            (SELECT COUNT(*) FROM Pokoje) AS Pokoje,
                            (SELECT COUNT(*) FROM Rezerwacje WHERE StatusRezerwacji = 'Potwierdzona') AS AktywneRez,
                            (SELECT COUNT(*) FROM UslugiDodatkowe WHERE CzyAktywna = 1) AS Uslugi,
                            ISNULL((SELECT SUM(CenaCalkowita) FROM Rezerwacje 
                                    WHERE StatusRezerwacji != 'Anulowana' 
                                      AND YEAR(DataRezerwacji) = YEAR(GETDATE()) 
                                      AND MONTH(DataRezerwacji) = MONTH(GETDATE())), 0) AS PrzychodMies";
                    using (var cmd = new SqlCommand(sql, con))
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                            return (
                                reader.GetInt32(0),
                                reader.GetInt32(1),
                                reader.GetInt32(2),
                                reader.GetInt32(3),
                                reader.GetDecimal(4)
                            );
                    }
                }
            }
            catch { }
            return (0, 0, 0, 0, 0);
        }

        #endregion
    }
}
