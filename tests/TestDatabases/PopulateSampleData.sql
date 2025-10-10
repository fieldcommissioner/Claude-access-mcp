-- Populate Sample Data for Comprehensive.accdb
-- Sprint 3 - Comprehensive Test Database
-- Total Records: ~550
-- Created: 2025-10-10

-- ============================================
-- Categories (8 records)
-- ============================================
INSERT INTO Categories (CategoryName, Description) VALUES ('Beverages', 'Soft drinks, coffees, teas, beers, and ales');
INSERT INTO Categories (CategoryName, Description) VALUES ('Condiments', 'Sweet and savory sauces, relishes, spreads, and seasonings');
INSERT INTO Categories (CategoryName, Description) VALUES ('Confections', 'Desserts, candies, and sweet breads');
INSERT INTO Categories (CategoryName, Description) VALUES ('Dairy Products', 'Cheeses');
INSERT INTO Categories (CategoryName, Description) VALUES ('Grains/Cereals', 'Breads, crackers, pasta, and cereal');
INSERT INTO Categories (CategoryName, Description) VALUES ('Meat/Poultry', 'Prepared meats');
INSERT INTO Categories (CategoryName, Description) VALUES ('Produce', 'Dried fruit and bean curd');
INSERT INTO Categories (CategoryName, Description) VALUES ('Seafood', 'Seaweed and fish');

-- ============================================
-- Shippers (3 records)
-- ============================================
INSERT INTO Shippers (CompanyName, Phone) VALUES ('Federal Shipping', '(503) 555-9831');
INSERT INTO Shippers (CompanyName, Phone) VALUES ('United Package', '(503) 555-3199');
INSERT INTO Shippers (CompanyName, Phone) VALUES ('Speedy Express', '(503) 555-0100');

-- ============================================
-- Regions (4 records)
-- ============================================
INSERT INTO Regions (RegionID, RegionDescription) VALUES (1, 'Eastern');
INSERT INTO Regions (RegionID, RegionDescription) VALUES (2, 'Western');
INSERT INTO Regions (RegionID, RegionDescription) VALUES (3, 'Northern');
INSERT INTO Regions (RegionID, RegionDescription) VALUES (4, 'Southern');

-- ============================================
-- Territories (12 records - 3 per region)
-- ============================================
INSERT INTO Territories (TerritoryID, TerritoryDescription, RegionID) VALUES ('01581', 'Boston', 1);
INSERT INTO Territories (TerritoryID, TerritoryDescription, RegionID) VALUES ('01730', 'Bedford', 1);
INSERT INTO Territories (TerritoryID, TerritoryDescription, RegionID) VALUES ('01833', 'Georgetown', 1);
INSERT INTO Territories (TerritoryID, TerritoryDescription, RegionID) VALUES ('02116', 'Boston Metro', 1);
INSERT INTO Territories (TerritoryID, TerritoryDescription, RegionID) VALUES ('90012', 'Los Angeles', 2);
INSERT INTO Territories (TerritoryID, TerritoryDescription, RegionID) VALUES ('94025', 'Menlo Park', 2);
INSERT INTO Territories (TerritoryID, TerritoryDescription, RegionID) VALUES ('94102', 'San Francisco', 2);
INSERT INTO Territories (TerritoryID, TerritoryDescription, RegionID) VALUES ('98004', 'Bellevue', 3);
INSERT INTO Territories (TerritoryID, TerritoryDescription, RegionID) VALUES ('98052', 'Redmond', 3);
INSERT INTO Territories (TerritoryID, TerritoryDescription, RegionID) VALUES ('98104', 'Seattle', 3);
INSERT INTO Territories (TerritoryID, TerritoryDescription, RegionID) VALUES ('75234', 'Dallas', 4);
INSERT INTO Territories (TerritoryID, TerritoryDescription, RegionID) VALUES ('30346', 'Atlanta', 4);

