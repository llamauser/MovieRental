# TP4 — Architecture en couches, Repository générique et Identity

**Frameworks de développement — GL3, INSAT 2026-2027 — Mme Hajer Taktak**

**Étudiant :** Mohamed Adem Landolsi

**Dépôt Git :** [À COMPLÉTER : lien du dépôt]

## Environnement de test

L'application vise SQL Server (LocalDB) et MongoDB. Les tests de bout en bout (projet `tests/MovieRental.Tests`) ont été exécutés sous Linux avec .NET 8, **SQLite à la place de SQL Server** et un serveur MongoDB 7.0 local. Les requêtes SQL ci-dessous sont celles générées par le fournisseur SQL Server (`ToQueryString()`).

[À COMPLÉTER : après exécution sur SQL Server, le confirmer ici ou noter les différences]

## Architecture

Règle respectée : Controller → Service → Repository → DbContext. Les contrôleurs ne référencent aucun DbContext.

| Contexte | Base | Contenu |
|---|---|---|
| CatalogDbContext | CinemaDb | Movie, Genre |
| RentalDbContext | CinemaRentalDb | Customer, MembershipType, Rental |
| AppIdentityDbContext | CinemaIdentityDb | tables AspNet* |
| MongoDB | CinemaReviews | avis des films |

## Réponses aux questions

### Q1 — Exception à la résolution du repository générique

Avec un constructeur `GenericRepository(DbContext context)`, l'application s'arrête au démarrage dès qu'un service dépend du repository :

