namespace ItsMyDoliprane.Repository.Models;

public class Person
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public bool IsAdult { get; set; }
    public bool IsBaby { get; set; }
}
