================================================================================
SYSTEM HOTELOWY – ADO.NET / Windows Forms / MS SQL Server
Projekt zaliczeniowy – Programowanie w technologii ADO.NET
Rok akademicki 2025/2026
================================================================================

1. WYMAGANIA SYSTEMOWE
----------------------
- Windows 10/11
- .NET Framework 4.7.2 lub nowszy
- Microsoft SQL Server (Standard, Express lub LocalDB)
- Visual Studio 2019/2022 (do kompilacji)

2. KONFIGURACJA BAZY DANYCH
-----------------------------
a) Uruchom SQL Server Management Studio lub sqlcmd.
b) Wykonaj skrypt: SystemHotelowy_BazaDanych.sql
   (tworzy bazę, tabele, widoki, triggery, dane testowe)
c) Otwórz plik DatabaseConfig.cs i dostosuj ConnectionString:

   OPCJA A – SQL Server Standard (Windows Auth):
     Data Source=(local);Initial Catalog=SystemHotelowy;Integrated Security=true;TrustServerCertificate=true;

   OPCJA B – SQL Server Express:
     Data Source=.\SQLEXPRESS;Initial Catalog=SystemHotelowy;Integrated Security=true;TrustServerCertificate=true;

   OPCJA C – SQL Auth:
     Data Source=(local);Initial Catalog=SystemHotelowy;User ID=sa;Password=TWOJE_HASLO;TrustServerCertificate=true;

3. URUCHOMIENIE APLIKACJI
--------------------------
a) Otwórz projekt w Visual Studio.
b) Skompiluj (Ctrl+Shift+B) i uruchom (F5).
c) Na ekranie głównym (Dashboard) sprawdź wskaźnik połączenia (prawy górny róg).
   "● Połączono z bazą danych" – zielony = OK.

4. OPIS MODUŁÓW
----------------

4.1 KLIENCI (FormKlienci)
   - Tabela DataGridView w trybie EDYTOWALNYM INLINE:
     * Kliknij komórkę i wpisz wartość, aby ją zmienić.
     * Na dole tabeli pojawia się pusty wiersz – wpisz dane nowego klienta.
     * Wiersze zmienione są podświetlone na żółto, nowe na zielono.
   - Przyciski:
     * ➕ Dodaj    – otwiera dialog z formularzem nowego klienta
     * 💾 Zapisz  – zapisuje WSZYSTKIE oczekujące zmiany do bazy (SqlDataAdapter.Update)
     * ↩ Cofnij  – odrzuca niezapisane zmiany (DataTable.RejectChanges)
     * 🗑️ Usuń   – usuwa zaznaczonego klienta (niemożliwe jeśli ma rezerwacje)
     * 🔄 Odśwież – ponownie ładuje dane z bazy
   - BindingNavigator (pasek nawigacji nad tabelą) – pozwala poruszać się
     strzałkami do pierwszego/poprzedniego/następnego/ostatniego rekordu.
   - Pole wyszukiwania – filtruje po imieniu, nazwisku, emailu, telefonie.
   - Podwójne kliknięcie wiersza – otwiera dialog edycji.

4.2 POKOJE (FormPokoje)
   - Wyświetla listę pokoi z filtrem po statusie.
   - ➕ Dodaj / ✏️ Edytuj / 🗑️ Usuń – operacje przez dialog.
   - BindingNavigator – nawigacja po rekordach.
   - Podwójne kliknięcie – edycja pokoju.

4.3 REZERWACJE (FormRezerwacje)
   - Wyświetla rezerwacje z filtrem statusu (Potwierdzona/Anulowana/Zakończona).
   - Kolorowanie wierszy: szary = anulowana, zielony = zakończona.
   - ➕ Dodaj – dialog nowej rezerwacji z automatycznym przeliczaniem ceny.
   - ✏️ Edytuj – edycja wybranej rezerwacji.
   - 🚫 Anuluj rez. – zmiana statusu na "Anulowana".
   - ⭐ Usługi – okno zarządzania usługami przypisanymi do rezerwacji.
   - 🗑️ Usuń – usuwa rezerwację (CASCADE DELETE usuwa też usługi).
   - BindingNavigator – nawigacja po rekordach.
   - Trigger w bazie zapobiega overbookingowi.

4.4 USŁUGI DODATKOWE (FormUslugi)
   - Wyświetla usługi z opcjonalnym filtrem "Tylko aktywne".
   - ➕ Dodaj / ✏️ Edytuj – dialog usługi.
   - 🔀 Aktyw./Dez. – zmiana flagi CzyAktywna.
   - 🗑️ Usuń – usuwa usługę (niemożliwe jeśli jest w rezerwacjach).
   - BindingNavigator – nawigacja po rekordach.

5. ARCHITEKTURA ADO.NET (wg wytycznych)
-----------------------------------------
- Model BEZPOŁĄCZENIOWY:
  * DataSet "HotelDS" zawiera 6 DataTable (Klienci, Pokoje, Rezerwacje,
    Statusy, Uslugi, RezerwacjeUslugi).
  * SqlDataAdapter (x6) + SqlCommandBuilder – automatyczne generowanie
    poleceń INSERT/UPDATE/DELETE.
  * Zapis: DataAdapter.Update(DataTable.GetChanges()) → AcceptChanges().
  * Odrzucenie zmian: DataTable.RejectChanges().
- Model POŁĄCZENIOWY (uzupełniający):
  * SqlConnection/SqlCommand w DataManager.GetStats() – statystyki dashboard.
  * SqlConnection/SqlCommand w FormUslugiRezerwacji – usunięcie usługi z rez.
- BindingSource – pośredniczy między DataTable a DataGridView w każdym formularzu.
- BindingNavigator – nawigacja po rekordach w każdym formularzu (wytyczna 9).
- DataGridView – wyświetlanie danych, w FormKlienci tryb edytowalny inline.
- Obsługa wyjątków – try/catch w każdej operacji CRUD i ładowaniu danych.

6. STRUKTURA BAZY DANYCH (6 tabel)
------------------------------------
StatusyPokoi       – słownik statusów pokoi
Klienci            – dane klientów hotelu
Pokoje             – informacje o pokojach
Rezerwacje         – rezerwacje powiązane z klientami i pokojami
UslugiDodatkowe    – katalog usług dodatkowych
RezerwacjeUslugi   – tabela łącząca rezerwacje z usługami (M:N)

7. REGUŁY BIZNESOWE
--------------------
- Ochrona przed OVERBOOKINGIEM: trigger TR_Rezerwacje_SprawdzDostepnosc_INSERT
  i _UPDATE blokują rezerwacje nakładające się terminami.
- Usunięcie klienta niemożliwe gdy ma rezerwacje (FK z Klienci → Rezerwacje).
- Usunięcie pokoju niemożliwe gdy ma rezerwacje (FK z Pokoje → Rezerwacje).
- Usunięcie rezerwacji usuwa jej usługi (CASCADE DELETE).
- DataZakonczenia > DataRozpoczecia (CHECK w bazie + walidacja w UI).
- Email klienta musi zawierać '@' (walidacja w DialogKlient).

================================================================================
Kontakt z prowadzącym: karol.korczak@uni.lodz.pl
================================================================================