```
Unable to resolve service for type 'Microsoft.EntityFrameworkCore.DbContext'
while attempting to activate 'MovieRental.Repositories.GenericRepository`1[MovieRental.Models.Genre]'.
```

`AddDbContext<T>` enregistre le type concret (CatalogDbContext, RentalDbContext), pas la classe de base `DbContext`. Et on ne peut pas simplement l'enregistrer : avec deux contextes, rien ne dit lequel fournir pour une entité donnée.

**Solution retenue :** le constructeur reçoit les deux contextes et choisit celui dont le modèle contient `T` (`Model.FindEntityType(typeof(T))`). L'interface reste `IGenericRepository<T>`, l'enregistrement en générique ouvert fonctionne, et une entité inconnue lève une erreur explicite.

**Alternative écartée :** `IGenericRepository<T, TContext>` est vérifié à la compilation, mais chaque service doit alors nommer le contexte, ce qui fait remonter un détail de persistance dans la couche service. Des repositories spécifiques par contexte dupliqueraient le même code. Limite de notre choix : il ne marche que si une entité appartient à un seul contexte.

### Q2 — Où appeler SaveChangesAsync() ?

Dans le **service**. C'est lui qui connaît la frontière de l'opération métier : plusieurs ajouts et modifications doivent être validés ensemble. Si le repository sauvegardait à chaque appel, on perdrait cette atomicité. Le repository expose la méthode mais ne l'appelle jamais lui-même.

Une classe Unit of Work n'apporterait ici presque rien : le DbContext (scoped) joue déjà ce rôle pour une base, et aucune Unit of Work ne rendrait atomiques deux bases différentes.

### Q3 — Pourquoi IReviewRepository n'hérite pas d'IGenericRepository<T>

MongoDB n'a ni suivi des entités, ni `SaveChanges`, ni `IQueryable` équivalent à EF Core : `Update` et `Remove` « en mémoire puis validation » n'ont pas de sens, les identifiants sont des ObjectId, et les besoins sont différents (avis d'un film, insertion, moyenne par agrégation). Hériter obligerait à écrire des méthodes qui lèvent `NotSupportedException`, ce qui viole la substitution de Liskov et la ségrégation des interfaces.

### Q4 — Jointure entre deux contextes

La requête échoue :

```
InvalidOperationException: Cannot use multiple context instances within a single
query execution. Ensure the query uses a single context instance.
```

Une requête LINQ est traduite en un seul SQL envoyé par une seule connexion, avec un seul modèle. Les deux tables sont dans des bases différentes, connues de contextes différents.

**Stratégie en deux requêtes :** (1) lire les locations du client ; (2) lire en une fois les titres avec `Where(m => ids.Contains(m.Id))`, puis assembler avec un dictionnaire. On évite le problème « N+1 » : une requête par location pour chercher son titre.

### Q5 — MovieService en singleton

Au démarrage en environnement Development :

```
Cannot consume scoped service 'MovieRental.Repositories.IMovieRepository'
from singleton 'MovieRental.Services.IMovieService'.
```

C'est une **dépendance captive** : un singleton garderait pour toute la vie de l'application un objet prévu pour une seule requête HTTP, donc son DbContext. Sans la validation des portées (par défaut hors Development), l'erreur n'apparaît pas au démarrage mais le contexte serait partagé entre requêtes : accès concurrents (« A second operation was started on this context instance »), données périmées et suivi des entités qui grossit sans fin.

### Q6 — Où placer Identity ?

Dans un **troisième contexte** `AppIdentityDbContext`. L'authentification est une responsabilité distincte du catalogue et de la location : données sensibles, migrations indépendantes, possibilité de déplacer cette base ou de remplacer Identity sans toucher au métier. La contrepartie est l'absence de jointure et de transaction avec les autres bases.

`ApplicationUser.CustomerId` n'a pas de clé étrangère : le Customer est dans une autre base, et une contrainte d'intégrité référentielle ne traverse pas deux bases. La cohérence est assurée par l'application.

Remarque : l'énoncé dit que le Customer est créé « dans le catalogue », mais depuis le TP3 il appartient au contexte de location ; nous l'avons laissé dans ce dernier.

### Q7 — Inverser UseAuthentication et UseAuthorization

Testé : après une inscription réussie (donc connecté), l'accès à `/Rental/MesLocations` répond **302 vers `/Identity/Account/Login`**. L'autorisation s'exécute avant que le cookie soit lu : l'utilisateur est encore anonyme à ce moment. Toutes les pages protégées deviennent inaccessibles, même connecté.

### Q8 — Deux écritures dans deux bases

Si la création du client échoue après celle de l'utilisateur, on obtient un utilisateur sans client.

- **Compensation :** supprimer l'utilisateur. Simple, mais la suppression peut elle-même échouer et l'inscription est refusée pour une panne de l'autre base.
- **Création paresseuse (retenue) :** l'utilisateur est conservé et le client est créé à la première location s'il manque. L'opération est **idempotente** grâce à `Customer.IdentityUserId` (index unique). On ne rattache pas par e-mail : sans confirmation d'adresse, un inscrit pourrait récupérer l'historique d'un autre client.

Testé en rendant la table des clients indisponible : l'inscription réussit avec `CustomerId` nul, puis le client est créé à la première location.

### Q9 — Anonyme et connecté sans le rôle

```
GET /Genre/Create (anonyme) -> 302 /Identity/Account/Login?ReturnUrl=%2FGenre%2FCreate
GET /Genre/Create (client)  -> 302 /Identity/Account/AccessDenied?ReturnUrl=%2FGenre%2FCreate
```

Le premier cas est un défi d'authentification (« qui êtes-vous ? », 401 pour une API), le second un refus (« vous n'avez pas le droit », 403 pour une API). Avec les cookies, les deux deviennent des redirections.

### Q10 — Concurrence sur la location

**Scénario sans protection :** A lit le film (disponible) ; B lit le film (disponible) ; A écrit `IsAvailable = false` et crée sa location ; B fait de même. Le film est loué deux fois.

**Protection :** `[ConcurrencyCheck]` sur `IsAvailable`. L'UPDATE devient `... WHERE Id = @id AND IsAvailable = @valeurLue`. Le second ne modifie aucune ligne, EF lève `DbUpdateConcurrencyException`, et le service renvoie « Ce film vient d'être loué par un autre client. » sans créer de location.

Test exécuté (deux contextes lisent avant toute écriture) :

```
client 1 : True | client 2 : False 'Ce film vient d'être loué par un autre client.'
```

Le film est réservé **avant** l'écriture de la location ; si celle-ci échoue, le film est libéré (compensation, testée aussi).

### Q11 — Lire la location d'un autre client

Première version de `Details(int id)` : la location était cherchée par son seul identifiant. Test avec deux comptes :

```
client B : GET /Rental/Details/1 (location de A) -> 200 OK
```

Après correction (le service filtre sur `Id` **et** `CustomerId` de l'utilisateur connecté) :

```
client B : GET /Rental/Details/1 -> 404 Not Found
```

Cette faille est une **référence directe non sécurisée à un objet (IDOR / BOLA)**, de la catégorie « Broken Access Control » de l'OWASP. Les deux versions sont dans l'historique Git.

## SQL de la requête n°4

Films disponibles d'un genre, triés, page 2 de 5 éléments :

```
DECLARE @__genreId_0 uniqueIdentifier = '3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c';
DECLARE @__p_1 int = 5;

