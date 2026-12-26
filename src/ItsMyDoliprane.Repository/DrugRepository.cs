using ItsMyDoliprane.Repository.Boundary;
using ItsMyDoliprane.Repository.Models;
using ItsMyDoliprane.Repository.Tables;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace ItsMyDoliprane.Repository;

public class DrugRepository : AbstractRepository, IDrugRepository
{
    public DrugRepository(IConfiguration configuration) : base(configuration) { }

    public List<Drug> GetDrugs() {
        using SqliteConnection connection = CreateConnectionAndOpen();
        using SqliteCommand command = connection.CreateCommand();
        List<Drug> drugs = new List<Drug>();
        command.CommandText = "SELECT PKEY, NAME, VISIBLE, FOR_ADULT, FOR_CHILD, FOR_BABY FROM DRUG";
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
            drugs.Add(new Drug {
                          Id = reader.GetInt32(0),
                          Name = reader.GetString(1),
                          Visible = reader.GetInt32(2) == 1,
                          ForAdult = reader.GetInt32(3) == 1,
                          ForChild = reader.GetInt32(4) == 1,
                          ForBaby = reader.GetInt32(5) == 1
                      });
        return drugs;
    }

    public List<MedicationDosage> GetDosages(int drugId) {
        using SqliteConnection connection = CreateConnectionAndOpen();
        using SqliteCommand command = connection.CreateCommand();
        return DrugDosageTable.GetDosages(drugId, command);
    }

    public void UpdateDrug(int drugId, bool forAdult, bool forChild, bool forBaby) {
        using SqliteConnection connection = CreateConnectionAndOpen();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "UPDATE DRUG SET FOR_ADULT = @forAdult, FOR_CHILD = @forChild, FOR_BABY = @forBaby WHERE PKEY = @id";
        command.Parameters.AddWithValue("@forAdult", forAdult ? 1 : 0);
        command.Parameters.AddWithValue("@forChild", forChild ? 1 : 0);
        command.Parameters.AddWithValue("@forBaby", forBaby ? 1 : 0);
        command.Parameters.AddWithValue("@id", drugId);
        command.ExecuteNonQuery();
    }
}
