# Documentație Inițială — Proiect SolarRoof

**Echipa:** SunChasers (2 membri: Student 1, Student 2)  
**Tip arhitectură:** Web 3-Tier (Angular + ASP.NET Core 10 Web API + PostgreSQL/PostGIS)  

---

## 1. Structurarea datelor

Aplicația utilizează o structură hibridă de stocare a datelor: **fișiere geospațiale în format GeoJSON** stocate pe disc (pentru straturile cartografice de referință) și o **bază de date relațională cu extensie spațială (PostgreSQL 16 + PostGIS 3.4)** pentru conturile utilizatorilor, simulările fotovoltaice, instalațiile raportate și parametrii de calcul.

### 1.1. Fișiere stocate pe disc (`frontend/public/assets/gis/`)

*   **`cladiri_s6.geojson` (Tip: `FeatureCollection` de obiecte `Polygon` / `MultiPolygon`):**
    *   *Motivul alegerii:* Formatul standard GeoJSON (RFC 7946, sistem de coordonate WGS 84 / `EPSG:4326`) este încărcat direct de ArcGIS Maps SDK for JavaScript prin `GeoJSONLayer`, eliminând dependența de publicarea unui *Feature Service* în ArcGIS Online. Aria este delimitată la Sectorul 6 al Municipiului București (dimensiune $< 6\text{ MB}$) pentru a asigura randarea rapidă în browser.
    *   *Structură și conținut:* Extras din OpenStreetMap prin *Overpass Turbo* și curățat topologic în QGIS. Fiecare element `Feature` conține geometria amprentei clădirii și atributele:
        *   `osm_id` (string) — identificatorul unic al clădirii;
        *   `name` (string, nullable) — denumirea clădirii;
        *   `building` (string) — destinația construcției (`apartments`, `house`, `commercial`, `university`, `industrial`);
        *   `building:levels` (integer) — numărul de etaje, utilizat pentru calculul înălțimii de extrudare 3D;
        *   `sector_id` (integer) — codul sectorului administrativ (`6`).
*   **`sectoare_bucuresti.geojson` (Tip: `FeatureCollection` de obiecte `Polygon`):**
    *   *Structură și conținut:* Limitele administrative ale celor 6 sectoare ale Municipiului București (`EPSG:4326`), preluate din seturile de date deschise (`data.gov.ro` / OSM). Conține atributele: `sector_id` (integer, `1`–`6`), `nume_sector` (string), `suprafata_kmp` (float) și `iradianta_medie` (float, $\text{kWh/m}^2/\text{an}$).

### 1.2. Baza de date relațională (PostgreSQL 16 + PostGIS 3.4)

Toate coloanele geometrice sunt stocate în sistemul de coordonate **WGS 84 (`SRID 4326`)** și indexate spațial (`GIST`). Baza de date este organizată în 4 tabele normalizate:

1.  **`Users` (Conturile utilizatorilor și rolurile):**
    *   `Id` (SERIAL, **PK**) — identificator unic;
    *   `Email` (VARCHAR(150), **UNIQUE**, NOT NULL) — adresa de email pentru autentificare;
    *   `PasswordHash` (VARCHAR(255), NOT NULL) — parola criptată cu BCrypt;
    *   `FullName` (VARCHAR(100), NOT NULL) — numele complet al utilizatorului;
    *   `Role` (VARCHAR(20), NOT NULL) — rolul în aplicație (`'User'` sau `'Admin'`);
    *   `CreatedAt` (TIMESTAMPTZ, NOT NULL) — data înregistrării.
