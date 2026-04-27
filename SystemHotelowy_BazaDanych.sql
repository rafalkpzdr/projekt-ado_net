
USE master;
GO

IF EXISTS (SELECT name FROM sys.databases WHERE name = 'SystemHotelowy')
BEGIN
    ALTER DATABASE SystemHotelowy SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE SystemHotelowy;
END
GO

CREATE DATABASE SystemHotelowy;
GO

USE SystemHotelowy;
GO


CREATE TABLE StatusyPokoi (
    StatusID INT PRIMARY KEY IDENTITY(1,1),
    NazwaStatusu NVARCHAR(50) NOT NULL UNIQUE,
    Opis NVARCHAR(200) NULL,
    CzyDostepnyDoRezerwacji BIT NOT NULL DEFAULT 1
);
GO


CREATE TABLE Klienci (
    KlientID INT PRIMARY KEY IDENTITY(1,1),
    Imie NVARCHAR(50) NOT NULL,
    Nazwisko NVARCHAR(50) NOT NULL,
    Email NVARCHAR(100) NOT NULL UNIQUE,
    Telefon NVARCHAR(20) NOT NULL,
    Adres NVARCHAR(200) NULL,
    DataRejestracji DATETIME NOT NULL DEFAULT GETDATE(),
    CzyVIP BIT NOT NULL DEFAULT 0
);
GO


CREATE TABLE Pokoje (
    PokojeID INT PRIMARY KEY IDENTITY(1,1),
    NumerPokoju NVARCHAR(10) NOT NULL UNIQUE,
    RodzajPokoju NVARCHAR(50) NOT NULL,
    IloscOsob INT NOT NULL CHECK (IloscOsob > 0),
    CenaZaDobe DECIMAL(10,2) NOT NULL CHECK (CenaZaDobe >= 0),
    StatusID INT NOT NULL,
    Pietro INT NOT NULL CHECK (Pietro >= 0),
    Opis NVARCHAR(500) NULL,
    CONSTRAINT FK_Pokoje_StatusyPokoi FOREIGN KEY (StatusID) 
        REFERENCES StatusyPokoi(StatusID)
);
GO

CREATE TABLE Rezerwacje (
    RezerwacjaID INT PRIMARY KEY IDENTITY(1,1),
    KlientID INT NOT NULL,
    PokojeID INT NOT NULL,
    DataRozpoczecia DATE NOT NULL,
    DataZakonczenia DATE NOT NULL,
    DataRezerwacji DATETIME NOT NULL DEFAULT GETDATE(),
    CenaCalkowita DECIMAL(10,2) NOT NULL CHECK (CenaCalkowita >= 0),
    RabatProcentowy DECIMAL(5,2) NULL,
    StatusRezerwacji NVARCHAR(30) NOT NULL DEFAULT 'Potwierdzona',
    Uwagi NVARCHAR(500) NULL,
    CONSTRAINT FK_Rezerwacje_Klienci FOREIGN KEY (KlientID) 
        REFERENCES Klienci(KlientID),
    CONSTRAINT FK_Rezerwacje_Pokoje FOREIGN KEY (PokojeID) 
        REFERENCES Pokoje(PokojeID),
    CONSTRAINT CHK_Rezerwacje_Daty CHECK (DataZakonczenia > DataRozpoczecia)
);
GO

CREATE TABLE UslugiDodatkowe (
    UslugaID INT PRIMARY KEY IDENTITY(1,1),
    NazwaUslugi NVARCHAR(100) NOT NULL,
    OpisUslugi NVARCHAR(300) NULL,
    CenaUslugi DECIMAL(10,2) NOT NULL CHECK (CenaUslugi >= 0),
    CzyAktywna BIT NOT NULL DEFAULT 1
);
GO

