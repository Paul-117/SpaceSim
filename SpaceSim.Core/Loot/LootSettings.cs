namespace SpaceSim.Core.Loot;

/// <summary>Tunable salvage rules. Values are deliberately simple during the first loot iteration.</summary>
public sealed record LootSettings
{
    /// <summary>Centre-to-centre distance at which a drop is automatically collected.</summary>
    public float PickupRangeMeters { get; init; } = 30f;
    /// <summary>Inclusive maximum resource value; a money or fuel drop may contain 0 through this value.</summary>
    public int MaximumResourceValue { get; init; } = 10;

    internal void Validate()
    {
        if (!float.IsFinite(PickupRangeMeters) || PickupRangeMeters <= 0f)
            throw new ArgumentOutOfRangeException(nameof(PickupRangeMeters));
        if (MaximumResourceValue < 0)
            throw new ArgumentOutOfRangeException(nameof(MaximumResourceValue));
    }
}