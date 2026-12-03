# MovieRental

TP1 à TP4 de Frameworks de développement (ASP.NET Core MVC, EF Core, MongoDB, Identity).

## Un lien par TP

Les étiquettes Git `tp1`, `tp2`, `tp3` marquent l'état à la fin de chaque TP ; la branche `main` correspond au TP4.

## Prérequis

- SDK .NET 8
- SQL Server LocalDB (installé avec Visual Studio) ; sinon changer les trois chaînes de connexion dans `MovieRental/appsettings.json`
- MongoDB sur `localhost:27017` (sans lui, les avis sont signalés comme indisponibles)

## Lancer

```
dotnet tool restore
dotnet ef database update --context CatalogDbContext --project MovieRental
dotnet ef database update --context RentalDbContext --project MovieRental
dotnet ef database update --context AppIdentityDbContext --project MovieRental
dotnet user-secrets set "Admin:Password" "<au moins 8 caractères, un chiffre, une majuscule>" --project MovieRental
dotnet run --project MovieRental
```

Compte administrateur : `admin@movierental.tn` avec le mot de passe choisi ci-dessus.

Pour les étiquettes `tp2` et `tp3`, supprimer d'abord les bases d'une autre version (`dotnet ef database drop --context ...`) : les migrations ont été régénérées au TP3.

## Tests

```
dotnet test
```

Les tests lancent l'application avec SQLite à la place de SQL Server ; MongoDB doit tourner en local.

## Documents

- `docs/Reponses_TP1_TP3.md`
- `docs/CompteRendu_TP4.md` (Q1 à Q11, SQL, scénario)
