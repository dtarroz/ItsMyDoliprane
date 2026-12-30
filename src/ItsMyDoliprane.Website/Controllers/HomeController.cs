using System.Diagnostics;
using ItsMyDoliprane.Business;
using ItsMyDoliprane.Business.Enums;
using ItsMyDoliprane.Business.Models;
using Microsoft.AspNetCore.Mvc;
using ItsMyDoliprane.Models;
using ItsMyDoliprane.Repository.Models;

namespace ItsMyDoliprane.Controllers;

public class HomeController : Controller
{
    private readonly UseMedications _useMedications;
    private readonly List<Drug> _drugs;
    private readonly List<Person> _persons;

    public HomeController(UsePersons usePersons, UseDrugs useDrugs, UseMedications useMedications) {
        _useMedications = useMedications;
        _drugs = useDrugs.GetDrugs();
        _persons = usePersons.GetPersons();
    }

    public IActionResult Index(int personId = 1) {
        if (!IsPersonExists(personId))
            return RedirectToAction("Index");
        bool isBaby = PersonIsBaby(personId);
        bool isAdult = !isBaby && PersonIsAdult(personId);
        List<Medication> medications = _useMedications.GetMedicationsSinceDate(personId, DateTime.Now.AddMonths(-1));
        var states = _useMedications.GetMedicationsStates(personId, isAdult, isBaby).Where(s => IsDrugAllowForPerson(s.DrugId, personId)).ToList();
        HomeViewModel model = new HomeViewModel {
            PersonId = personId,
            Persons = _persons.ToDictionary(p => p.Id, p => p.Name),
            Drugs = GetListDrugs(personId),
            DrugCanNotBeTaken = GetDrugCanNotBeTaken(_drugs, GetTimeProgressBars(states, isAdult, isBaby)),
            TimeProgressBars = GetTimeProgressBars(states, isAdult, isBaby),
            Medications = GetMedications(medications)
        };
        return View(model);
    }

    private bool IsPersonExists(int personId) {
        return _persons.FirstOrDefault(p => p.Id == personId) != null;
    }

    private List<KeyValuePair<int, string>> GetListDrugs(int personId) {
        Dictionary<int, DateTime> lastUseByDrug = _useMedications.GetLastMedicationDatePerDrug(personId);
        return _drugs
            .Where(drug => drug.Visible && IsDrugAllowForPerson(drug, personId))
            .OrderByDescending(drug => lastUseByDrug.TryGetValue(drug.Id, out DateTime lastUse) ? lastUse : DateTime.MinValue)
            .ThenBy(drug => drug.Name, StringComparer.OrdinalIgnoreCase)
            .Select(drug => new KeyValuePair<int, string>(drug.Id, drug.Name))
            .ToList();
    }

    private bool IsDrugAllowForPerson(DrugId? drugId, int personId) {
        if (drugId == null)
            return true;
        Drug drug = _drugs.Single(p => p.Id == (int)drugId);
        return IsDrugAllowForPerson(drug, personId);
    }

    private bool IsDrugAllowForPerson(Drug drug, int personId) {
        if (PersonIsBaby(personId))
            return drug.ForBaby;
        switch (PersonIsAdult(personId)) {
            case true when drug.ForAdult:
            case false when drug.ForChild: return true;
            default: return false;
        }
    }

    private bool PersonIsAdult(int personId) {
        Person person = _persons.Single(p => p.Id == personId);
        return person.IsAdult;
    }

    private bool PersonIsBaby(int personId) {
        Person person = _persons.Single(p => p.Id == personId);
        return person.IsBaby;
    }