CREATE TABLE RezerwacjeUslugi (
    RezerwacjaUslugaID INT PRIMARY KEY IDENTITY(1,1),
    RezerwacjaID INT NOT NULL,
    UslugaID INT NOT NULL,
    Ilosc INT NOT NULL DEFAULT 1 CHECK (Ilosc > 0),
    DataDodania DATETIME NOT NULL DEFAULT GETDATE(),
    CONSTRAINT FK_RezerwacjeUslugi_Rezerwacje FOREIGN KEY (RezerwacjaID) 
        REFERENCES Rezerwacje(RezerwacjaID) ON DELETE CASCADE,
    CONSTRAINT FK_RezerwacjeUslugi_Uslugi FOREIGN KEY (UslugaID) 
        REFERENCES UslugiDodatkowe(UslugaID)
);
GO



CREATE NONCLUSTERED INDEX IX_Klienci_Email ON Klienci(Email);
CREATE NONCLUSTERED INDEX IX_Pokoje_Status ON Pokoje(StatusID);
CREATE NONCLUSTERED INDEX IX_Rezerwacje_Daty ON Rezerwacje(DataRozpoczecia, DataZakonczenia);
CREATE NONCLUSTERED INDEX IX_Rezerwacje_Klient ON Rezerwacje(KlientID);
CREATE NONCLUSTERED INDEX IX_Rezerwacje_Pokoj ON Rezerwacje(PokojeID);
GO




CREATE FUNCTION dbo.fn_SprawdzDostepnoscPokoju
(
    @PokojeID INT,
    @DataOd DATE,
    @DataDo DATE,
    @WykluczonaRezerwacjaID INT = NULL
)
RETURNS BIT
AS
BEGIN
    DECLARE @CzyDostepny BIT = 1;
    
    IF EXISTS (
        SELECT 1 
        FROM Rezerwacje 
        WHERE PokojeID = @PokojeID
            AND StatusRezerwacji = 'Potwierdzona'
            AND (RezerwacjaID != @WykluczonaRezerwacjaID OR @WykluczonaRezerwacjaID IS NULL)
            AND (
                (@DataOd >= DataRozpoczecia AND @DataOd < DataZakonczenia) OR
                (@DataDo > DataRozpoczecia AND @DataDo <= DataZakonczenia) OR
                (@DataOd <= DataRozpoczecia AND @DataDo >= DataZakonczenia)
            )
    )
    BEGIN
        SET @CzyDostepny = 0;
    END
    
    RETURN @CzyDostepny;
END
GO

CREATE PROCEDURE sp_ObliczCeneRezerwacji
    @RezerwacjaID INT,
    @CenaCalkowita DECIMAL(10,2) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @CenaZaDobe DECIMAL(10,2);
    DECLARE @LiczbaDni INT;
    DECLARE @CenaUslugi DECIMAL(10,2);
    
    SELECT 
        @CenaZaDobe = p.CenaZaDobe,
        @LiczbaDni = DATEDIFF(DAY, r.DataRozpoczecia, r.DataZakonczenia)
    FROM Rezerwacje r
    INNER JOIN Pokoje p ON r.PokojeID = p.PokojeID
    WHERE r.RezerwacjaID = @RezerwacjaID;
    
    SET @CenaCalkowita = @CenaZaDobe * @LiczbaDni;
    
    SELECT @CenaUslugi = ISNULL(SUM(u.CenaUslugi * ru.Ilosc), 0)
    FROM RezerwacjeUslugi ru
    INNER JOIN UslugiDodatkowe u ON ru.UslugaID = u.UslugaID
    WHERE ru.RezerwacjaID = @RezerwacjaID;
    
    SET @CenaCalkowita = @CenaCalkowita + @CenaUslugi;
END
GO

