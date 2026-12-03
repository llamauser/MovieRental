# Réponses aux questions des TP1, TP2 et TP3

## TP1 — Routage et ViewModel

**/Movie/released/2020/03 puis /Movie/released/2020.** La première URL affiche « Films sortis en 03/2020 ». Si le mois est obligatoire dans le modèle de route, la seconde ne correspond pas à cette route et donne 404. En écrivant `{month?}` (et `int? month` dans l'action), elle affiche « Films sortis en 2020 ».

**Contraintes.** `{year:int:length(4)}/{month:int:range(1,12)?}` : `/Movie/released/20/03` et `/Movie/released/2020/13` donnent 404.

**MapControllers et MapControllerRoute.** `MapControllers()` active les routes déclarées par attributs ; `MapControllerRoute()` définit une convention globale. Quand une route conventionnelle est déjà déclarée, les actions à attributs sont aussi prises en compte : `MapControllers()` n'est indispensable que sans aucune route conventionnelle (une API par exemple). Nous l'avons laissé pour rendre l'intention visible.

| Critère | Convention | Attributs |
|---|---|---|
| Lisibilité | une règle à un seul endroit | la route se lit au-dessus de l'action |
| Granularité | faible, exceptions à déclarer à part | fine, action par action |
| Maintenance | peu de code, mais ordre des routes important | routes dispersées, mais sans ambiguïté d'ordre |
| Usage typique | applications MVC avec vues | API REST |

**Pourquoi un ViewModel.** Une vue Razor n'accepte qu'un seul type `@model`. Le ViewModel regroupe le film et la liste des clients dans un objet taillé pour la vue, sans modifier les entités.

## TP2 — EF Core et MongoDB

**Deux DbContext.** Chaque contexte a sa chaîne de connexion, ses migrations et son historique. Les commandes `dotnet ef` exigent alors `--context`. Aucune jointure ni transaction ne traverse les deux.

**Ce qui change avec MongoDB.**

- **Schéma :** pas de schéma imposé ; un avis peut avoir ou non des étiquettes, un spoiler ou une langue.
- **Relations :** pas de clé étrangère ; `MovieId` est une simple référence logique.
- **Transactions :** l'écriture d'un document est atomique ; une transaction sur plusieurs documents demande un replica set, et aucune transaction commune n'existe avec SQL Server.
- **Migrations :** aucune ; c'est le code qui doit accepter les anciens documents (`BsonIgnoreExtraElements`).
- **Outils :** pilote MongoDB et pipeline d'agrégation à la place d'EF Core et de `dotnet ef`.

## TP3 — Relations, seed et deux bases

**Include contre Select.**

Include :

```
SELECT [c].[Id], [c].[Email], [c].[IdentityUserId], [c].[MembershipTypeId], [c].[Name], [m].[Id], [m].[DiscountPercent], [m].[Name]
FROM [rental].[Customers] AS [c]
INNER JOIN [rental].[MembershipTypes] AS [m] ON [c].[MembershipTypeId] = [m].[Id]
ORDER BY [c].[Name]
```

Select vers un ViewModel :

```
SELECT [c].[Name], [c].[Email], [m].[Name], [m].[DiscountPercent]
FROM [rental].[Customers] AS [c]
INNER JOIN [rental].[MembershipTypes] AS [m] ON [c].[MembershipTypeId] = [m].[Id]
ORDER BY [c].[Name]
```

Les deux font la même jointure, mais la projection ne lit que les quatre colonnes utiles. (SQL relevé sur la version finale : la colonne `IdentityUserId` date du TP4.)

**AsNoTracking.** Les entités lues ne sont pas placées dans le suivi des modifications : moins de mémoire et de calcul, adapté à l'affichage. Une modification de ces objets ne serait pas enregistrée par `SaveChanges`. Avec une projection vers un type qui n'est pas une entité, il n'y a de toute façon pas de suivi.

**ModelState.** `ModelState` rassemble les erreurs de liaison (texte dans un champ numérique) et de validation (`[Required]`, `[EmailAddress]`). Le code ajouté met tous les messages à plat dans `ViewBag.Errors`, et la vue les affiche en liste au-dessus du formulaire, en plus des messages sous chaque champ.

**Seed.** `HasData` exige des clés explicites et stables : les valeurs sont figées dans la migration, et les modifier produit un UPDATE ou un DELETE à la migration suivante.

**Deux bases, pas d'atomicité.** La location modifie `Movie.IsAvailable` (catalogue) et ajoute un `Rental` (location). Chaque `SaveChanges` est une transaction distincte. Protection : jeton de concurrence sur `IsAvailable` pour qu'un seul client réserve le film, puis compensation (le film est libéré) si l'enregistrement de la location échoue. Une panne du serveur entre les deux écritures reste possible ; la traiter complètement demanderait un mécanisme de reprise (table d'événements « outbox »).

**Comportement de suppression.** Genre → Movie et MembershipType → Customer en `Restrict` (on ne supprime pas une valeur encore utilisée) ; Customer → Rental en `Cascade`.