    private static List<TimeProgressBar> GetTimeProgressBars(List<MedicationState> states, bool isAdult, bool isBaby) {
        var timeProgressBar = new List<TimeProgressBar> {
            GetProgressBarAllDrug(states),
            GetProgressBarDoliprane(states, isAdult, isBaby),
            GetProgressBarIbuprofene(states),
            GetProgressBarHumex(states, isAdult, isBaby),
            GetProgressBarAntibiotique(states),
            GetProgressBarProbiotique(states),
            GetProgressBarTopalgic(states),
            GetProgressBarSmecta(states),
            GetProgressBarImmodiumCaps(states),
            GetProgressBarProvames(states),
            GetProgressBarAspegicNourrissons(states),
            GetProgressBarProgestan(states),
            GetProgressBarGavisconNourrissons(states),
            GetProgressBarMacrogol(states),
            GetProgressBarMycostatine(states),
            GetProgressBarTardyferon(states)
        };
        FixTimeProgressBar(timeProgressBar);
        return timeProgressBar;
    }

    private static void FixTimeProgressBar(List<TimeProgressBar> timeProgressBars) {
        foreach (var timeProgressBar in timeProgressBars) {
            if (timeProgressBar is { NumberMedication: 0, MaxValue: >= 10 })
                timeProgressBar.MaxValue = 0;
        }
        int maxValue = timeProgressBars.Select(s => s.MaxValue).Max();
        timeProgressBars.ForEach(s => s.MaxWidthValue = Math.Max(6, maxValue));
    }

    private static TimeProgressBar GetProgressBarAllDrug(List<MedicationState> states) {
        MedicationState? medicationState = states.Find(s => s.DrugId == null);
        return new TimeProgressBar {
            Visible = medicationState?.Opinion == MedicationOpinion.No,
            Caption = "⚠️ Tous les médicaments",
            Tooltip = GetToolTipAllDrug(medicationState),
            Opinion = medicationState?.Opinion.ToString().ToLower() ?? MedicationOpinion.Yes.ToString().ToLower(),
            CurrentValue = GetDuration(medicationState?.LastMedicationNo, DateTime.Now),
            MaxValue = (int)Math.Ceiling(GetDuration(medicationState?.LastMedicationNo, medicationState?.NextMedicationYes)),
            NumberMedication = medicationState?.NumberMedication ?? 0
        };
    }

    private static string GetToolTipAllDrug(MedicationState? medicationState) {
        string tooltip = "";
        string? nextMedicationYes = medicationState?.NextMedicationYes?.ToString("HH:mm");
        if (medicationState?.NextMedicationYes != null)
            tooltip = $"Prise conseillée à partir de {nextMedicationYes}";
        return tooltip;
    }

    private static TimeProgressBar GetProgressBarDoliprane(List<MedicationState> states, bool isAdult, bool isBaby) {
        MedicationState? state = states.Find(s => s.DrugId == DrugId.Doliprane);
        return new TimeProgressBar {
            DrugId = (int)DrugId.Doliprane,
            Visible = GetMedicationStateVisible(state, states),
            Caption = "Doliprane",
            Tooltip = GetToolTipParacetamol(state, isAdult, isBaby),
            Opinion = state?.Opinion.ToString().ToLower() ?? MedicationOpinion.Yes.ToString().ToLower(),
            CurrentValue = GetDuration(state?.LastMedicationNo, DateTime.Now),
            MaxValue = (int)Math.Ceiling(GetDuration(state?.LastMedicationNo, state?.NextMedicationYes)),
            NumberMedication = state?.NumberMedication ?? 0
        };
    }

    private static string GetToolTipParacetamol(MedicationState? state, bool isAdult, bool isBaby) {
        string tooltip = "";
        string? nextMedicationYes = state?.NextMedicationYes?.ToString("HH:mm");
        string? nextMedicationPossible = state?.NextMedicationPossible?.ToString("HH:mm");
        int dosage = state?.Dosages.FirstOrDefault(d => d.DrugCompositionId == DrugCompositionId.Paracetamol)?.TotalQuantity ?? 0;
        if (state?.NextMedicationYes != null)
            tooltip = $"Prise conseillée à partir de {nextMedicationYes}";
        if (state?.NextMedicationPossible != null && nextMedicationYes != nextMedicationPossible)
            tooltip += $"<br/>mais possible à partir de {nextMedicationPossible}";
        if (dosage > 0 && isAdult)
            tooltip += $"{(tooltip != "" ? "<br/><br/>" : "")}{dosage / 1000.0}g de paracétamol en 24h";
        if ((state?.NumberMedication ?? 0) > 0 && !isAdult)
            tooltip +=
                $"{(tooltip != "" ? "<br/><br/>" : "")}{state!.NumberMedication} prise{(state.NumberMedication > 1 ? "s" : "")} de doliprane en 24h";
        return tooltip;
    }