2.  **`RoofSimulations` (Simulările fotovoltaice realizate pe acoperișuri):**
    *   `Id` (SERIAL, **PK**) — identificator unic simulare;
    *   `UserId` (INT, **FK** $\rightarrow$ `Users.Id`, NOT NULL) — utilizatorul care a creat simularea;
    *   `SectorId` (INT, NOT NULL) — sectorul în care se află poligonul (`1`–`6`);
    *   `BuildingLabel` (VARCHAR(120)) — eticheta atribuită acoperișului de către utilizator;
    *   `RoofPolygon` (`geometry(Polygon, 4326)`, NOT NULL) — conturul suprafeței utile desenat pe hartă;
    *   `UsableAreaSqm` (DOUBLE PRECISION, NOT NULL) — suprafața utilă calculată geodezic ($\text{m}^2$);
    *   `Orientation` (VARCHAR(5), NOT NULL) — orientarea cardinală (`'S'`, `'SE'`, `'SV'`, `'E'`, `'V'`, `'N'`);
    *   `TiltDegrees` (INT, NOT NULL) — unghiul de înclinare al panourilor (grade);
    *   `InstalledPowerKwp` (DOUBLE PRECISION, NOT NULL) — puterea instalată estimată ($\text{kWp}$);
    *   `AnnualProductionKwh` (DOUBLE PRECISION, NOT NULL) — producția anuală de energie ($\text{kWh/an}$);
    *   `EstimatedCostRon` (DOUBLE PRECISION, NOT NULL) — costul estimat al investiției (RON);
    *   `PaybackYears` (DOUBLE PRECISION, NOT NULL) — durata estimată de amortizare (ani);
    *   `Co2SavedKg` (DOUBLE PRECISION, NOT NULL) — emisiile de $\text{CO}_2$ evitate anual ($\text{kg/an}$);
    *   `CreatedAt` (TIMESTAMPTZ, NOT NULL) — data salvării simulării.
3.  **`ProsumerInstallations` (Instalații fotovoltaice existente raportate pe hartă):**
    *   `Id` (SERIAL, **PK**) — identificator unic instalație;
    *   `SubmittedByUserId` (INT, **FK** $\rightarrow$ `Users.Id`, NOT NULL) — utilizatorul care a raportat instalația;
    *   `ReviewedByAdminId` (INT, **FK** nullable $\rightarrow$ `Users.Id`) — administratorul care a validat/respins raportarea;
    *   `Location` (`geometry(Point, 4326)`, NOT NULL) — coordonatele instalației;
    *   `CapacityKwp` (DOUBLE PRECISION, NOT NULL) — puterea instalată declarată ($\text{kWp}$);
    *   `InstallationYear` (INT, NOT NULL) — anul instalării;
    *   `Status` (VARCHAR(20), NOT NULL) — starea moderării (`'Pending'`, `'Approved'`, `'Rejected'`);
    *   `CreatedAt` (TIMESTAMPTZ, NOT NULL) — data raportării.
4.  **`SystemParameters` (Parametrii tehnico-economici globali):**
    *   `Id` (SERIAL, **PK**) — identificator configurație;
    *   `UpdatedByAdminId` (INT, **FK** $\rightarrow$ `Users.Id`, NOT NULL) — administratorul care a efectuat ultima modificare;
    *   `SolarIrradianceKwhM2` (DOUBLE PRECISION, NOT NULL) — iradianța solară medie anuală ($\text{kWh/m}^2/\text{an}$);
    *   `ElectricityPriceRon` (DOUBLE PRECISION, NOT NULL) — prețul de referință al energiei ($\text{RON/kWh}$);
    *   `CostPerKwpRon` (DOUBLE PRECISION, NOT NULL) — costul mediu de instalare ($\text{RON/kWp}$);
    *   `PerformanceRatio` (DOUBLE PRECISION, NOT NULL) — randamentul global al sistemului;
    *   `UpdatedAt` (TIMESTAMPTZ, NOT NULL) — data actualizării.

### 1.3. Diagrama bazei de date (`database_er.puml`)

```plantuml
@startuml
title Diagrama Entitate-Relație (PostgreSQL 16 + PostGIS) - SolarRoof

hide circle
skinparam linetype ortho

entity "Users" as users {
  *Id : SERIAL <<PK>>
  --
  *Email : VARCHAR(150) <<UNIQUE>>
  *PasswordHash : VARCHAR(255)
  *FullName : VARCHAR(100)
  *Role : VARCHAR(20)
  *CreatedAt : TIMESTAMPTZ
}

entity "RoofSimulations" as simulations {
  *Id : SERIAL <<PK>>
  --
  *UserId : INT <<FK>>
  *SectorId : INT
  BuildingLabel : VARCHAR(120)
  *RoofPolygon : geometry(Polygon, 4326)
  *UsableAreaSqm : DOUBLE
  *Orientation : VARCHAR(5)
  *TiltDegrees : INT
  *InstalledPowerKwp : DOUBLE
  *AnnualProductionKwh : DOUBLE
  *EstimatedCostRon : DOUBLE
  *PaybackYears : DOUBLE
  *Co2SavedKg : DOUBLE
  *CreatedAt : TIMESTAMPTZ
}

entity "ProsumerInstallations" as prosumers {
  *Id : SERIAL <<PK>>
  --
  *SubmittedByUserId : INT <<FK>>
  ReviewedByAdminId : INT <<FK>>
  *Location : geometry(Point, 4326)
  *CapacityKwp : DOUBLE
  *InstallationYear : INT
  *Status : VARCHAR(20)
  *CreatedAt : TIMESTAMPTZ
}

entity "SystemParameters" as params {
  *Id : SERIAL <<PK>>
  --
  *UpdatedByAdminId : INT <<FK>>
  *SolarIrradianceKwhM2 : DOUBLE
  *ElectricityPriceRon : DOUBLE
  *CostPerKwpRon : DOUBLE
  *PerformanceRatio : DOUBLE
  *UpdatedAt : TIMESTAMPTZ
}

users ||--o{ simulations : "creează (User)"
users ||--o{ prosumers : "raportează (User)"
users |o--o{ prosumers : "validează (Admin)"
users ||--o{ params : "actualizează (Admin)"

@enduml
```

