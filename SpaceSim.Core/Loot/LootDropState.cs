using System.Numerics;

namespace SpaceSim.Core.Loot;

/// <summary>Authoritative world item. Its position is fixed in the local encounter until collected.</summary>
public sealed record LootDropState(int DropId, LootDropType Type, Vector3 Position, int Value);