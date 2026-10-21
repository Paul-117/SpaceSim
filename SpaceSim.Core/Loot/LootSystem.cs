using System.Numerics;
using SpaceSim.Core.Simulation;

namespace SpaceSim.Core.Loot;

/// <summary>Creates and collects encounter-local salvage without exposing presentation concerns to Core.</summary>
public static class LootSystem
{
    public static LootDropState CreateDrop(int dropId, Vector3 position, Random random, LootSettings settings)
    {
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(settings);
        LootDropType type = (LootDropType)random.Next(0, 3);
        int value = type == LootDropType.RepairKit ? 0 : random.Next(0, settings.MaximumResourceValue + 1);
        return new LootDropState(dropId, type, position, value);
    }

    public static void CollectNearby(WorldState world, SimulationSettings settings, List<SimulationEvent> events)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(settings);
        List<LootDropState> drops = world.CurrentEncounter.MutableLootDrops;
        foreach (LootDropState drop in drops.ToArray())
        {
            if (Vector3.DistanceSquared(world.Ship.Position, drop.Position) > settings.Loot.PickupRangeMeters * settings.Loot.PickupRangeMeters)
                continue;

            Apply(world, drop);
            drops.Remove(drop);
            events.Add(new LootCollected(drop.DropId, drop.Type, drop.Position, drop.Value));
        }
    }

    private static void Apply(WorldState world, LootDropState drop)
    {
        switch (drop.Type)
        {
            case LootDropType.Credits:
                world.Credits += drop.Value;
                break;
            case LootDropType.Fuel:
                world.Ship.Reactor.Fuel = Math.Min(world.Ship.Reactor.FuelCapacity, world.Ship.Reactor.Fuel + drop.Value);
                break;
            case LootDropType.RepairKit:
                world.Inventory.RepairKitCount++;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(drop));
        }
    }
}