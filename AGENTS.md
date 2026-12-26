# Règles pour les agents IA — Projet ItsMyDoliprane

Ce fichier recense les conventions et pièges connus du projet pour éviter de refaire les mêmes erreurs lors de futures sessions.

## 1. Noms des champs en base de données → Anglais uniquement

Toutes les colonnes SQL et les propriétés C# des modèles de repository doivent être en **anglais**, cohérent avec l'existant (`ADULT`, `FOR_ADULT`, `FOR_CHILD`).

| Couche | Champ | Langue |
|--------|-------|--------|
| SQL | `PERSON.BABY`, `DRUG.FOR_BABY` | Anglais |
| C# `Person` | `IsBaby` | Anglais |
| C# `Drug` | `ForBaby` | Anglais |
| C# paramètre | `isBaby`, `PersonIsBaby` | Anglais |

**Ne pas utiliser** le français (`BEBE`, `FOR_BEBE`, `IsBebe`, `ForBebe`, `PersonIsBebe`) dans le code C# ni dans le SQL.

> Exception : le langage de configuration `.med` garde ses catégories en français (`POSOLOGIE Adulte ...`, `POSOLOGIE Enfant ...`, `POSOLOGIE Bebe ...`) pour rester cohérent avec les fichiers `.med` existants.

## 2. Modification de la structure de la base de données

Si vous ajoutez, supprimez ou modifiez une colonne/table :

1. Ajoutez un script de migration dans `src/ItsMyDoliprane.Repository/Scripts/` avec le prochain numéro de version (ex: `23.Baby.sql`) et terminez par `PRAGMA user_version = <n>;`.
2. **Mettez à jour le fichier `src/ItsMyDoliprane.Repository/@ Database diagram.txt`** pour refléter la nouvelle structure (colonnes ajoutées avec leur type et valeur par défaut).
3. Mettez à jour les modèles C# (`Person.cs`, `Drug.cs`...), les repositories (`PersonRepository.cs`, `DrugRepository.cs`...), l'interface `IDrugRepository.cs` et le mock de test si nécessaire.

## 3. Tester les classes Repository

Lorsqu'on touche aux classes du projet `ItsMyDoliprane.Repository` (`PersonRepository`, `DrugRepository`, `MedicationRepository`, `AbstractRepository`...), il faut ajouter des tests unitaires couvrant au moins :
- La lecture des champs (y compris les nouveaux champs comme `IsBaby` / `ForBaby`).
- La mise à jour (`UpdateDrug`...) et la cohérence avec le SQL.
- Le bon mapping `reader.GetInt32(...) == 1` pour les booléens.

Aucun test repository n'existe actuellement dans `tests/ItsMyDoliprane.Business.Tests/` — c'est une lacune à combler.

## 4. Tester le générateur de code et les fichiers `.med`

Le projet `ItsMyDoliprane.Generator` transforme les fichiers `.med` en classes C# via un source generator. Toute modification liée aux fichiers `.med` doit s'accompagner de tests :

- **ParseMedFile** (`src/ItsMyDoliprane.Generator.Tests/ParseMedFile.Tests.cs`) : tester l'acceptation/refus des nouvelles catégories de posologie (`Bebe`), des durées, des plages, des erreurs de syntaxe.
- **CheckFileMedicament** (`src/ItsMyDoliprane.Generator.Tests/CheckFileMedicament.Tests.cs`) : tester les règles de validation (duplication, premier avis, borne min/max, ordre des plages...).
- **ClassMedicament** : vérifier que le code généré contient bien la branche correspondant à la nouvelle catégorie (ex: `else if (isBaby)`) et que les méthodes générées utilisent le bon filtre horaire.

## 5. Signature `GetMedicationState`

Toutes les classes dérivées de `MedicationDrug` (y compris les `Old/*`) doivent implémenter :
```csharp
public abstract MedicationState GetMedicationState(List<Medication> medications, bool isAdult, bool isBaby);
```
Tout appel à `GetMedicationState` doit passer les deux booléens `isAdult` et `isBaby`. Le mock `DrugRepositoryMock` doit être mis à jour en conséquence (`UpdateDrug(int, bool, bool, bool)`).

## 6. Couche Web (ASP.NET Core)

Quand on ajoute un champ booléen sur un médicament (`ForBaby`) :
- Contrôleur API (`ApiDrugController`) : `UpdateDrugRequest` et appel `UpdateDrug(id, forAdult, forChild, forBaby)`.
- Modèle de vue (`DrugSettingViewModel`) : ajouter `ForBaby`.
- Vue (`Views/Settings/Index.cshtml`) : ajouter la colonne et le toggle `data-field="forBaby"`, adapter la grille CSS (`grid-template-columns: 1fr 52px 52px 52px`).
- JS/TS (`settings.js`, `settings.ts`, `api/_drug.js`, `api/_drug.ts`) : lire et envoyer `forBaby`.
- Contrôleur d'accueil (`HomeController`) : déterminer `isBaby`, `isAdult` (un bébé n'est pas adulte), filtrer les médicaments par `ForBaby` pour un bébé, et adapter les tooltips/barres de progression.

## 7. Vérification avant de terminer

Toujours exécuter à la fin :
```bash
dotnet build ItsMyDoliprane.sln -c Release
dotnet test ItsMyDoliprane.sln -c Release
```
Objectif : 0 erreur de build et tous les tests verts.
