using ItsMyDoliprane.Business.Medications;
using Microsoft.Extensions.DependencyInjection;

namespace ItsMyDoliprane.Business.Extensions;

public static class ServiceCollectionExtension
{
    public static void AddDolipraneBusiness(this IServiceCollection serviceCollection) {
        serviceCollection.AddTransient<MedicationDoliprane>();
        serviceCollection.AddTransient<MedicationHumex>();
        serviceCollection.AddTransient<MedicationAntibiotique>();
        serviceCollection.AddTransient<MedicationSmecta>();
        serviceCollection.AddTransient<MedicationAllDrug>();
        serviceCollection.AddTransient<MedicationIbuprofene>();
        serviceCollection.AddTransient<MedicationTopalgic>();
        serviceCollection.AddTransient<MedicationProbiotique>();
        serviceCollection.AddTransient<MedicationImmodiumCaps>();
        serviceCollection.AddTransient<MedicationProvames>();
        serviceCollection.AddTransient<MedicationAspegicNourrissons>();
        serviceCollection.AddTransient<MedicationProgestan>();
        serviceCollection.AddTransient<MedicationGavisconNourrissons>();
        serviceCollection.AddTransient<MedicationMacrogol>();
        serviceCollection.AddTransient<MedicationMycostatine>();
        serviceCollection.AddTransient<MedicationTardyferon>();
    }
}