SELECT [t].[Id], [t].[GenreId], [t].[IsAvailable], [t].[Name], [g].[Id], [g].[Name]
FROM (
    SELECT [m].[Id], [m].[GenreId], [m].[IsAvailable], [m].[Name]
    FROM [Movies] AS [m]
    WHERE [m].[GenreId] = @__genreId_0 AND [m].[IsAvailable] = CAST(1 AS bit)
    ORDER BY [m].[Name]
    OFFSET @__p_1 ROWS FETCH NEXT @__p_1 ROWS ONLY
) AS [t]
INNER JOIN [Genres] AS [g] ON [t].[GenreId] = [g].[Id]
ORDER BY [t].[Name]
```

`Skip`/`Take` apparaissent sous la forme `OFFSET ... ROWS FETCH NEXT ... ROWS ONLY`, dans la sous-requête, avant la jointure.

**ToList() placé trop tôt :**

```
var tous = await _movies.Query().Include(m => m.Genre).ToListAsync();   // exécution immédiate
var page = tous.Where(m => m.GenreId == genreId && m.IsAvailable)
               .OrderBy(m => m.Name).Skip(5).Take(5).ToList();           // en mémoire
```

SQL envoyé :

```
SELECT [m].[Id], [m].[GenreId], [m].[IsAvailable], [m].[Name], [g].[Id], [g].[Name]
FROM [Movies] AS [m]
INNER JOIN [Genres] AS [g] ON [m].[GenreId] = [g].[Id]
```

Plus de `WHERE`, `ORDER BY` ni `OFFSET` : toute la table est chargée puis filtrée en mémoire. Tant que la requête reste un `IQueryable`, elle est différée et traduite entièrement en SQL ; `ToList()` l'exécute.

## Partie III — Scénario

| N° | Scénario | Trace obtenue | Résultat |
|---|---|---|---|
| 1 | Anonyme ouvre le catalogue | GET /Movie → 200 | liste affichée, pas de « Mes locations » |
| 2 | Anonyme tente Mes locations | GET /Rental/MesLocations → 302 /Identity/Account/Login | redirigé |
| 3 | Inscription avec ville | POST Register → 302 / ; ville=Sousse, CustomerId=3 | utilisateur et client créés |
| 4 | Client loue un film disponible | POST /Rental/Louer/1 → 302 /Rental/MesLocations | location créée, film indisponible |
| 5 | Même client reloue ce film | POST /Rental/Louer/1 → 302 /Movie/Details/1 | « Ce film est déjà loué. » |
| 6 | Client tente Genre/Create | GET → 302 /Identity/Account/AccessDenied | accès refusé |
| 7 | Admin crée un genre | POST /Genre/Create → 302 /Genre | genre « Horreur » ajouté |
| 8 | Admin ouvre les utilisateurs | GET /UserManagement → 200 | e-mails et villes affichés |

## Tables Identity

La migration `InitialIdentity` crée AspNetRoles, AspNetUsers, AspNetRoleClaims, AspNetUserClaims, AspNetUserLogins, AspNetUserRoles et AspNetUserTokens. AspNetUsers contient les colonnes ajoutées `City nvarchar(max) NOT NULL` et `CustomerId int NULL`.

[À COMPLÉTER : capture des tables AspNet* et de la colonne City dans votre base]

## Mot de passe administrateur

Il n'est ni dans le code ni dans `appsettings.json` (qui ne contient que l'adresse). Il est lu par `config["Admin:Password"]`, fourni par User Secrets ou par la variable d'environnement `Admin__Password` :

```
dotnet user-secrets set "Admin:Password" "<mot de passe>" --project MovieRental
```

## Ce qui n'a pas marché et comment c'est résolu

- **Genre.Id passe de int à Guid (TP3) :** SQL Server ne convertit pas une clé identité int en Guid ; les migrations du catalogue ont été régénérées (supprimer les bases du TP2).
- **Énoncé du TP3 :** `var Science-fiction` n'est pas un identifiant C# valide ; renommé `scienceFiction`.
- **Razor :** une variable nommée `page` est confondue avec la directive `@page` ; renommée `current`.
- **Repository générique non résolu (Q1) :** constructeur recevant les deux contextes.
- **Faille IDOR (Q11) :** démontrée par un test puis corrigée.
- **Inscription quand la base de location est en panne :** capturer seulement `DbUpdateException` ne suffisait pas (une lecture échoue avec `DbException`) ; les deux sont capturées.
- **Pages Identity :** Register, Login et Logout sont écrites à la main dans `Areas/Identity/Pages/Account` (elles remplacent les pages par défaut), sans le générateur de code.