---

## 2. Arhitectura generală a aplicației

Aplicația este structurată pe 3 niveluri (**Web 3-Tier**):
*   **Nivelul de prezentare (Frontend Angular SPA):** Randează harta 2D (`MapView`) și scena 3D extrudată (`SceneView`) folosind **ArcGIS Maps SDK for JavaScript (`@arcgis/core`)**, încarcă fișierele statice `.geojson`, permite desenarea contururilor de acoperiș prin widget-ul `Sketch`, afișează dashboard-ul statistic (**Chart.js**) și comunică cu backend-ul prin `HttpClient` securizat cu JWT.
*   **Nivelul de logică și servicii (Backend ASP.NET Core 10 Web API):** Expune endpoint-urile REST pentru autentificare, simulări, prosumatori și administrare. Calculele spațiale și financiare sunt executate în `SolarCalculationService` cu **NetTopologySuite**, iar datele geografice sunt exportate către frontend în format GeoJSON prin `NetTopologySuite.IO.GeoJSON`.
*   **Nivelul de date și servicii externe:** Baza de date **PostgreSQL 16 + PostGIS 3.4** (rulată în **Docker Compose**) execută interogările geospațiale (`ST_IsValid`, `ST_Intersects`, `ST_Area`, `ST_DWithin`), fișierele `.geojson` furnizează straturile de referință, iar **ArcGIS Online** asigură hărțile de bază (*basemaps*) și geocodarea adreselor.

### 2.1. Diagrama de arhitectură (`architecture.puml`)

```plantuml
@startuml
title Arhitectura generală a aplicației GIS (Web 3-Tier) - SolarRoof

left to right direction
skinparam componentStyle rectangle

actor "Vizitator /\nProprietar (User)" as User
actor "Auditor Energetic\n(Admin)" as Admin

package "Nivel 1: Frontend Web (Angular 18+ TypeScript SPA)" {
  component "Componente UI & Formulare\n(Auth, Simulare, Admin)" as UI
  component "Dashboard Statistici\n(Chart.js / ng2-charts)" as Dashboard
  component "Motor Hartă 2D & 3D\n(ArcGIS MapView & SceneView)" as ArcGISView
  component "Widget-uri GIS\n(Sketch, Search, Locate, LayerList)" as Widgets
  component "Angular Services & JWT Interceptor\n(HttpClient)" as HttpSvc
}

package "Nivel 2: Backend API (ASP.NET Core 10 Web API - C#)" {
  component "AuthController\n(JWT Bearer + BCrypt)" as AuthCtrl
  component "SimulationsController &\nProsumersController" as CoreCtrl
  component "AdminController\n(Moderare & Parametri)" as AdminCtrl
  component "SolarCalculationService\n(NetTopologySuite + Formule ROI)" as CalcSvc
  component "GeoJSON Serializer\n(NetTopologySuite.IO.GeoJSON)" as GeoSerializer
  component "EF Core 10 DbContext\n(Npgsql + NetTopologySuite)" as EFCore
}

cloud "Servicii Cloud ArcGIS Online" {
  component "Basemaps Vectoriale &\nServiciu Geocoding" as ArcGISCloud
}

package "Nivel 3: Stocare Date & Infrastructură (Docker)" {
  database "PostgreSQL 16 + PostGIS 3.4\n(Users, Simulations, Prosumers)" as PostGIS
  folder "Fișiere Statice GeoJSON\n(cladiri_s6, sectoare_bucuresti)" as GeoFiles
}

User --> UI
Admin --> UI

UI --> ArcGISView
UI --> Dashboard
ArcGISView --> Widgets
UI --> HttpSvc

ArcGISView --> ArcGISCloud : randare basemap & geocodare
ArcGISView --> GeoFiles : încărcare GeoJSONLayer (2D/3D)

HttpSvc --> AuthCtrl : POST /api/auth/login, /register
HttpSvc --> CoreCtrl : GET/POST /api/simulations, /prosumers
HttpSvc --> AdminCtrl : PATCH /api/admin/prosumers, /params

CoreCtrl --> CalcSvc : calcul suprafață, kWp, ROI
CoreCtrl --> GeoSerializer : export FeatureCollection GeoJSON
CoreCtrl --> EFCore : salvare / interogare simulări
AdminCtrl --> EFCore : actualizare status & parametri
AuthCtrl --> EFCore : validare credențiale și roluri

EFCore --> PostGIS : SQL + Funcții PostGIS\n(ST_Intersects, ST_Area, ST_DWithin)

@enduml
```