CREATE TRIGGER TR_Rezerwacje_SprawdzDostepnosc_INSERT
ON Rezerwacje
INSTEAD OF INSERT
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @PokojeID INT;
    DECLARE @DataOd DATE;
    DECLARE @DataDo DATE;
    
    DECLARE rezerwacja_cursor CURSOR FOR
    SELECT PokojeID, DataRozpoczecia, DataZakonczenia FROM inserted;
    
    OPEN rezerwacja_cursor;
    FETCH NEXT FROM rezerwacja_cursor INTO @PokojeID, @DataOd, @DataDo;
    
    WHILE @@FETCH_STATUS = 0
    BEGIN
        IF dbo.fn_SprawdzDostepnoscPokoju(@PokojeID, @DataOd, @DataDo, NULL) = 0
        BEGIN
            RAISERROR('BŁĄD OVERBOOKING: Pokój jest już zarezerwowany w tym terminie!', 16, 1);
            ROLLBACK TRANSACTION;
            RETURN;
        END
        
        FETCH NEXT FROM rezerwacja_cursor INTO @PokojeID, @DataOd, @DataDo;
    END
    
    CLOSE rezerwacja_cursor;
    DEALLOCATE rezerwacja_cursor;
    
    INSERT INTO Rezerwacje (KlientID, PokojeID, DataRozpoczecia, DataZakonczenia, 
                           DataRezerwacji, CenaCalkowita, RabatProcentowy, StatusRezerwacji, Uwagi)
    SELECT KlientID, PokojeID, DataRozpoczecia, DataZakonczenia, 
           DataRezerwacji, CenaCalkowita, RabatProcentowy, StatusRezerwacji, Uwagi
    FROM inserted;
END
GO

CREATE TRIGGER TR_Rezerwacje_SprawdzDostepnosc_UPDATE
ON Rezerwacje
INSTEAD OF UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    
    IF UPDATE(DataRozpoczecia) OR UPDATE(DataZakonczenia) OR UPDATE(PokojeID)
    BEGIN
        DECLARE @RezerwacjaID INT;
        DECLARE @PokojeID INT;
        DECLARE @DataOd DATE;
        DECLARE @DataDo DATE;
        
        DECLARE rezerwacja_cursor CURSOR FOR
        SELECT RezerwacjaID, PokojeID, DataRozpoczecia, DataZakonczenia FROM inserted;
        
        OPEN rezerwacja_cursor;
        FETCH NEXT FROM rezerwacja_cursor INTO @RezerwacjaID, @PokojeID, @DataOd, @DataDo;
        
        WHILE @@FETCH_STATUS = 0
        BEGIN
            IF dbo.fn_SprawdzDostepnoscPokoju(@PokojeID, @DataOd, @DataDo, @RezerwacjaID) = 0
            BEGIN
                RAISERROR('BŁĄD OVERBOOKING: Pokój jest już zarezerwowany w tym terminie!', 16, 1);
                ROLLBACK TRANSACTION;
                RETURN;
            END
            
            FETCH NEXT FROM rezerwacja_cursor INTO @RezerwacjaID, @PokojeID, @DataOd, @DataDo;
        END
        
        CLOSE rezerwacja_cursor;
        DEALLOCATE rezerwacja_cursor;
    END
    
    UPDATE r
    SET r.KlientID          = i.KlientID,
        r.PokojeID          = i.PokojeID,
        r.DataRozpoczecia   = i.DataRozpoczecia,
        r.DataZakonczenia   = i.DataZakonczenia,
        r.DataRezerwacji    = i.DataRezerwacji,
        r.CenaCalkowita     = i.CenaCalkowita,
        r.RabatProcentowy   = i.RabatProcentowy,
        r.StatusRezerwacji  = i.StatusRezerwacji,
        r.Uwagi             = i.Uwagi
    FROM Rezerwacje r
    INNER JOIN inserted i ON r.RezerwacjaID = i.RezerwacjaID;
END
GO

CREATE VIEW vw_SzczegolyRezerwacji
AS
SELECT 
    r.RezerwacjaID,
    k.Imie + ' ' + k.Nazwisko AS KlientPelneImie,
    k.Email AS KlientEmail,
    k.Telefon AS KlientTelefon,
    p.NumerPokoju,
    p.RodzajPokoju,
    r.DataRozpoczecia,
    r.DataZakonczenia,
    DATEDIFF(DAY, r.DataRozpoczecia, r.DataZakonczenia) AS LiczbaDni,
    r.CenaCalkowita,
    r.StatusRezerwacji,
    r.DataRezerwacji,
    s.NazwaStatusu AS StatusPokoju
FROM Rezerwacje r
INNER JOIN Klienci k ON r.KlientID = k.KlientID
INNER JOIN Pokoje p ON r.PokojeID = p.PokojeID
INNER JOIN StatusyPokoi s ON p.StatusID = s.StatusID;
GO

