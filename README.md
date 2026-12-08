# TP4 - Architecture en couches, Repository générique, LINQ et ASP.NET Core Identity

Application ASP.NET Core MVC (.NET 10) poursuivant le projet `ASPCoreFirstApp` (TP1 à TP3) avec une architecture en couches découplée, des requêtes LINQ avancées en syntaxe méthode et la sécurisation complète par **ASP.NET Core Identity**.

Le compte rendu complet (réponses **Q1 à Q11**, SQL généré, captures des 8 scénarios et section « Ce qui n'a pas marché et comment je l'ai résolu ») se trouve dans [`Compte_Rendu_TP4_Baha_Eddine_Manai.pdf`](./Compte_Rendu_TP4_Baha_Eddine_Manai.pdf).

## Auteur

- **Baha Eddine Manai**
- Classe : **GL3**
- Dépôt Git : https://github.com/BahaManai/TP4-ASP.Net

## Architecture en couches

La règle de dépendance **`Controller -> Service -> Repository -> DbContext`** est respectée dans toute la solution (aucun contrôleur ne référence de `DbContext`).

```text
ASPCoreFirstApp/
├── Areas/Identity/Pages/Account/   # Register (avec City), Login, Logout, AccessDenied
├── Controllers/                    # Movie, Genre, Customer, Rental, UserManagement, Home
├── Data/                           # CatalogDbContext, RentalDbContext, AppIdentityDbContext, IdentitySeeder, Seed/genres.json
├── Migrations/
│   ├── Catalog/                    # Historique CatalogDbContext (CinemaDb)
│   ├── Rental/                     # Historique RentalDbContext (CinemaRentalDb)
│   └── Identity/                   # Historique AppIdentityDbContext (CinemaIdentityDb)
├── Models/                         # Movie, Genre, Customer, MembershipType, Rental, MovieReview, ApplicationUser
├── Repositories/                   # IGenericRepository<T>, GenericRepository<T, TContext>, IMovieRepository, IReviewRepository
├── Services/                       # IMovieService, IGenreService, ICustomerService, IRentalService, IReviewService
├── ViewModels/                     # MovieDetailsViewModel, MovieListItemVm, GenreMovieCountVm, RentalHistoryItemVm, UserListItemVm...
├── Views/                          # Vues MVC + _LoginPartial
└── Compte_Rendu_TP4_Baha_Eddine_Manai.pdf   # Compte rendu complet (Q1-Q11, SQL, captures)
```

## Persistance des données (3 bases SQL Server + MongoDB)

- **`CatalogDbContext` (`CinemaDb`)** : `dbo.Genres`, `dbo.Movies` (avec `[ConcurrencyCheck]` sur `IsAvailable`).
- **`RentalDbContext` (`CinemaRentalDb`, schéma `rental`)** : `rental.MembershipTypes`, `rental.Customers`, `rental.Rentals` (`MovieId` en référence logique inter-bases).
- **`AppIdentityDbContext` (`CinemaIdentityDb`)** : tables `AspNet*` avec `ApplicationUser` (`City`, `CustomerId` en référence logique).
- **MongoDB (`CinemaReviews` / `movieReviews`)** : avis clients via `IReviewRepository` (`MongoReviewRepository`) et `IReviewService` (`MongoReviewService`).

## Principales fonctionnalités du TP4

- **Repositories** : `IGenericRepository<T>`, résolution multi-contextes `IGenericRepository<T, TContext>`, `IMovieRepository` (`GetByGenreAsync`, `GetAvailableAsync`), `IReviewRepository` indépendant pour MongoDB.
- **Services & 12 requêtes LINQ (dot notation)** : filtrage par genre, tri multi-critères (`OrderBy`/`ThenBy`), pagination SQL (`Skip`/`Take`), projection `MovieListItemVm`, comptage par genre y compris les genres sans film (`GroupBy`/`Count`), recherche dynamique multi-filtres (`SearchAsync`), `CanDeleteGenreAsync`, dernières locations, films les plus loués, films jamais loués (2 contextes), moyenne des locations par client et historique inter-contextes sans N+1 (`GetRentalHistoryAsync`).
- **ASP.NET Core Identity & Autorisation** :
  - Catalogue et détails films : accès anonyme (`[AllowAnonymous]`).
  - CRUD `Movie` / `Genre`, gestion `Customer` et `UserManagement` (liste des utilisateurs avec e-mail, ville et rôles) : rôle **`Admin`** (`[Authorize(Roles = "Admin")]`).
  - Location (`POST /Rental/Louer/{movieId}`), `MesLocations`, `Rental/Details/{id}` et publication d'avis : utilisateur authentifié (`[Authorize]`).
- **Sécurité & fiabilité** :
  - Mot de passe Admin chargé via **User Secrets** (ou variable d'environnement), jamais versionné dans Git.
  - Compensation à l'inscription (`Register`) et à la location (`RentalService`) entre bases séparées.
  - Protection **concurrence optimiste** (`[ConcurrencyCheck]` sur `Movie.IsAvailable` + gestion `DbUpdateConcurrencyException`).
  - Protection contre la faille **IDOR** sur `Rental/Details/{id}` (contrôle de propriété côté service).

## Installation et lancement

### 1. Cloner et compiler

```powershell
git clone https://github.com/BahaManai/TP4-ASP.Net.git
cd TP4-ASP.Net
dotnet restore
dotnet build
```

### 2. Appliquer les migrations des 3 contextes SQL Server

```powershell
dotnet ef database update --context CatalogDbContext
dotnet ef database update --context RentalDbContext
dotnet ef database update --context AppIdentityDbContext
```

### 3. Configurer les User Secrets pour le compte Admin

Avant de lancer l'application, renseigner l'e-mail et le mot de passe administrateur dans User Secrets (politique : au moins 6 caractères, une majuscule, une minuscule et un chiffre) :

```powershell
dotnet user-secrets set "AdminSeed:Email" "admin@cinema.local"
dotnet user-secrets set "AdminSeed:Password" "<VOTRE_MOT_DE_PASSE_ADMIN>"
```

### 4. Lancer l'application

S'assurer que SQL Server LocalDB (`(localdb)\mssqllocaldb`) et MongoDB (`mongodb://localhost:27017`) sont démarrés, puis :

```powershell
dotnet run
```

Ouvrir **http://localhost:5013**.

## Règles d'accès et pages principales

| Ressource | URL | Accès |
|---|---|---|
| Catalogue des films | `/Movie` | Anonyme (`[AllowAnonymous]`) |
| Détails d'un film + avis MongoDB | `/Movie/Details/{id}` | Anonyme (`[AllowAnonymous]`) |
| Inscription (avec ville) / Connexion | `/Identity/Account/Register`, `/Identity/Account/Login` | Anonyme |
| Louer un film | `POST /Rental/Louer/{movieId}` | Utilisateur connecté (`[Authorize]`) |
| Mes locations & Détails location | `/Rental/MesLocations`, `/Rental/Details/{id}` | Utilisateur connecté (propriétaire uniquement) |
| Gestion catalogue (Movie / Genre) | `/Movie/Create`, `/Genre/Create`... | Rôle `Admin` |
| Gestion des utilisateurs (e-mail, ville) | `/UserManagement` | Rôle `Admin` |
