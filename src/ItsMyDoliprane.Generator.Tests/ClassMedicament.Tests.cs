using System.Collections.Generic;
using NUnit.Framework;

namespace ItsMyDoliprane.Generator.Tests;

public class ClassMedicament_Tests
{
    private static List<FileMedicament> Parse(string content) {
        return ParseMedFile.Parse(content);
    }

    private static Dictionary<string, string> Generate(List<FileMedicament> fileMedicaments) {
        return ClassMedicament.ConvertToClassFile(fileMedicaments, new List<string>());
    }

    [Test]
    public void Generate_WithBebePosologie_GeneratesIsBabyBranch() {
        var fileMedicaments = Parse(@"MEDICAMENT Toto1
              POSOLOGIE Adulte SUR 24h
                PRISE Doliprane
                  0-3 : Oui
                  3+ : Non
              POSOLOGIE Enfant SUR 24h
                PRISE Doliprane
                  0-3 : Oui
                  3+ : Non
              POSOLOGIE Bebe SUR 24h
                PRISE Doliprane
                  0-3 : Oui
                  3+ : Non
            FIN");

        var generated = Generate(fileMedicaments);
        Assert.That(generated, Contains.Key("MedicationToto1.g.cs"));

        var code = generated["MedicationToto1.g.cs"];

        // La méthode GetMedicationState doit accepter isBaby
        StringAssert.Contains("bool isAdult, bool isBaby", code);
        // Branche adulte
        StringAssert.Contains("if (isAdult)", code);
        // Branche bébé
        StringAssert.Contains("else if (isBaby)", code);
        // Branche enfant (sinon)
        StringAssert.Contains("else {", code);
        // Les méthodes de la posologie bébé sont générées
        StringAssert.Contains("GetRulePriseDolipraneBebe", code);
    }

    [Test]
    public void Generate_WithoutBebePosologie_DoesNotGenerateBebeRuleMethods() {
        var fileMedicaments = Parse(@"MEDICAMENT Toto1
              POSOLOGIE Adulte SUR 24h
                PRISE Doliprane
                  0-3 : Oui
                  3+ : Non
              POSOLOGIE Enfant SUR 24h
                PRISE Doliprane
                  0-3 : Oui
                  3+ : Non
            FIN");

        var generated = Generate(fileMedicaments);
        var code = generated["MedicationToto1.g.cs"];

        // La signature et la branche if/else if existent toujours (branche bébé vide)
        StringAssert.Contains("bool isAdult, bool isBaby", code);
        StringAssert.Contains("if (isAdult)", code);
        StringAssert.Contains("else if (isBaby)", code);
        StringAssert.Contains("else {", code);
        // Mais aucune méthode de règle spécifique au bébé
        StringAssert.DoesNotContain("GetRulePriseDolipraneBebe", code);
    }

    [Test]
    public void Generate_WithOnlyBebePosologie_GeneratesIsBabyBranch() {
        var fileMedicaments = Parse(@"MEDICAMENT Toto1
              POSOLOGIE Bebe SUR 24h
                PRISE Doliprane
                  0-3 : Oui
                  3+ : Non
            FIN");

        var generated = Generate(fileMedicaments);
        var code = generated["MedicationToto1.g.cs"];

        StringAssert.Contains("bool isAdult, bool isBaby", code);
        StringAssert.Contains("if (isAdult)", code);
        StringAssert.Contains("else if (isBaby)", code);
        StringAssert.Contains("else {", code);
        StringAssert.Contains("GetRulePriseDolipraneBebe", code);
    }
}