CREATE VIEW vw_DostepnePokoje
AS
SELECT 
    p.PokojeID,
    p.NumerPokoju,
    p.RodzajPokoju,
    p.IloscOsob,
    p.CenaZaDobe,
    p.Pietro,
    s.NazwaStatusu,
    p.Opis
FROM Pokoje p
INNER JOIN StatusyPokoi s ON p.StatusID = s.StatusID
WHERE s.CzyDostepnyDoRezerwacji = 1;
GO

INSERT INTO StatusyPokoi (NazwaStatusu, Opis, CzyDostepnyDoRezerwacji) VALUES
('Dostępny', 'Pokój czysty i gotowy do zameldowania', 1),
('Zajęty', 'Pokój aktualnie zajęty przez gości', 0),
('Serwis', 'Pokój w trakcie sprzątania', 0),
('Remont', 'Pokój w remoncie, niedostępny', 0),
('Rezerwacja', 'Pokój zarezerwowany, oczekuje na gości', 0);
GO

INSERT INTO Klienci (Imie, Nazwisko, Email, Telefon, Adres, CzyVIP) VALUES
('Jan', 'Kowalski', 'jan.kowalski@email.pl', '+48 601 234 567', 'ul. Piotrkowska 100, Łódź', 0),
('Anna', 'Nowak', 'anna.nowak@email.pl', '+48 602 345 678', 'ul. Marszałkowska 5, Warszawa', 1),
('Piotr', 'Wiśniewski', 'piotr.wisniewski@email.pl', '+48 603 456 789', 'ul. Długa 20, Kraków', 0),
('Maria', 'Wójcik', 'maria.wojcik@email.pl', '+48 604 567 890', 'ul. Szeroka 15, Gdańsk', 1),
('Tomasz', 'Kamiński', 'tomasz.kaminski@email.pl', '+48 605 678 901', 'ul. Piastowska 8, Poznań', 0),
('Katarzyna', 'Lewandowska', 'katarzyna.lewandowska@email.pl', '+48 606 789 012', 'ul. Kościuszki 12, Wrocław', 0),
('Michał', 'Zieliński', 'michal.zielinski@email.pl', '+48 607 890 123', 'ul. Armii Krajowej 45, Katowice', 1),
('Joanna', 'Szymańska', 'joanna.szymanska@email.pl', '+48 608 901 234', 'ul. 3 Maja 7, Lublin', 0);
GO

INSERT INTO Pokoje (NumerPokoju, RodzajPokoju, IloscOsob, CenaZaDobe, StatusID, Pietro, Opis) VALUES
('101', 'Jednoosobowy Standard', 1, 150.00, 1, 1, 'Przytulny pokój z łóżkiem pojedynczym, łazienka, WiFi'),
('102', 'Dwuosobowy Standard', 2, 220.00, 1, 1, 'Pokój z łóżkiem małżeńskim, łazienka, balkon'),
('103', 'Dwuosobowy Standard', 2, 220.00, 2, 1, 'Pokój z dwoma łóżkami pojedynczymi'),
('201', 'Jednoosobowy Komfort', 1, 190.00, 1, 2, 'Przestronny pokój z biurkiem, minibar'),
('202', 'Dwuosobowy Komfort', 2, 280.00, 1, 2, 'Duży pokój z aneksem wypoczynkowym'),
('203', 'Apartament', 4, 450.00, 1, 2, 'Apartament dwupokojowy z salonem i sypialnią'),
('301', 'Apartament Deluxe', 4, 550.00, 1, 3, 'Luksusowy apartament z widokiem na miasto'),
('302', 'Suite Prezydencki', 6, 850.00, 3, 3, 'Ekskluzywny apartament z jacuzzi'),
('303', 'Dwuosobowy Komfort', 2, 280.00, 1, 3, 'Pokój z king-size bed'),
('401', 'Jednoosobowy Standard', 1, 150.00, 4, 4, 'Pokój w remoncie - niedostępny');
GO

