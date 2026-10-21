namespace SpaceSim.Core.Inventory;

/// <summary>Authoritative cargo carried by the player ship. New item stacks can be added without changing station code.</summary>
public sealed class InventoryState
{
    public int RepairKitCount { get; internal set; }
}