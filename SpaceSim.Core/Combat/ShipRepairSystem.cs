namespace SpaceSim.Core.Combat;

/// <summary>Named repair targets accepted by the command console and other future repair interfaces.</summary>
public enum ShipRepairTarget
{
    Armarium,
    Shields,
    Voltarium,
    Sensorium,
    MainBooster,
    ReverseBooster,
    PortThruster,
    StarboardThruster
}

public readonly record struct SystemRepairResult(bool Succeeded, string Message);

/// <summary>Consumes one carried repair kit to restore one damaged ship subsystem.</summary>
public static class ShipRepairSystem
{
    public static SystemRepairResult TryRepair(SpaceSim.Core.Ships.ShipState ship, SpaceSim.Core.Inventory.InventoryState inventory, ShipRepairTarget target)
    {
        ArgumentNullException.ThrowIfNull(ship);
        ArgumentNullException.ThrowIfNull(inventory);
        ShipSubsystem subsystem = Map(target);
        float condition = ship.Systems.Get(subsystem);
        string name = DisplayName(target);
        if (condition >= .999f) return new(false, $"REPAIR NOT REQUIRED{Environment.NewLine}{name} IS INTACT");
        if (inventory.RepairKitCount <= 0) return new(false, "REPAIR KIT REQUIRED");

        ship.Systems.Set(subsystem, 1f);
        inventory.RepairKitCount--;
        return new(true, $"REPAIR COMPLETE{Environment.NewLine}{name} RESTORED{Environment.NewLine}REMAINING REPAIR KITS: {inventory.RepairKitCount}");
    }

    public static string DisplayName(ShipRepairTarget target) => target switch
    {
        ShipRepairTarget.Armarium => "ARMARIUM",
        ShipRepairTarget.Shields => "SHIELDS",
        ShipRepairTarget.Voltarium => "VOLTARIUM",
        ShipRepairTarget.Sensorium => "SENSORIUM",
        ShipRepairTarget.MainBooster => "MAIN BOOSTER",
        ShipRepairTarget.ReverseBooster => "REVERSE BOOSTER",
        ShipRepairTarget.PortThruster => "PORT THRUSTER",
        ShipRepairTarget.StarboardThruster => "STARBOARD THRUSTER",
        _ => throw new ArgumentOutOfRangeException(nameof(target), target, null)
    };

    private static ShipSubsystem Map(ShipRepairTarget target) => target switch
    {
        ShipRepairTarget.Armarium => ShipSubsystem.Lance,
        ShipRepairTarget.Shields => ShipSubsystem.Shields,
        ShipRepairTarget.Voltarium => ShipSubsystem.Reactor,
        ShipRepairTarget.Sensorium => ShipSubsystem.Sensors,
        ShipRepairTarget.MainBooster => ShipSubsystem.MainBooster,
        ShipRepairTarget.ReverseBooster => ShipSubsystem.ReverseBooster,
        ShipRepairTarget.PortThruster => ShipSubsystem.SideLeft,
        ShipRepairTarget.StarboardThruster => ShipSubsystem.SideRight,
        _ => throw new ArgumentOutOfRangeException(nameof(target), target, null)
    };
}