    private static TimeProgressBar GetProgressBarIbuprofene(List<MedicationState> states) {
        MedicationState? state = states.Find(s => s.DrugId == DrugId.Ibuprofene);
        return new TimeProgressBar {
            DrugId = (int)DrugId.Ibuprofene,
            Visible = GetMedicationStateVisible(state, states),
            Caption = "Ibuprofène",
            Tooltip = GetToolTipIbuprofene(state),
            Opinion = state?.Opinion.ToString().ToLower() ?? MedicationOpinion.Yes.ToString().ToLower(),
            CurrentValue = GetDuration(state?.LastMedicationNo, DateTime.Now),
            MaxValue = (int)Math.Ceiling(GetDuration(state?.LastMedicationNo, state?.NextMedicationYes)),
            NumberMedication = state?.NumberMedication ?? 0
        };
    }

    private static string GetToolTipIbuprofene(MedicationState? state) {
        string tooltip = "";
        string? nextMedicationYes = state?.NextMedicationYes?.ToString("HH:mm");
        if (state?.NextMedicationYes != null)
            tooltip = $"Prise possible à partir de {nextMedicationYes}";
        if ((state?.NumberMedication ?? 0) > 0)
            tooltip +=
                $"{(tooltip != "" ? "<br/><br/>" : "")}{state!.NumberMedication} prise{(state.NumberMedication > 1 ? "s" : "")} d'ibuprofène en 24h";
        return tooltip;
    }

    private static double GetDuration(DateTime? dateTime1, DateTime? dateTime2) {
        if (dateTime1 == null || dateTime2 == null)
            return 0;
        return (dateTime2.Value - dateTime1.Value).TotalHours;
    }

    private static TimeProgressBar GetProgressBarHumex(List<MedicationState> states, bool isAdult, bool isBaby) {
        MedicationState? state = states.Find(s => s.DrugId == DrugId.Humex);
        return new TimeProgressBar {
            DrugId = (int)DrugId.Humex,
            Visible = GetMedicationStateVisible(state, states),
            Caption = state?.NextDrug switch {
                DrugId.HumexJour => "Humex jour",
                DrugId.HumexNuit => "Humex nuit",
                _                => "Humex"
            },
            Tooltip = GetToolTipParacetamol(state, isAdult, isBaby),
            Opinion = state?.Opinion.ToString().ToLower() ?? MedicationOpinion.Yes.ToString().ToLower(),
            CurrentValue = GetDuration(state?.LastMedicationNo, DateTime.Now),
            MaxValue = (int)Math.Ceiling(GetDuration(state?.LastMedicationNo, state?.NextMedicationYes)),
            NumberMedication = state?.NumberMedication ?? 0
        };
    }

    private static TimeProgressBar GetProgressBarAntibiotique(List<MedicationState> states) {
        MedicationState? state = states.Find(s => s.DrugId == DrugId.Antibiotique);
        return new TimeProgressBar {
            DrugId = (int)DrugId.Antibiotique,
            Visible = GetMedicationStateVisible(state, states),
            Caption = "Antibiotique",
            Tooltip = GetToolTipAntibiotique(state),
            Opinion = state?.Opinion.ToString().ToLower() ?? MedicationOpinion.Yes.ToString().ToLower(),
            CurrentValue = GetDuration(state?.LastMedicationNo, DateTime.Now),
            MaxValue = (int)Math.Ceiling(GetDuration(state?.LastMedicationNo, state?.NextMedicationYes)),
            NumberMedication = state?.NumberMedication ?? 0
        };
    }

