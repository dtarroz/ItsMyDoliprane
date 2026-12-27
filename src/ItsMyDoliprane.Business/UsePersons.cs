using ItsMyDoliprane.Repository;
using ItsMyDoliprane.Repository.Models;

namespace ItsMyDoliprane.Business;

// ReSharper disable once ClassNeverInstantiated.Global
public class UsePersons(PersonRepository personRepository)
{
    public List<Person> GetPersons() {
        return personRepository.GetPersons();
    }

    public void UpdatePerson(int personId, bool isAdult, bool isBaby) {
        personRepository.UpdatePerson(personId, isAdult, isBaby);
    }
}
