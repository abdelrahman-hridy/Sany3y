using Sany3y.Api.Models;

namespace Sany3y.Api.Data;

/// <summary>
/// Configuration constants shared with the ML pricing service (ml-service/training/generated_data_v1.py).
/// Category and subcategory codes are seeded into the database and sent verbatim as ML features.
/// </summary>
public static class ServiceCatalog
{
    public static readonly string[] ZoneClasses = ["Class_A", "Class_B", "Class_C"];

    /// <summary>Lower bound multiplier applied to the ML benchmark price.</summary>
    public const decimal MinPriceMultiplier = 0.8m;

    /// <summary>Upper bound multiplier applied to the ML benchmark price.</summary>
    public const decimal MaxPriceMultiplier = 3m;

    public static readonly Dictionary<string, string[]> Categories = new(StringComparer.Ordinal)
    {
        ["Plumbing"] =
        [
            "Fix_Faucet", "Unclog_Sink", "Install_Electric_Heater", "Remove_Electric_Heater",
            "Install_Washing_Machine", "Remove_Washing_Machine", "Install_Filter", "Remove_Filter",
            "Fix_Minor_Leak", "Toilet_Flush_Replace", "Install_Bathroom_Sink", "Install_Toilet_Base",
            "Install_Water_Pump", "Install_Bathroom_Accessories"
        ],
        ["Electricity"] =
        [
            "Fix_Short_Circuit", "Change_Switch_Socket", "Install_Chandelier", "Install_Ceiling_Fan",
            "Install_Exhaust_Fan", "Install_Spotlight", "TV_Mount_Install", "Install_Wall_Fan",
            "Install_Satellite_Dish", "Remove_Satellite_Dish"
        ],
        ["HVAC"] =
        [
            "AC_Clean_And_Wash", "AC_Freon_Refill_1.5", "AC_Freon_Refill_2.25", "AC_Freon_Refill_3",
            "AC_Freon_Refill_5", "AC_Capacitor_Repair", "AC_Single_Install_1.5", "AC_Single_Install_2.25",
            "AC_Single_Install_3", "AC_Single_Install_5", "Dismantle_And_Install_1.5",
            "Dismantle_And_Install_2.25", "Dismantle_And_Install_3", "Dismantle_And_Install_5"
        ],
        ["Carpentry"] =
        [
            "Fix_Door_Lock", "Fix_Door_Hinges", "Trim_Wooden_Door", "Install_Curtains", "Shelves_Install"
        ],
        ["Other_Home_Services"] =
        [
            "Clean_Sofa", "Deep_Clean_Apartment_2Rooms", "Deep_Clean_Apartment_3Rooms"
        ]
    };

    public static bool IsValidCategory(string? code) => code is not null && Categories.ContainsKey(code);

    public static bool IsValidSubCategory(string? categoryCode, string? subCategoryCode) =>
        categoryCode is not null && subCategoryCode is not null &&
        Categories.TryGetValue(categoryCode, out var subs) && subs.Contains(subCategoryCode, StringComparer.Ordinal);

    public static bool IsValidZone(string? zone) => zone is not null && ZoneClasses.Contains(zone, StringComparer.Ordinal);

    public static string Humanize(string code) => code.Replace('_', ' ');

    public static IEnumerable<ServiceCategory> SeedCategories() =>
        Categories.Keys.Select(code => new ServiceCategory { Code = code, Name = Humanize(code) });

    public static IEnumerable<SubCategory> SeedSubCategories() =>
        Categories.SelectMany(pair => pair.Value.Select(code => new SubCategory
        {
            Code = code,
            CategoryCode = pair.Key,
            Name = Humanize(code)
        }));

    public static (decimal Min, decimal Max) PriceBounds(decimal benchmark) =>
        (decimal.Round(benchmark * MinPriceMultiplier, 2, MidpointRounding.AwayFromZero),
         decimal.Round(benchmark * MaxPriceMultiplier, 2, MidpointRounding.AwayFromZero));
}