    private static string GetToolTipAntibiotique(MedicationState? state) {
        string tooltip = "";
        string? nextMedicationYes = state?.NextMedicationYes?.ToString("HH:mm");
        string? nextMedicationPossible = state?.NextMedicationPossible?.ToString("HH:mm");
        if (state?.NextMedicationYes != null)
            tooltip = $"Prise conseillée à partir de {nextMedicationYes}";
        if (state?.NextMedicationPossible != null && nextMedicationYes != nextMedicationPossible)
            tooltip += $"<br/>mais possible à partir de {nextMedicationPossible}";
        if ((state?.NumberMedication ?? 0) > 0)
            tooltip +=
                $"{(tooltip != "" ? "<br/><br/>" : "")}{state!.NumberMedication} prise{(state.NumberMedication > 1 ? "s" : "")} d'antibiotique en 24h";
        return tooltip;
    }

    private static TimeProgressBar GetProgressBarProbiotique(List<MedicationState> states) {
        MedicationState? state = states.Find(s => s.DrugId == DrugId.Probiotique);
        return new TimeProgressBar {
            DrugId = (int)DrugId.Probiotique,
            Visible = GetMedicationStateVisible(state, states),
            Caption = "Probiotique",
            Tooltip = GetToolTipProbiotique(state),
            Opinion = state?.Opinion.ToString().ToLower() ?? MedicationOpinion.Yes.ToString().ToLower(),
            CurrentValue = GetDuration(state?.LastMedicationNo, DateTime.Now),
            MaxValue = (int)Math.Ceiling(GetDuration(state?.LastMedicationNo, state?.NextMedicationYes)),
            NumberMedication = state?.NumberMedication ?? 0
        };
    }

    private static string GetToolTipProbiotique(MedicationState? state) {
        string tooltip = "";
        string? nextMedicationYes = state?.NextMedicationYes?.ToString("HH:mm");
        string? nextMedicationPossible = state?.NextMedicationPossible?.ToString("HH:mm");
        if (state?.NextMedicationYes != null)
            tooltip = $"Prise conseillée à partir de {nextMedicationYes}";
        if (state?.NextMedicationPossible != null && nextMedicationYes != nextMedicationPossible)
            tooltip += $"<br/>mais possible à partir de {nextMedicationPossible}";
        if ((state?.NumberMedication ?? 0) > 0)
            tooltip +=
                $"{(tooltip != "" ? "<br/><br/>" : "")}{state!.NumberMedication} prise{(state.NumberMedication > 1 ? "s" : "")} de probiotique en 24h";
        return tooltip;
    }

    private static TimeProgressBar GetProgressBarSmecta(List<MedicationState> states) {
        MedicationState? state = states.Find(s => s.DrugId == DrugId.Smecta);
        int count = state?.Dosages.FirstOrDefault(d => d.DrugCompositionId == DrugCompositionId.Diosmectite)?.Number ?? 0;
        return new TimeProgressBar {
            DrugId = (int)DrugId.Smecta,
            Visible = GetMedicationStateVisible(state, states),
            Caption = "Smecta",
            Tooltip = GetToolTipSmecta(state),
            Opinion = state?.Opinion.ToString().ToLower() ?? MedicationOpinion.Yes.ToString().ToLower(),
            CurrentValue = GetDuration(state?.LastMedicationNo, DateTime.Now),
            MaxValue = (int)Math.Ceiling(GetDuration(state?.LastMedicationNo, state?.NextMedicationYes)),
            NumberMedication = count
        };
    }

    private static string GetToolTipSmecta(MedicationState? state) {
        string tooltip = "";
        int count = state?.Dosages.FirstOrDefault(d => d.DrugCompositionId == DrugCompositionId.Diosmectite)?.Number ?? 0;
        if (state?.NextMedicationYes != null)
            tooltip = $"Prise possible à partir de {state.NextMedicationYes.Value:HH:mm}";
        if (count > 0)
            tooltip += $"{(tooltip != "" ? "<br/><br/>" : "")}{count} prise{(count > 1 ? "s" : "")} de smecta en 24h";
        return tooltip;
    }