INSERT INTO UslugiDodatkowe (NazwaUslugi, OpisUslugi, CenaUslugi, CzyAktywna) VALUES
('Śniadanie', 'Śniadanie w formie bufetu w godzinach 7:00-11:00', 45.00, 1),
('Parking', 'Miejsce parkingowe w garażu podziemnym na dobę', 30.00, 1),
('Transfer z lotniska', 'Transport z/na lotnisko (jedna trasa)', 120.00, 1),
('SPA - masaż relaksacyjny', 'Masaż relaksacyjny całego ciała (60 min)', 180.00, 1),
('Kolacja', 'Kolacja 3-daniowa w hotelowej restauracji', 85.00, 1),
('Wynajem roweru', 'Wynajem roweru na cały dzień', 40.00, 1),
('Room service 24h', 'Dostęp do pokojowej obsługi kelnerskiej przez całą dobę', 50.00, 1),
('Late check-out', 'Możliwość wymeldowania do godziny 18:00', 100.00, 1);
GO

INSERT INTO Rezerwacje (KlientID, PokojeID, DataRozpoczecia, DataZakonczenia, CenaCalkowita, RabatProcentowy, StatusRezerwacji, Uwagi) VALUES
(1, 1, '2026-05-10', '2026-05-13', 450.00,    NULL,  'Potwierdzona', 'Prośba o pokój z widokiem na ogród'),
(2, 3, '2026-05-15', '2026-05-20', 1100.00,   NULL,  'Potwierdzona', 'Klient VIP - upgrade pokoju'),
(3, 5, '2026-06-01', '2026-06-05', 1120.00,   NULL,  'Potwierdzona', NULL),
(4, 6, '2026-06-10', '2026-06-17', 3150.00,   NULL,  'Potwierdzona', 'Rezerwacja dla rodziny z dziećmi'),
(5, 2, '2026-05-20', '2026-05-22', 440.00,    NULL,  'Potwierdzona', NULL),
(6, 4, '2026-07-01', '2026-07-08', 1330.00,   NULL,  'Potwierdzona', 'Delegacja służbowa'),
(7, 7, '2026-07-15', '2026-07-22', 3850.00,   NULL,  'Potwierdzona', 'Podróż poślubna'),
(1, 9, '2026-08-01', '2026-08-03', 560.00,    NULL,  'Potwierdzona', 'Drugi pobyt klienta'),
(6, 7, '2026-04-24', '2026-06-17', 13860.00,  10.00, 'Potwierdzona', NULL);
GO

-- Reguła biznesowa: rabat 10% dla pobytów powyżej 10 dni
-- Ustawia RabatProcentowy = 10.00 tam gdzie liczba dni > 10, reszta NULL
UPDATE Rezerwacje
SET RabatProcentowy = CASE
    WHEN DATEDIFF(DAY, DataRozpoczecia, DataZakonczenia) > 10 THEN 10.00
    ELSE NULL
END;
GO

INSERT INTO RezerwacjeUslugi (RezerwacjaID, UslugaID, Ilosc) VALUES
(1, 1, 3),
(1, 2, 3),
(2, 1, 5),
(2, 2, 5),
(2, 4, 2),
(2, 7, 1),
(4, 1, 7),
(4, 2, 7),
(4, 6, 2),
(7, 1, 7),
(7, 4, 2),
(7, 5, 7),
(7, 8, 1);
GO


SELECT * FROM vw_SzczegolyRezerwacji ORDER BY DataRozpoczecia;
GO


SELECT * FROM vw_DostepnePokoje ORDER BY CenaZaDobe;
GO

SELECT dbo.fn_SprawdzDostepnoscPokoju(1, '2026-05-11', '2026-05-14', NULL) AS CzyDostepny;
GO

SELECT dbo.fn_SprawdzDostepnoscPokoju(1, '2026-05-20', '2026-05-22', NULL) AS CzyDostepny;
GO


PRINT 'Baza danych SystemHotelowy została pomyślnie utworzona!';
PRINT 'Liczba tabel: 6';
PRINT 'Liczba triggerów: 2';
PRINT 'Liczba funkcji: 1';
PRINT 'Liczba procedur: 1';
PRINT 'Liczba widoków: 2';
GO