---

## 3. Diagrama cazurilor de utilizare

Sistemul definește trei roluri cu drepturi ierarhice:
*   **Vizitator (neautentificat):** Vizualizează harta 2D/3D, caută adrese, consultă detalii prin `PopupTemplate`, vizualizează dashboard-ul comparativ pe sectoare și își poate crea un cont.
*   **Proprietar / Prosumator (`User`):** Moștenește acțiunile vizitatorului și poate delimita acoperișuri pe hartă (`Sketch`) pentru a rula simulări fotovoltaice, își gestionează istoricul simulărilor și poate raporta instalații fotovoltaice existente.
*   **Auditor Energetic (`Admin`):** Moștenește acțiunile utilizatorului standard și poate aproba/respinge raportările de prosumatori, respectiv poate actualiza parametrii tehnico-economici globali.

### 3.1. Diagrama Use Case (`use_case.puml`)

```plantuml
@startuml
title Diagrama Cazurilor de Utilizare - SolarRoof

left to right direction
skinparam packageStyle rectangle

actor "Vizitator\n(Neautentificat)" as Guest
actor "Proprietar / Prosumator\n(User)" as User
actor "Auditor Energetic\n(Admin)" as Admin

Guest <|-- User
User <|-- Admin

rectangle "Aplicația Web GIS SolarRoof" {
  usecase "Vizualizare hartă 2D și scenă 3D extrudată" as UC1
  usecase "Căutare adresă (Search) și localizare GPS (Locate)" as UC2
  usecase "Consultare detalii clădire și prosumatori (Popup)" as UC3
  usecase "Vizualizare Dashboard comparativ pe sectoare" as UC4
  usecase "Înregistrare și Autentificare (JWT Login)" as UC5
  usecase "Delimitare acoperiș pe hartă (Sketch) și simulare ROI" as UC6
  usecase "Gestionare istoric simulări proprii" as UC7
  usecase "Raportare instalație fotovoltaică existentă" as UC8
  usecase "Moderare raportări prosumatori (Aprobare / Respingere)" as UC9
  usecase "Configurare parametri tehnico-economici globali" as UC10
}

Guest --> UC1
Guest --> UC2
Guest --> UC3
Guest --> UC4
Guest --> UC5

User --> UC6
User --> UC7
User --> UC8

Admin --> UC9
Admin --> UC10

@enduml
```

---

## 4. Diagrama de activități (UML)

### 4.1. Funcționalitatea modelată și descrierea scenariului
*   **Funcționalitate modelată:** *Delimitarea acoperișului și simularea potențialului fotovoltaic* (`UC6`).
*   **Descrierea scenariului:**
    Utilizatorul autentificat activează instrumentul ArcGIS `Sketch` și desenează poligonul zonei utile de pe acoperiș. Aplicația Angular verifică local dacă poligonul are cel puțin 3 vârfuri și nu se auto-intersectează; dacă conturul este invalid, utilizatorul primește o avertizare și redesenează poligonul. După selectarea orientării și a unghiului de înclinare, frontend-ul trimite cererea către backend-ul `.NET 10` cu header-ul JWT.
    Backend-ul verifică validitatea token-ului JWT (returnând `HTTP 401` în caz de sesiune expirată), deserializează geometria prin `NetTopologySuite` și execută validările spațiale în **PostGIS** (`ST_IsValid`, `ST_Intersects` cu aria monitorizată și `ST_Area` între $15\text{ m}^2$ și $10.000\text{ m}^2$). Dacă poligonul este în afara zonei sau are o suprafață invalidă, serverul returnează `HTTP 400 Bad Request` și afișează eroarea în interfață. Dacă validarea reușește, sistemul determină prosumatorii aprobați pe o rază de $500\text{ m}$ (`ST_DWithin`), calculează puterea instalată, producția anuală, amortizarea și emisiile $\text{CO}_2$ evitate, salvează simularea în `RoofSimulations` și afișează poligonul în scena 3D alături de raportul tehnico-economic.