    private static TimeProgressBar GetProgressBarTopalgic(List<MedicationState> states) {
        MedicationState? state = states.Find(s => s.DrugId == DrugId.Topalgic);
        return new TimeProgressBar {
            DrugId = (int)DrugId.Topalgic,
            Visible = GetMedicationStateVisible(state, states),
            Caption = "Topalgic",
            Tooltip = GetToolTipTopalgic(state),
            Opinion = state?.Opinion.ToString().ToLower() ?? MedicationOpinion.Yes.ToString().ToLower(),
            CurrentValue = GetDuration(state?.LastMedicationNo, DateTime.Now),
            MaxValue = (int)Math.Ceiling(GetDuration(state?.LastMedicationNo, state?.NextMedicationYes)),
            NumberMedication = state?.NumberMedication ?? 0
        };
    }

    private static string GetToolTipTopalgic(MedicationState? state) {
        string tooltip = "";
        string? nextMedicationYes = state?.NextMedicationYes?.ToString("HH:mm");
        string? nextMedicationPossible = state?.NextMedicationPossible?.ToString("HH:mm");
        if (state?.NextMedicationYes != null)
            tooltip = $"Prise conseillée à partir de {nextMedicationYes}";
        if (state?.NextMedicationPossible != null && nextMedicationYes != nextMedicationPossible)
            tooltip += $"<br/>mais possible à partir de {nextMedicationPossible}";
        if ((state?.NumberMedication ?? 0) > 0)
            tooltip +=
                $"{(tooltip != "" ? "<br/><br/>" : "")}{state!.NumberMedication} prise{(state.NumberMedication > 1 ? "s" : "")} de topalgic en 24h";
        return tooltip;
    }

    private static TimeProgressBar GetProgressBarImmodiumCaps(List<MedicationState> states) {
        MedicationState? state = states.Find(s => s.DrugId == DrugId.ImmodiumCaps);
        return new TimeProgressBar {
            DrugId = (int)DrugId.ImmodiumCaps,
            Visible = GetMedicationStateVisible(state, states),
            Caption = "Immodium Caps",
            Tooltip = GetToolTipImmodiumCaps(state),
            Opinion = state?.Opinion.ToString().ToLower() ?? MedicationOpinion.Yes.ToString().ToLower(),
            CurrentValue = GetDuration(state?.LastMedicationNo, DateTime.Now),
            MaxValue = (int)Math.Ceiling(GetDuration(state?.LastMedicationNo, state?.NextMedicationYes)),
            NumberMedication = state?.NumberMedication ?? 0
        };
    }

    private static string GetToolTipImmodiumCaps(MedicationState? state) {
        string tooltip = "";
        string? nextMedicationYes = state?.NextMedicationYes?.ToString("HH:mm");
        if (state?.NextMedicationYes != null)
            tooltip = $"Prise possible à partir de {nextMedicationYes}";
        if ((state?.NumberMedication ?? 0) > 0)
            tooltip +=
                $"{(tooltip != "" ? "<br/><br/>" : "")}{state!.NumberMedication} prise{(state.NumberMedication > 1 ? "s" : "")} d'immodium caps en 24h";
        return tooltip;
    }

    private static TimeProgressBar GetProgressBarProvames(List<MedicationState> states) {
        MedicationState? state = states.Find(s => s.DrugId == DrugId.Provames);
        return new TimeProgressBar {
            DrugId = (int)DrugId.Provames,
            Visible = GetMedicationStateVisible(state, states),
            Caption = "Provames",
            Tooltip = GetToolTipProvames(state),
            Opinion = state?.Opinion.ToString().ToLower() ?? MedicationOpinion.Yes.ToString().ToLower(),
            CurrentValue = GetDuration(state?.LastMedicationNo, DateTime.Now),
            MaxValue = (int)Math.Ceiling(GetDuration(state?.LastMedicationNo, state?.NextMedicationYes)),
            NumberMedication = state?.NumberMedication ?? 0
        };
    }

