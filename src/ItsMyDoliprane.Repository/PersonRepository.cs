using ItsMyDoliprane.Repository.Models;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace ItsMyDoliprane.Repository;

// ReSharper disable once ClassNeverInstantiated.Global
public class PersonRepository(IConfiguration configuration) : AbstractRepository(configuration)
{
    public List<Person> GetPersons() {
        using SqliteConnection connection = CreateConnectionAndOpen();
        using SqliteCommand command = connection.CreateCommand();
        List<Person> persons = [];
        command.CommandText = "SELECT PKEY, NAME, ADULT, BABY FROM PERSON ORDER BY PKEY";
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
            persons.Add(new Person {
                            Id = reader.GetInt32(0),
                            Name = reader.GetString(1),
                            IsAdult = reader.GetInt32(2) == 1,
                            IsBaby = reader.GetInt32(3) == 1
                        });
        return persons;
    }

    public void UpdatePerson(int personId, bool isAdult, bool isBaby) {
        using SqliteConnection connection = CreateConnectionAndOpen();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "UPDATE PERSON SET ADULT = @isAdult, BABY = @isBaby WHERE PKEY = @id";
        command.Parameters.AddWithValue("@isAdult", isAdult ? 1 : 0);
        command.Parameters.AddWithValue("@isBaby", isBaby ? 1 : 0);
        command.Parameters.AddWithValue("@id", personId);
        command.ExecuteNonQuery();
    }
}