### 4.2. Diagrama de activități (`activity_simulation.puml`)

```plantuml
@startuml
title Diagrama de activități - Simulare potențial fotovoltaic acoperiș (UC6)

|Utilizator (User)|
start
:Accesează modulul "Simulare Acoperiș Nou";
:Activează instrumentul de desenare (ArcGIS Sketch);

repeat
  :Desenează poligonul suprafeței utile pe hartă;
  |Frontend (Angular + ArcGIS SDK)|
  :Extrage geometria Polygon în format GeoJSON (EPSG:4326);
  if (Poligonul are minim 3 vârfuri și nu se auto-intersectează?) then (Nu)
    :Afișează avertizare "Contur geometric invalid. Redesenati poligonul.";
  endif
repeat while (Contur geometric valid în client?) is (Nu)
-> Da;

|Utilizator (User)|
:Selectează orientarea (S, SE, SV, E, V) și unghiul de înclinare;
:Apasă butonul "Calculează și Salvează Simularea";

|Frontend (Angular + ArcGIS SDK)|
:Trimite cerere POST /api/simulations (GeoJSON + parametri + JWT);

|Backend (.NET 10 + PostGIS)|
:Validează token-ul JWT și rolul utilizatorului;
if (Token JWT valid?) then (Nu)
  :Returnează HTTP 401 Unauthorized;
  |Frontend (Angular + ArcGIS SDK)|
  :Redirecționează utilizatorul către pagina de Login;
  stop
else (Da)
  :Deserializare GeoJSON prin NetTopologySuite;
  :Execută validare PostGIS (ST_IsValid, ST_Intersects, ST_Area);
  if (Aria este între 15 mp și 10.000 mp și se află în zona monitorizată?) then (Nu)
    :Returnează HTTP 400 Bad Request ("Suprafață invalidă sau în afara zonei");
    |Frontend (Angular + ArcGIS SDK)|
    :Afișează mesajul de eroare în formular;
    stop
  else (Da)
    :Calculează numărul de prosumatori la < 500m (ST_DWithin);
    :Calculează puterea (kWp), producția (kWh/an), costul, ROI și CO2;
    :Salvează înregistrarea în tabela RoofSimulations;
    :Returnează HTTP 201 Created cu rezultatele și GeoJSON-ul stilizat;
  endif
endif

|Frontend (Angular + ArcGIS SDK)|
:Adaugă poligonul în stratul 3D (SceneView) colorat după randament;
:Afișează panoul cu indicatorii tehnico-economici și vecinii prosumatori;
stop

@enduml
```

---

## 5. Tehnologii