    private static string GetToolTipProvames(MedicationState? state) {
        string tooltip = "";
        string? nextMedicationYes = state?.NextMedicationYes?.ToString("HH:mm");
        if (state?.NextMedicationYes != null)
            tooltip = $"Prise possible à partir de {nextMedicationYes}";
        if ((state?.NumberMedication ?? 0) > 0)
            tooltip +=
                $"{(tooltip != "" ? "<br/><br/>" : "")}{state!.NumberMedication} prise{(state.NumberMedication > 1 ? "s" : "")} de provames en 24h";
        return tooltip;
    }

    private static TimeProgressBar GetProgressBarAspegicNourrissons(List<MedicationState> states) {
        MedicationState? state = states.Find(s => s.DrugId == DrugId.AspegicNourrissons);
        return new TimeProgressBar {
            DrugId = (int)DrugId.AspegicNourrissons,
            Visible = GetMedicationStateVisible(state, states),
            Caption = "Aspegic Nourrissons",
            Tooltip = GetToolTipAspegicNourrissons(state),
            Opinion = state?.Opinion.ToString().ToLower() ?? MedicationOpinion.Yes.ToString().ToLower(),
            CurrentValue = GetDuration(state?.LastMedicationNo, DateTime.Now),
            MaxValue = (int)Math.Ceiling(GetDuration(state?.LastMedicationNo, state?.NextMedicationYes)),
            NumberMedication = state?.NumberMedication ?? 0
        };
    }

    private static string GetToolTipAspegicNourrissons(MedicationState? state) {
        string tooltip = "";
        string? nextMedicationYes = state?.NextMedicationYes?.ToString("HH:mm");
        if (state?.NextMedicationYes != null)
            tooltip = $"Prise possible à partir de {nextMedicationYes}";
        if ((state?.NumberMedication ?? 0) > 0)
            tooltip +=
                $"{(tooltip != "" ? "<br/><br/>" : "")}{state!.NumberMedication} prise{(state.NumberMedication > 1 ? "s" : "")} d'aspegic nourrissons en 24h";
        return tooltip;
    }

    private static TimeProgressBar GetProgressBarProgestan(List<MedicationState> states) {
        MedicationState? state = states.Find(s => s.DrugId == DrugId.Progestan);
        return new TimeProgressBar {
            DrugId = (int)DrugId.Progestan,
            Visible = GetMedicationStateVisible(state, states),
            Caption = "Progestan",
            Tooltip = GetToolTipProgestan(state),
            Opinion = state?.Opinion.ToString().ToLower() ?? MedicationOpinion.Yes.ToString().ToLower(),
            CurrentValue = GetDuration(state?.LastMedicationNo, DateTime.Now),
            MaxValue = (int)Math.Ceiling(GetDuration(state?.LastMedicationNo, state?.NextMedicationYes)),
            NumberMedication = state?.NumberMedication ?? 0
        };
    }

    private static string GetToolTipProgestan(MedicationState? state) {
        string tooltip = "";
        string? nextMedicationYes = state?.NextMedicationYes?.ToString("HH:mm");
        if (state?.NextMedicationYes != null)
            tooltip = $"Prise possible à partir de {nextMedicationYes}";
        if ((state?.NumberMedication ?? 0) > 0)
            tooltip +=
                $"{(tooltip != "" ? "<br/><br/>" : "")}{state!.NumberMedication} prise{(state.NumberMedication > 1 ? "s" : "")} de progestan en 24h";
        return tooltip;
    }

    private static TimeProgressBar GetProgressBarGavisconNourrissons(List<MedicationState> states) {
        MedicationState? state = states.Find(s => s.DrugId == DrugId.GavisconNourrissons);
        return new TimeProgressBar {
            DrugId = (int)DrugId.GavisconNourrissons,
            Visible = GetMedicationStateVisible(state, states),
            Caption = "Gaviscon Nourrissons",
            Tooltip = GetToolTipGavisconNourrissons(state),
            Opinion = state?.Opinion.ToString().ToLower() ?? MedicationOpinion.Yes.ToString().ToLower(),
            CurrentValue = GetDuration(state?.LastMedicationNo, DateTime.Now),
            MaxValue = (int)Math.Ceiling(GetDuration(state?.LastMedicationNo, state?.NextMedicationYes)),
            NumberMedication = state?.NumberMedication ?? 0
        };
    }

