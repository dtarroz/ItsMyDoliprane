using ItsMyDoliprane.Business;
using ItsMyDoliprane.Models;
using Microsoft.AspNetCore.Mvc;

namespace ItsMyDoliprane.Controllers;

public class SettingsController(UseDrugs useDrugs, UsePersons usePersons) : Controller
{
    public IActionResult Index() {
        var drugs = useDrugs.GetDrugs();
        var persons = usePersons.GetPersons();
        SettingsViewModel model = new SettingsViewModel {
            Drugs = [
                .. drugs.Select(d => new DrugSettingViewModel {
                                    Id = d.Id,
                                    Name = d.Name,
                                    ForAdult = d.ForAdult,
                                    ForChild = d.ForChild,
                                    ForBaby = d.ForBaby
                                })
            ],
            Persons = [
                .. persons.Select(p => new PersonSettingViewModel {
                                      Id = p.Id,
                                      Name = p.Name,
                                      IsAdult = p.IsAdult,
                                      IsBaby = p.IsBaby
                                  })
            ]
        };
        return View(model);
    }
}