-- ============================================
-- Employees (10 records with hierarchy)
-- ============================================
-- CEO (no manager)
INSERT INTO Employees (LastName, FirstName, Title, TitleOfCourtesy, BirthDate, HireDate, Address, City, Region, PostalCode, Country, HomePhone, Extension, Salary, IsActive, ReportsTo)
VALUES ('Fuller', 'Andrew', 'Chief Executive Officer', 'Dr.', #1952-02-19#, #1992-08-14#, '908 W. Capital Way', 'Tacoma', 'WA', '98401', 'USA', '(206) 555-9482', '3457', 120000, TRUE, NULL);

-- Managers (report to CEO - EmployeeID 1)
INSERT INTO Employees (LastName, FirstName, Title, TitleOfCourtesy, BirthDate, HireDate, Address, City, Region, PostalCode, Country, HomePhone, Extension, Salary, IsActive, ReportsTo)
VALUES ('Buchanan', 'Steven', 'Sales Manager', 'Mr.', #1955-03-04#, #1993-10-17#, '14 Garrett Hill', 'London', NULL, 'SW1 8JR', 'UK', '(71) 555-4848', '3453', 85000, TRUE, 1);

INSERT INTO Employees (LastName, FirstName, Title, TitleOfCourtesy, BirthDate, HireDate, Address, City, Region, PostalCode, Country, HomePhone, Extension, Salary, IsActive, ReportsTo)
VALUES ('Leverling', 'Janet', 'Operations Manager', 'Ms.', #1963-08-30#, #1992-04-01#, '722 Moss Bay Blvd.', 'Kirkland', 'WA', '98033', 'USA', '(206) 555-3412', '3355', 82000, TRUE, 1);

INSERT INTO Employees (LastName, FirstName, Title, TitleOfCourtesy, BirthDate, HireDate, Address, City, Region, PostalCode, Country, HomePhone, Extension, Salary, IsActive, ReportsTo)
VALUES ('Peacock', 'Margaret', 'HR Manager', 'Mrs.', #1937-09-19#, #1993-05-03#, '4110 Old Redmond Rd.', 'Redmond', 'WA', '98052', 'USA', '(206) 555-8122', '5176', 78000, TRUE, 1);

-- Sales Representatives (report to Sales Manager - EmployeeID 2)
INSERT INTO Employees (LastName, FirstName, Title, TitleOfCourtesy, BirthDate, HireDate, Address, City, Region, PostalCode, Country, HomePhone, Extension, Salary, IsActive, ReportsTo)
VALUES ('Davolio', 'Nancy', 'Sales Representative', 'Ms.', #1948-12-08#, #1992-05-01#, '507 - 20th Ave. E. Apt. 2A', 'Seattle', 'WA', '98122', 'USA', '(206) 555-9857', '5467', 52000, TRUE, 2);

INSERT INTO Employees (LastName, FirstName, Title, TitleOfCourtesy, BirthDate, HireDate, Address, City, Region, PostalCode, Country, HomePhone, Extension, Salary, IsActive, ReportsTo)
VALUES ('King', 'Robert', 'Sales Representative', 'Mr.', #1960-05-29#, #1994-01-02#, 'Edgeham Hollow Winchester Way', 'London', NULL, 'RG1 9SP', 'UK', '(71) 555-5598', '465', 54000, TRUE, 2);

INSERT INTO Employees (LastName, FirstName, Title, TitleOfCourtesy, BirthDate, HireDate, Address, City, Region, PostalCode, Country, HomePhone, Extension, Salary, IsActive, ReportsTo)
VALUES ('Callahan', 'Laura', 'Sales Representative', 'Ms.', #1958-01-09#, #1994-03-05#, '4726 - 11th Ave. N.E.', 'Seattle', 'WA', '98105', 'USA', '(206) 555-1189', '2344', 51000, TRUE, 2);

-- Other Employees
INSERT INTO Employees (LastName, FirstName, Title, TitleOfCourtesy, BirthDate, HireDate, Address, City, Region, PostalCode, Country, HomePhone, Extension, Salary, IsActive, ReportsTo)
VALUES ('Suyama', 'Michael', 'Operations Coordinator', 'Mr.', #1963-07-02#, #1993-10-17#, 'Coventry House Miner Rd.', 'London', NULL, 'EC2 7JR', 'UK', '(71) 555-7773', '428', 48000, TRUE, 3);

INSERT INTO Employees (LastName, FirstName, Title, TitleOfCourtesy, BirthDate, HireDate, Address, City, Region, PostalCode, Country, HomePhone, Extension, Salary, IsActive, ReportsTo)
VALUES ('Dodsworth', 'Anne', 'HR Coordinator', 'Ms.', #1966-01-27#, #1994-11-15#, '7 Houndstooth Rd.', 'London', NULL, 'WG2 7LT', 'UK', '(71) 555-4444', '452', 46000, TRUE, 4);

INSERT INTO Employees (LastName, FirstName, Title, TitleOfCourtesy, BirthDate, HireDate, Address, City, Region, PostalCode, Country, HomePhone, Extension, Salary, IsActive, ReportsTo)
VALUES ('West', 'Adam', 'IT Support', 'Mr.', #1970-09-01#, #1996-01-03#, 'Boston St.', 'Boston', 'MA', '02134', 'USA', '(617) 555-6363', '512', 42000, TRUE, 3);

-- ============================================
-- Employee Territories (20 records)
-- ============================================
INSERT INTO EmployeeTerritories (EmployeeID, TerritoryID) VALUES (5, '01581'); -- Nancy: Boston
INSERT INTO EmployeeTerritories (EmployeeID, TerritoryID) VALUES (5, '01730'); -- Nancy: Bedford
INSERT INTO EmployeeTerritories (EmployeeID, TerritoryID) VALUES (5, '02116'); -- Nancy: Boston Metro
INSERT INTO EmployeeTerritories (EmployeeID, TerritoryID) VALUES (6, '90012'); -- Robert: LA
INSERT INTO EmployeeTerritories (EmployeeID, TerritoryID) VALUES (6, '94025'); -- Robert: Menlo Park
INSERT INTO EmployeeTerritories (EmployeeID, TerritoryID) VALUES (6, '94102'); -- Robert: SF
INSERT INTO EmployeeTerritories (EmployeeID, TerritoryID) VALUES (7, '98004'); -- Laura: Bellevue
INSERT INTO EmployeeTerritories (EmployeeID, TerritoryID) VALUES (7, '98052'); -- Laura: Redmond
INSERT INTO EmployeeTerritories (EmployeeID, TerritoryID) VALUES (7, '98104'); -- Laura: Seattle
INSERT INTO EmployeeTerritories (EmployeeID, TerritoryID) VALUES (8, '01581'); -- Michael: Boston
INSERT INTO EmployeeTerritories (EmployeeID, TerritoryID) VALUES (8, '94102'); -- Michael: SF
INSERT INTO EmployeeTerritories (EmployeeID, TerritoryID) VALUES (9, '98052'); -- Anne: Redmond
INSERT INTO EmployeeTerritories (EmployeeID, TerritoryID) VALUES (9, '75234'); -- Anne: Dallas
INSERT INTO EmployeeTerritories (EmployeeID, TerritoryID) VALUES (10, '98052'); -- Adam: Redmond
INSERT INTO EmployeeTerritories (EmployeeID, TerritoryID) VALUES (2, '98104'); -- Steven: Seattle
INSERT INTO EmployeeTerritories (EmployeeID, TerritoryID) VALUES (2, '94102'); -- Steven: SF
INSERT INTO EmployeeTerritories (EmployeeID, TerritoryID) VALUES (3, '98052'); -- Janet: Redmond
INSERT INTO EmployeeTerritories (EmployeeID, TerritoryID) VALUES (3, '98004'); -- Janet: Bellevue
INSERT INTO EmployeeTerritories (EmployeeID, TerritoryID) VALUES (4, '98052'); -- Margaret: Redmond
INSERT INTO EmployeeTerritories (EmployeeID, TerritoryID) VALUES (1, '98104'); -- Andrew: Seattle

-- ============================================
-- Suppliers (15 records)
-- ============================================
INSERT INTO Suppliers (CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, HomePage, IsActive)
VALUES ('Exotic Liquids', 'Charlotte Cooper', 'Purchasing Manager', '49 Gilbert St.', 'London', NULL, 'EC1 4SD', 'UK', '(171) 555-2222', 'www.exoticliquids.com', TRUE);

INSERT INTO Suppliers (CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, HomePage, IsActive)
VALUES ('New Orleans Cajun Delights', 'Shelley Burke', 'Order Administrator', 'P.O. Box 78934', 'New Orleans', 'LA', '70117', 'USA', '(100) 555-4822', 'www.cajundelights.com', TRUE);

INSERT INTO Suppliers (CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, HomePage, IsActive)
VALUES ('Grandma Kelly''s Homestead', 'Regina Murphy', 'Sales Representative', '707 Oxford Rd.', 'Ann Arbor', 'MI', '48104', 'USA', '(313) 555-5735', 'www.grandmakellys.com', TRUE);

INSERT INTO Suppliers (CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, HomePage, IsActive)
VALUES ('Tokyo Traders', 'Yoshi Nagase', 'Marketing Manager', '9-8 Sekimai Musashino-shi', 'Tokyo', NULL, '100', 'Japan', '(03) 3555-5011', 'www.tokyotraders.jp', TRUE);

INSERT INTO Suppliers (CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, HomePage, IsActive)
VALUES ('Cooperativa de Quesos ''Las Cabras''', 'Antonio del Valle Saavedra', 'Export Administrator', 'Calle del Rosal 4', 'Oviedo', 'Asturias', '33007', 'Spain', '(98) 598 76 54', 'www.lascabras.es', TRUE);

INSERT INTO Suppliers (CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, HomePage, IsActive)
VALUES ('Mayumi''s', 'Mayumi Ohno', 'Marketing Representative', '92 Setsuko Chuo-ku', 'Osaka', NULL, '545', 'Japan', '(06) 431-7877', 'www.mayumis.jp', TRUE);

INSERT INTO Suppliers (CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, HomePage, IsActive)
VALUES ('Pavlova, Ltd.', 'Ian Devling', 'Marketing Manager', '74 Rose St. Moonie Ponds', 'Melbourne', 'Victoria', '3058', 'Australia', '(03) 444-2343', 'www.pavlova.com.au', TRUE);

INSERT INTO Suppliers (CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, HomePage, IsActive)
VALUES ('Specialty Biscuits, Ltd.', 'Peter Wilson', 'Sales Representative', '29 King''s Way', 'Manchester', NULL, 'M14 GSD', 'UK', '(161) 555-4448', 'www.specialtybiscuits.co.uk', TRUE);

INSERT INTO Suppliers (CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, HomePage, IsActive)
VALUES ('PB Knäckebröd AB', 'Lars Peterson', 'Sales Agent', 'Kaloadagatan 13', 'Göteborg', NULL, 'S-345 67', 'Sweden', '031-987 65 43', 'www.pb-knackebrod.se', TRUE);

INSERT INTO Suppliers (CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, HomePage, IsActive)
VALUES ('Refrescos Americanas LTDA', 'Carlos Diaz', 'Marketing Manager', 'Av. das Americanas 12.890', 'Sao Paulo', NULL, '5442', 'Brazil', '(11) 555 4640', 'www.refrescos.com.br', TRUE);

INSERT INTO Suppliers (CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, HomePage, IsActive)
VALUES ('Heli Süßwaren GmbH & Co. KG', 'Petra Winkler', 'Sales Manager', 'Tiergartenstraße 5', 'Berlin', NULL, '10785', 'Germany', '(010) 9984510', 'www.helisuess.de', TRUE);

INSERT INTO Suppliers (CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, HomePage, IsActive)
VALUES ('Plutzer Lebensmittelgroßmärkte AG', 'Martin Bein', 'International Marketing Mgr.', 'Bogenallee 51', 'Frankfurt', NULL, '60439', 'Germany', '(069) 992755', 'www.plutzer.de', TRUE);

INSERT INTO Suppliers (CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, HomePage, IsActive)
VALUES ('Nord-Ost-Fisch Handelsgesellschaft mbH', 'Sven Petersen', 'Coordinator Foreign Markets', 'Frahmredder 112a', 'Cuxhaven', NULL, '27478', 'Germany', '(04721) 8713', 'www.nordostfisch.de', TRUE);

INSERT INTO Suppliers (CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, HomePage, IsActive)
VALUES ('Formaggi Fortini s.r.l.', 'Elio Rossi', 'Sales Representative', 'Viale Dante, 75', 'Ravenna', NULL, '48100', 'Italy', '(0544) 60323', 'www.formaggi-fortini.it', TRUE);

INSERT INTO Suppliers (CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, HomePage, IsActive)
VALUES ('Norske Meierier', 'Beate Vileid', 'Marketing Manager', 'Hatlevegen 5', 'Sandvika', NULL, '1320', 'Norway', '(0)2-953010', 'www.norskemeier.no', TRUE);

-- ============================================
-- Customers (25 records)
-- ============================================
INSERT INTO Customers (CustomerCode, CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, Email, CreditLimit, IsActive, CreatedBy)
VALUES ('AL001', 'Alfreds Futterkiste', 'Maria Anders', 'Sales Representative', 'Obere Str. 57', 'Berlin', NULL, '12209', 'Germany', '030-0074321', 'maria@alfreds.de', 10000, TRUE, 'SYSTEM');

INSERT INTO Customers (CustomerCode, CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, Email, CreditLimit, IsActive, CreatedBy)
VALUES ('AN002', 'Ana Trujillo Emparedados', 'Ana Trujillo', 'Owner', 'Avda. de la Constitución 2222', 'México D.F.', NULL, '05021', 'Mexico', '(5) 555-4729', 'ana@emparedados.mx', 8000, TRUE, 'SYSTEM');

INSERT INTO Customers (CustomerCode, CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, Email, CreditLimit, IsActive, CreatedBy)
VALUES ('AN003', 'Antonio Moreno Taquería', 'Antonio Moreno', 'Owner', 'Mataderos 2312', 'México D.F.', NULL, '05023', 'Mexico', '(5) 555-3932', 'antonio@taqueria.mx', 7500, TRUE, 'SYSTEM');

INSERT INTO Customers (CustomerCode, CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, Email, CreditLimit, IsActive, CreatedBy)
VALUES ('AR004', 'Around the Horn', 'Thomas Hardy', 'Sales Representative', '120 Hanover Sq.', 'London', NULL, 'WA1 1DP', 'UK', '(171) 555-7788', 'thomas@aroundthehorn.co.uk', 12000, TRUE, 'SYSTEM');

INSERT INTO Customers (CustomerCode, CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, Email, CreditLimit, IsActive, CreatedBy)
VALUES ('BE005', 'Berglunds snabbköp', 'Christina Berglund', 'Order Administrator', 'Berguvsvägen 8', 'Luleå', NULL, 'S-958 22', 'Sweden', '0921-12 34 65', 'christina@berglunds.se', 9000, TRUE, 'SYSTEM');

INSERT INTO Customers (CustomerCode, CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, Email, CreditLimit, IsActive, CreatedBy)
VALUES ('BL006', 'Blauer See Delikatessen', 'Hanna Moos', 'Sales Representative', 'Forsterstr. 57', 'Mannheim', NULL, '68306', 'Germany', '0621-08460', 'hanna@blauersee.de', 8500, TRUE, 'SYSTEM');

INSERT INTO Customers (CustomerCode, CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, Email, CreditLimit, IsActive, CreatedBy)
VALUES ('BO007', 'Blondel père et fils', 'Frédérique Citeaux', 'Marketing Manager', '24, place Kléber', 'Strasbourg', NULL, '67000', 'France', '88.60.15.31', 'frederique@blondel.fr', 11000, TRUE, 'SYSTEM');

INSERT INTO Customers (CustomerCode, CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, Email, CreditLimit, IsActive, CreatedBy)
VALUES ('BO008', 'Bólido Comidas preparadas', 'Martín Sommer', 'Owner', 'C/ Araquil, 67', 'Madrid', NULL, '28023', 'Spain', '(91) 555 22 82', 'martin@bolido.es', 7000, TRUE, 'SYSTEM');

INSERT INTO Customers (CustomerCode, CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, Email, CreditLimit, IsActive, CreatedBy)
VALUES ('BO009', 'Bon app', 'Laurence Lebihan', 'Owner', '12, rue des Bouchers', 'Marseille', NULL, '13008', 'France', '91.24.45.40', 'laurence@bonapp.fr', 9500, TRUE, 'SYSTEM');

INSERT INTO Customers (CustomerCode, CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, Email, CreditLimit, IsActive, CreatedBy)
VALUES ('BO010', 'Bottom-Dollar Markets', 'Elizabeth Lincoln', 'Accounting Manager', '23 Tsawassen Blvd.', 'Tsawassen', 'BC', 'T2F 8M4', 'Canada', '(604) 555-4729', 'elizabeth@bottomdollar.ca', 13000, TRUE, 'SYSTEM');

INSERT INTO Customers (CustomerCode, CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, Email, CreditLimit, IsActive, CreatedBy)
VALUES ('BR011', 'B''s Beverages', 'Victoria Ashworth', 'Sales Representative', 'Fauntleroy Circus', 'London', NULL, 'EC2 5NT', 'UK', '(171) 555-1212', 'victoria@bsbeverages.co.uk', 10500, TRUE, 'SYSTEM');

INSERT INTO Customers (CustomerCode, CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, Email, CreditLimit, IsActive, CreatedBy)
VALUES ('CA012', 'Cactus Comidas para llevar', 'Patricio Simpson', 'Sales Agent', 'Cerrito 333', 'Buenos Aires', NULL, '1010', 'Argentina', '(1) 135-5555', 'patricio@cactus.com.ar', 6500, TRUE, 'SYSTEM');

INSERT INTO Customers (CustomerCode, CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, Email, CreditLimit, IsActive, CreatedBy)
VALUES ('CE013', 'Centro comercial Moctezuma', 'Francisco Chang', 'Marketing Manager', 'Sierras de Granada 9993', 'México D.F.', NULL, '05022', 'Mexico', '(5) 555-3392', 'francisco@moctezuma.mx', 8000, TRUE, 'SYSTEM');

INSERT INTO Customers (CustomerCode, CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, Email, CreditLimit, IsActive, CreatedBy)
VALUES ('CH014', 'Chop-suey Chinese', 'Yang Wang', 'Owner', 'Hauptstr. 29', 'Bern', NULL, '3012', 'Switzerland', '0452-076545', 'yang@chopsuey.ch', 7500, TRUE, 'SYSTEM');

INSERT INTO Customers (CustomerCode, CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, Email, CreditLimit, IsActive, CreatedBy)
VALUES ('CO015', 'Comércio Mineiro', 'Pedro Afonso', 'Sales Associate', 'Av. dos Lusíadas, 23', 'Sao Paulo', 'SP', '05432-043', 'Brazil', '(11) 555-7647', 'pedro@mineiro.com.br', 9000, TRUE, 'SYSTEM');

INSERT INTO Customers (CustomerCode, CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, Email, CreditLimit, IsActive, CreatedBy)
VALUES ('CO016', 'Consolidated Holdings', 'Elizabeth Brown', 'Sales Representative', 'Berkeley Gardens 12 Brewery', 'London', NULL, 'WX1 6LT', 'UK', '(171) 555-2282', 'elizabeth@consolidated.co.uk', 14000, TRUE, 'SYSTEM');

INSERT INTO Customers (CustomerCode, CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, Email, CreditLimit, IsActive, CreatedBy)
VALUES ('DR017', 'Drachenblut Delikatessen', 'Sven Ottlieb', 'Order Administrator', 'Walserweg 21', 'Aachen', NULL, '52066', 'Germany', '0241-039123', 'sven@drachenblut.de', 8500, TRUE, 'SYSTEM');

INSERT INTO Customers (CustomerCode, CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, Email, CreditLimit, IsActive, CreatedBy)
VALUES ('DU018', 'Du monde entier', 'Janine Labrune', 'Owner', '67, rue des Cinquante Otages', 'Nantes', NULL, '44000', 'France', '40.67.88.88', 'janine@dumonde.fr', 10000, TRUE, 'SYSTEM');

INSERT INTO Customers (CustomerCode, CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, Email, CreditLimit, IsActive, CreatedBy)
VALUES ('EA019', 'Eastern Connection', 'Ann Devon', 'Sales Agent', '35 King George', 'London', NULL, 'WX3 6FW', 'UK', '(171) 555-0297', 'ann@eastern.co.uk', 11500, TRUE, 'SYSTEM');

INSERT INTO Customers (CustomerCode, CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, Email, CreditLimit, IsActive, CreatedBy)
VALUES ('ER020', 'Ernst Handel', 'Roland Mendel', 'Sales Manager', 'Kirchgasse 6', 'Graz', NULL, '8010', 'Austria', '7675-3425', 'roland@ernsthandel.at', 12500, TRUE, 'SYSTEM');

INSERT INTO Customers (CustomerCode, CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, Email, CreditLimit, IsActive, CreatedBy)
VALUES ('FA021', 'Familia Arquibaldo', 'Aria Cruz', 'Marketing Assistant', 'Rua Orós, 92', 'Sao Paulo', 'SP', '05442-030', 'Brazil', '(11) 555-9857', 'aria@arquibaldo.com.br', 7000, TRUE, 'SYSTEM');

INSERT INTO Customers (CustomerCode, CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, Email, CreditLimit, IsActive, CreatedBy)
VALUES ('FI022', 'FISSA Fabrica Inter. Salchichas', 'Diego Roel', 'Accounting Manager', 'C/ Moralzarzal, 86', 'Madrid', NULL, '28034', 'Spain', '(91) 555 94 44', 'diego@fissa.es', 8500, TRUE, 'SYSTEM');

INSERT INTO Customers (CustomerCode, CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, Email, CreditLimit, IsActive, CreatedBy)
VALUES ('FO023', 'Folies gourmandes', 'Martine Rancé', 'Assistant Sales Agent', '184, chaussée de Tournai', 'Lille', NULL, '59000', 'France', '20.16.10.16', 'martine@folies.fr', 9500, TRUE, 'SYSTEM');

INSERT INTO Customers (CustomerCode, CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, Email, CreditLimit, IsActive, CreatedBy)
VALUES ('FO024', 'Folk och fä HB', 'Maria Larsson', 'Owner', 'Åkergatan 24', 'Bräcke', NULL, 'S-844 67', 'Sweden', '0695-34 67 21', 'maria@folkochfa.se', 6000, TRUE, 'SYSTEM');

INSERT INTO Customers (CustomerCode, CompanyName, ContactName, ContactTitle, Address, City, Region, PostalCode, Country, Phone, Email, CreditLimit, IsActive, CreatedBy)
VALUES ('FR025', 'Frankenversand', 'Peter Franken', 'Marketing Manager', 'Berliner Platz 43', 'München', NULL, '80805', 'Germany', '089-0877310', 'peter@frankenversand.de', 13500, TRUE, 'SYSTEM');

-- Products data continues on next edit...