    private static string GetToolTipGavisconNourrissons(MedicationState? state) {
        string tooltip = "";
        string? nextMedicationYes = state?.NextMedicationYes?.ToString("HH:mm");
        if (state?.NextMedicationYes != null)
            tooltip = $"Prise possible à partir de {nextMedicationYes}";
        if ((state?.NumberMedication ?? 0) > 0)
            tooltip +=
                $"{(tooltip != "" ? "<br/><br/>" : "")}{state!.NumberMedication} prise{(state.NumberMedication > 1 ? "s" : "")} de gaviscon nourrissons en 24h";
        return tooltip;
    }

    private static TimeProgressBar GetProgressBarMacrogol(List<MedicationState> states) {
        MedicationState? state = states.Find(s => s.DrugId == DrugId.Macrogol);
        return new TimeProgressBar {
            DrugId = (int)DrugId.Macrogol,
            Visible = GetMedicationStateVisible(state, states),
            Caption = "Macrogol",
            Tooltip = GetToolTipMacrogol(state),
            Opinion = state?.Opinion.ToString().ToLower() ?? MedicationOpinion.Yes.ToString().ToLower(),
            CurrentValue = GetDuration(state?.LastMedicationNo, DateTime.Now),
            MaxValue = (int)Math.Ceiling(GetDuration(state?.LastMedicationNo, state?.NextMedicationYes)),
            NumberMedication = state?.NumberMedication ?? 0
        };
    }

    private static string GetToolTipMacrogol(MedicationState? state) {
        string tooltip = "";
        string? nextMedicationYes = state?.NextMedicationYes?.ToString("HH:mm");
        if (state?.NextMedicationYes != null)
            tooltip = $"Prise possible à partir de {nextMedicationYes}";
        if ((state?.NumberMedication ?? 0) > 0)
            tooltip +=
                $"{(tooltip != "" ? "<br/><br/>" : "")}{state!.NumberMedication} prise{(state.NumberMedication > 1 ? "s" : "")} de macrogol en 24h";
        return tooltip;
    }

    private static TimeProgressBar GetProgressBarMycostatine(List<MedicationState> states) {
        MedicationState? state = states.Find(s => s.DrugId == DrugId.Mycostatine);
        return new TimeProgressBar {
            DrugId = (int)DrugId.Mycostatine,
            Visible = GetMedicationStateVisible(state, states),
            Caption = "Mycostatine",
            Tooltip = GetToolTipMycostatine(state),
            Opinion = state?.Opinion.ToString().ToLower() ?? MedicationOpinion.Yes.ToString().ToLower(),
            CurrentValue = GetDuration(state?.LastMedicationNo, DateTime.Now),
            MaxValue = (int)Math.Ceiling(GetDuration(state?.LastMedicationNo, state?.NextMedicationYes)),
            NumberMedication = state?.NumberMedication ?? 0
        };
    }

    private static string GetToolTipMycostatine(MedicationState? state) {
        string tooltip = "";
        string? nextMedicationYes = state?.NextMedicationYes?.ToString("HH:mm");
        if (state?.NextMedicationYes != null)
            tooltip = $"Prise possible à partir de {nextMedicationYes}";
        if ((state?.NumberMedication ?? 0) > 0)
            tooltip +=
                $"{(tooltip != "" ? "<br/><br/>" : "")}{state!.NumberMedication} prise{(state.NumberMedication > 1 ? "s" : "")} de mycostatine en 24h";
        return tooltip;
    }

    private static TimeProgressBar GetProgressBarTardyferon(List<MedicationState> states) {
        MedicationState? state = states.Find(s => s.DrugId == DrugId.Tardyferon);
        return new TimeProgressBar {
            DrugId = (int)DrugId.Tardyferon,
            Visible = GetMedicationStateVisible(state, states),
            Caption = "Tardyferon",
            Tooltip = GetToolTipTardyferon(state),
            Opinion = state?.Opinion.ToString().ToLower() ?? MedicationOpinion.Yes.ToString().ToLower(),
            CurrentValue = GetDuration(state?.LastMedicationNo, DateTime.Now),
            MaxValue = (int)Math.Ceiling(GetDuration(state?.LastMedicationNo, state?.NextMedicationYes)),
            NumberMedication = state?.NumberMedication ?? 0
        };
    }

