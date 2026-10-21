namespace SpaceSim.Core.Navigation;

/// <summary>Services currently offered by a neutral station market.</summary>
public enum ShopService
{
    HullRepair,
    FuelRefill,
    RepairKit
}

/// <summary>Small central catalogue so UI prices cannot define gameplay costs.</summary>
public static class ShopServices
{
    public const int HullRepairCost = 1;
    public const int FuelRefillCost = 2;
    public const int RepairKitCost = 15;

    public static int CostOf(ShopService service) => service switch
    {
        ShopService.HullRepair => HullRepairCost,
        ShopService.FuelRefill => FuelRefillCost,
        ShopService.RepairKit => RepairKitCost,
        _ => throw new ArgumentOutOfRangeException(nameof(service), service, null)
    };
    public static bool TryParse(string text, out ShopService service)
    {
        string normalized = string.Join(' ', text.Trim().ToUpperInvariant()
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        service = normalized switch
        {
            "REPAIR KIT" or "REPAIRKITS" => ShopService.RepairKit,
            "FUEL" or "FUEL REFILL" => ShopService.FuelRefill,
            "HULL REPAIR" or "HULL" => ShopService.HullRepair,
            _ => default
        };
        return normalized is "REPAIR KIT" or "REPAIRKITS" or "FUEL" or "FUEL REFILL" or "HULL REPAIR" or "HULL";
    }

}

/// <summary>Result returned by the authoritative simulation after one shop request.</summary>
public readonly record struct ShopPurchaseResult(bool Succeeded, string Message);