### 5.1. Tehnologii generale
*   **Frontend:** **Angular 18+** (TypeScript), HTML5, SCSS, Angular Material / Tailwind CSS și **Chart.js (`ng2-charts`)**.
*   **Platformă și SDK GIS:** **ArcGIS Maps SDK for JavaScript (`@arcgis/core` v4.30+)**, serviciile **ArcGIS Online** (basemaps și geocoding) și **QGIS** + **Overpass Turbo** (pentru extragerea și preprocesarea datelor OpenStreetMap).
*   **Backend:** **ASP.NET Core 10 Web API (C#, .NET 10 LTS)** cu documentație **Swagger / OpenAPI (`Swashbuckle.AspNetCore`)**.
*   **Bază de date și ORM:** **PostgreSQL 16** cu extensia **PostGIS 3.4**, **Entity Framework Core 10** și **NetTopologySuite**.
*   **Infrastructură:** **Docker Compose** (pentru containerul PostgreSQL/PostGIS), **Git** și **GitHub**.

### 5.2. Tehnologii specifice
*   **Inițializarea hărții 2D și a scenei 3D:** Se folosesc modulele JS `esri/Map`, `esri/views/MapView` (vizualizare 2D) și `esri/views/SceneView` (vizualizare 3D), încapsulate în serviciul Angular `MapService`.
*   **Încărcarea datelor geospațiale și extrudarea 3D:** Fișierele `cladiri_s6.geojson` și `sectoare_bucuresti.geojson`, precum și straturile dinamice primite din API, sunt încărcate prin `esri/layers/GeoJSONLayer`. În modul 3D, extrudarea clădirilor este configurată prin `esri/renderers/SimpleRenderer` cu `esri/symbols/PolygonSymbol3D` și `esri/symbols/ExtrudeSymbol3DLayer` (folosind atributul `building:levels`).
*   **Desenare, pop-up-uri și navigare:** Widget-ul `esri/widgets/Sketch` împreună cu `esri/layers/GraphicsLayer` permite desenarea poligoanelor de acoperiș; `esri/PopupTemplate` afișează atributele la click; `esri/widgets/Search`, `esri/widgets/Locate`, `esri/widgets/LayerList` și `esri/widgets/Legend` asigură navigarea și controlul straturilor.
*   **Stocare spațială și interogări în `.NET 10`:** Provider-ul NuGet `Npgsql.EntityFrameworkCore.PostgreSQL.NetTopologySuite` mapează coloanele PostGIS la tipurile C# `Polygon` și `Point`. Interogările utilizează funcțiile PostGIS `ST_IsValid`, `ST_Intersects`, `ST_Area` (pe tipul `geography` pentru rezultate în $\text{m}^2$) și `ST_DWithin` (pentru raza de $500\text{ m}$).
*   **Serializare GeoJSON în backend:** Biblioteca `NetTopologySuite.IO.GeoJSON` (`GeoJsonReader`, `GeoJsonWriter`) convertește geometria primită de la client în entitate C# și exportă simulările/prosumatorii sub formă de `FeatureCollection`.
*   **Securitate și autentificare:** Parolele sunt criptate cu algoritmul **BCrypt** (`BCrypt.Net-Next`), iar autentificarea și autorizarea pe roluri (`User` / `Admin`) utilizează **JWT Bearer** (`Microsoft.AspNetCore.Authentication.JwtBearer`) în `.NET 10` și `HttpInterceptorFn` / `CanActivateFn` în Angular.

---

## 6. Organizare activități

Echipa este formată din **2 membri**, cu responsabilități împărțite între dezvoltarea interfeței Angular + ArcGIS SDK (Student 1) și dezvoltarea backend-ului `.NET 10` + baza de date PostGIS + prelucrarea datelor GIS (Student 2).

### 6.1. Lista detaliată a task-urilor asignate pe membri

#### Student 1 — Frontend Web (Angular 18+) & ArcGIS SDK (`@arcgis/core`)
*   **T1.1:** Inițializarea proiectului Angular 18+ (standalone components), configurarea SCSS, a rutelor și instalarea `@arcgis/core` (inclusiv importul foii de stil ArcGIS).
*   **T1.2:** Implementarea `MapService` și a componentei `MapView` (hartă 2D centrată pe București cu selector de basemap).
*   **T1.3:** Integrarea widget-urilor `Search`, `Locate`, `LayerList` și `Legend` în interfața hărții.
*   **T1.4:** Încărcarea straturilor `cladiri_s6.geojson` și `sectoare_bucuresti.geojson` folosind `GeoJSONLayer` și configurarea `PopupTemplate` pentru clădiri.
*   **T1.5:** Implementarea comutării între modul 2D (`MapView`) și modul 3D (`SceneView`) și configurarea extrudării 3D a clădirilor (`ExtrudeSymbol3DLayer`).
*   **T1.6:** Integrarea widget-ului `Sketch` (`GraphicsLayer`) pentru desenarea/editarea poligonului de acoperiș și conversia geometriei în GeoJSON.
*   **T1.7:** Implementarea paginilor de Login/Register, a serviciului `AuthService`, a interceptorului HTTP JWT (`authInterceptor`) și a gardienilor de rută (`authGuard`, `adminGuard`).
*   **T1.8:** Realizarea panoului lateral de simulare (formular orientare/înclinare, afișare rezultate kWp/kWh/ROI/$\text{CO}_2$, istoric simulări proprii) și a formularului de raportare prosumator.
*   **T1.9:** Implementarea panoului de administrare (aprobare/respingere instalații prosumatori și actualizare parametri tehnici) și a componentei Dashboard cu grafice comparative (`Chart.js`).

#### Student 2 — Backend API (`.NET 10`), PostGIS & Date GIS
*   **T2.1:** Extragerea amprentelor clădirilor din OpenStreetMap prin Overpass Turbo, curățarea topologică și atribuirea atributului de sector în QGIS (`cladiri_s6.geojson`, `sectoare_bucuresti.geojson`).
*   **T2.2:** Configurarea `docker-compose.yml` (PostgreSQL 16 + PostGIS 3.4) și inițializarea proiectului `ASP.NET Core 10 Web API` cu Swagger și CORS.
*   **T2.3:** Definirea entităților EF Core 10 (`User`, `RoofSimulation`, `ProsumerInstallation`, `SystemParameter`) cu `NetTopologySuite` (`SRID 4326`), indecși `GIST`, migrări și date inițiale (seed).
*   **T2.4:** Implementarea `AuthController` (`/api/auth/register`, `/api/auth/login`) cu criptare `BCrypt` și generare token-uri JWT cu roluri (`User` / `Admin`).
*   **T2.5:** Implementarea `SolarCalculationService` în C# cu validări spațiale PostGIS (`ST_IsValid`, `ST_Intersects`, `ST_Area` pe `geography`) și interogare de proximitate (`ST_DWithin` la $500\text{ m}$).
*   **T2.6:** Implementarea `SimulationsController` (rulare calcul, salvare, listare istoric, ștergere) și serializare GeoJSON (`NetTopologySuite.IO.GeoJSON`).
*   **T2.7:** Implementarea `ProsumersController` (raportare instalație de către `User` și expunere instalații aprobate ca `FeatureCollection` GeoJSON).
*   **T2.8:** Implementarea `AdminController` (endpoint-uri protejate `[Authorize(Roles = "Admin")]` pentru moderare prosumatori și editare `SystemParameters`) și a endpoint-ului de statistici pe sectoare.
*   **T2.9:** Testarea API-ului prin Swagger/Postman, verificarea integrării end-to-end și redactarea documentației tehnice finale.

### 6.2. Diagrama Gantt (`gantt.puml`)

```plantuml
@startgantt
title Planificarea activităților proiectului SolarRoof (Echipă 2 Membri)

Project starts 2026-11-24
saturday are closed
sunday are closed

-- Etapa 1: Pregătire Date GIS & Setup Proiect (L10) --
[T2.1: Extragere si curatare GeoJSON in QGIS] as [T21] lasts 3 days
[T2.2: Setup Docker PostGIS & proiect .NET 10 API] as [T22] lasts 3 days
[T2.3: Entitati EF Core NetTopologySuite & Migrari] as [T23] lasts 3 days
[T23] starts at [T22]'s end
[T1.1: Initializare proiect Angular & @arcgis/core] as [T11] lasts 3 days
[T1.2: Implementare MapView si MapService] as [T12] lasts 3 days
[T12] starts at [T11]'s end

-- Etapa 2: Core GIS, Auth & Motor Calcul (L11) --
[T1.3: Widget-uri Search, Locate, LayerList] as [T13] lasts 2 days
[T13] starts at [T12]'s end
[T1.4: Incarcare GeoJSONLayer & PopupTemplate] as [T14] lasts 3 days
[T14] starts at [T13]'s end
[T2.4: AuthController JWT + BCrypt + Roluri] as [T24] lasts 3 days
[T24] starts at [T23]'s end
[T2.5: SolarCalculationService & PostGIS ST_Area/DWithin] as [T25] lasts 4 days
[T25] starts at [T24]'s end
[T1.5: Extrudare 3D SceneView pe cladiri] as [T15] lasts 4 days
[T15] starts at [T14]'s end

-- Etapa 3: Funcționalități Avansate & Roluri (L11 - L12) --
[T1.6: Widget Sketch & export poligon GeoJSON] as [T16] lasts 4 days
[T16] starts at [T15]'s end
[T2.6: SimulationsController & export GeoJSON] as [T26] lasts 3 days
[T26] starts at [T25]'s end
[T2.7: ProsumersController (raportare & strat GeoJSON)] as [T27] lasts 3 days
[T27] starts at [T26]'s end
[T1.7: Pagini Login/Register, Interceptor & Guards] as [T17] lasts 3 days
[T17] starts at [T24]'s end

-- Etapa 4: Integrare, Dashboard & Testare Finală (L12 - L13) --
[T2.8: AdminController & endpoint statistici sectoare] as [T28] lasts 4 days
[T28] starts at [T27]'s end
[T1.8: Panou simulare, istoric & raportare prosumator] as [T18] lasts 4 days
[T18] starts at [T16]'s end
[T1.9: Panou Admin & Dashboard Chart.js] as [T19] lasts 4 days
[T19] starts at [T18]'s end
[T2.9: Testare end-to-end, Swagger & Documentatie finala] as [T29] lasts 4 days
[T29] starts at [T19]'s start

@endgantt
```

---

## 7. Identificarea riscurilor

| ID | Risc identificat | Probabilitate | Impact | Severitate | Măsuri de prevenire și contracarare (Risk Mitigation) |
| :--- | :--- | :---: | :---: | :---: | :--- |
| **R1** | **Scăderea performanței de randare 3D (`SceneView`)** în browser din cauza numărului ridicat de poligoane de clădiri. | Medie | Ridicat | **Ridicată** | Limitarea ariei de detaliu la Sectorul 6, simplificarea geometriilor în QGIS (*Douglas-Peucker* cu toleranță $1.5\text{ m}$) și afișarea stratului 3D doar peste un prag de zoom (`minScale`). |
| **R2** | **Restricțiile contului public ArcGIS Online** privind publicarea unui *Feature Service* accesibil prin API Key. | Ridicată | Ridicat | **Ridicată** | Eliminarea dependenței de servicii găzduite în ArcGIS Online: straturile statice sunt încărcate din fișiere locale `.geojson`, iar datele dinamice sunt servite din PostGIS prin API-ul `.NET 10`. |
| **R3** | **Calcule eronate de arie sau distanță** din cauza amestecării sistemelor de coordonate (`EPSG:4326` vs. sisteme metrice). | Medie | Ridicat | **Ridicată** | Standardizarea întregului sistem pe `SRID 4326` și utilizarea conversiei la tipul `geography` în PostGIS (`ST_Area(geom::geography)`, `ST_DWithin(..., 500)`) pentru obținerea valorilor exacte în metri. |
| **R4** | **Decalaje de integrare între Frontend și Backend** în echipa de 2 membri. | Medie | Mediu | **Medie** | Definirea contractului API în Swagger/OpenAPI încă din etapa L10, utilizarea unui monorepo Git cu branch-uri dedicate și folosirea datelor mock JSON în Angular până la finalizarea endpoint-urilor C#. |
| **R5** | **Întârzieri în finalizarea aplicației până la termenul L13** din cauza complexității modulului 3D. | Scăzută | Ridicat | **Medie** | Livrarea unui MVP funcțional până la finalul L11 (hartă 2D, `Sketch`, calcul simulare și autentificare JWT) și dedicarea săptămânii L12 exclusiv pentru scena 3D, dashboard și testare. |

---

## 8. Presupuneri

1.  **Coeficientul de utilizare a acoperișului:** Se presupune că **75%** din aria poligonului delimitat de utilizator poate fi acoperită efectiv cu panouri fotovoltaice ($A_{\text{panouri}} = 0.75 \times A_{\text{poligon}}$), restul de 25% fiind rezervat marginilor de siguranță, elementelor constructive și distanțării dintre rânduri pentru evitarea umbririi.
2.  **Specificațiile tehnice ale panourilor:** Calculele consideră o putere specifică medie de **$0.21\text{ kWp/m}^2$** (panouri monocristaline de $\approx 420\text{ W}$ cu aria de $2\text{ m}^2$) și un coeficient global de performanță al sistemului (*Performance Ratio*) de **$0.82$**.
3.  **Parametrii climatici și financiari impliciți:** Pentru Municipiul București se utilizează o iradianță solară globală de referință de **$1350\text{ kWh/m}^2/\text{an}$**, un preț mediu al energiei de **$1.30\text{ RON/kWh}$**, un cost mediu de instalare de **$4500\text{ RON/kWp}$** și un factor de emisii de **$0.28\text{ kg CO}_2/\text{kWh}$** (valori editabile ulterior din panoul de administrare).
4.  **Înălțimea clădirilor în modul 3D:** Pentru clădirile din OpenStreetMap fără atributul `building:levels`, se presupune o înălțime implicită de **2 niveluri** ($6.4\text{ m}$), iar pentru cele cu atributul completat se aplică **$3.2\text{ m}$ per nivel**.
5.  **Moderarea raportărilor comunitare:** Instalațiile fotovoltaice raportate de utilizatorii cu rol `User` sunt salvate inițial cu statusul `'Pending'` și devin vizibile pe harta publică doar după aprobarea lor de către un `Admin`.