    private static string GetToolTipTardyferon(MedicationState? state) {
        string tooltip = "";
        string? nextMedicationYes = state?.NextMedicationYes?.ToString("HH:mm");
        if (state?.NextMedicationYes != null)
            tooltip = $"Prise possible à partir de {nextMedicationYes}";
        if ((state?.NumberMedication ?? 0) > 0)
            tooltip +=
                $"{(tooltip != "" ? "<br/><br/>" : "")}{state!.NumberMedication} prise{(state.NumberMedication > 1 ? "s" : "")} de tardyferon en 20h";
        return tooltip;
    }

    private List<MedicationViewModel> GetMedications(IEnumerable<Medication> medications) {
        DateTime today = DateTime.Today;
        return medications.GroupBy(m => m.DateTime.Date)
                          .Select(group => new MedicationViewModel {
                                      Date = group.Key.ToString("dd/MM"),
                                      IsToday = group.Key == today,
                                      Details = group.Select(d => new MedicationDetailViewModel {
                                                                 Id = d.Id,
                                                                 Drug = _drugs.Find(dr => dr.Id == d.DrugId)?.Name
                                                                        ?? "",
                                                                 Hour = d.DateTime.ToString("HH:mm")
                                                             })
                                                     .ToList()
                                  })
                          .ToList();
    }

    /// <summary>
    /// Returns a mapping of DrugId → whether the drug can NOT be taken right now.
    /// A drug is "can not" if ANY progress bar that covers it has Opinion == "no".
    /// </summary>
    private static Dictionary<int, bool> GetDrugCanNotBeTaken(List<Drug> drugs, List<TimeProgressBar> progressBars) {
        var result = new Dictionary<int, bool>();
        foreach (var drug in drugs) {
            bool canNot = progressBars.Where(bar => IsDrugCoveredByProgressBar(drug.Id, bar.DrugId)).Any(bar => bar.Opinion == "no");
            result[drug.Id] = canNot;
        }
        return result;
    }

    /// <summary>
    /// Determines whether a DrugId is covered by a given progress bar's DrugId.
    /// For example, the "Doliprane" bar (DrugId.Doliprane) covers all paracetamol drugs.
    /// The "Humex" bar covers Humex, HumexJour, HumexNuit.
    /// </summary>
    private static bool IsDrugCoveredByProgressBar(int drugId, int? progressBarDrugId) {
        if (progressBarDrugId == null)
            return true; // "Tous" covers everything

        switch ((DrugId)progressBarDrugId) {
            // The "Doliprane" bar covers all paracetamol-based drugs
            case DrugId.Doliprane:
                return drugId is (int)DrugId.Doliprane or (int)DrugId.CoDoliprane or (int)DrugId.Humex or (int)DrugId.HumexJour
                    or (int)DrugId.HumexNuit or (int)DrugId.AspegicNourrissons;
            // The "Humex" bar covers Humex variants
            case DrugId.Humex:  return drugId is (int)DrugId.Humex or (int)DrugId.HumexJour or (int)DrugId.HumexNuit;
            // The "Smecta" bar covers Diosmectite
            case DrugId.Smecta: return drugId is (int)DrugId.Smecta or (int)DrugId.Diosmectite;
            // All other bars are 1:1
            default:            return drugId == progressBarDrugId;
        }
    }

    private static bool GetMedicationStateVisible(MedicationState? state, List<MedicationState> states) {
        MedicationState allState = states.Single(s => s.DrugId == null);
        if ((state?.NumberMedication ?? 0) > 0)
            return true;
        if ((state?.Opinion ?? MedicationOpinion.Yes) == MedicationOpinion.Yes)
            return false;
        if (allState.Opinion == MedicationOpinion.Yes)
            return true;
        return (state!.NextMedicationYes!.Value - allState.NextMedicationYes!.Value).TotalMinutes != 0;
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
