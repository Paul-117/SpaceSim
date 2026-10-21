using System.Numerics;
using SpaceSim.Core.Ships;
using SpaceSim.Core.Targets;
using SpaceSim.Core.Weapons;
using SpaceSim.Core.Navigation;
using SpaceSim.Core.Combat;
using SpaceSim.Core.AI;
using SpaceSim.Core.Generation;
using SpaceSim.Core.Inventory;

namespace SpaceSim.Core.Simulation;

public sealed class WorldState
{
    /// <summary>
    /// Player funds are authoritative simulation state. Economy systems can change this value later;
    /// a fresh game always starts with the configured prototype balance of 100 credits.
    /// </summary>
    public int Credits { get; internal set; } = 100;
    /// <summary>Consumable cargo retained across encounters and available to authorised repair commands.</summary>
    public InventoryState Inventory { get; } = new();
    public ShipState Ship { get; }
    /// <summary>The installed player flight computer. It governs only automated commands.</summary>
    public BoardComputerProfile PlayerBoardComputer { get; }
    /// <summary>Combat doctrine used by the player autopilot for the installed loadout.</summary>
    public ShipSubclass PlayerSubclass { get; }
    /// <summary>Installed passive sensor package used by the player loadout display.</summary>
    public EnemySensorDefinition PlayerSensor { get; }
    public LanceState Lance { get; } = new();
    public LanceAimState LanceAim { get; } = new();
    public Vector3 LanceDirection => LanceAimSystem.GetDirection(Ship.Forward, LanceAim.YawOffsetDegrees);
    public WarpDriveState WarpDrive { get; } = new();
    public HyperspacePhase HyperspacePhase { get; internal set; }
    public bool IsPlayerInRealSpace => HyperspacePhase == HyperspacePhase.RealSpace;
    public bool IsPlayerInHyperspace => !IsPlayerInRealSpace;
    public int? HyperspaceOriginEncounterId { get; internal set; }
    public IReadOnlyList<EncounterState> Encounters { get; }
    public EncounterState CurrentEncounter { get; internal set; }
    internal List<TargetState> MutableTargets => CurrentEncounter.MutableTargets;
    public IReadOnlyList<TargetState> Targets => CurrentEncounter.Targets;
    public int HitCount { get; internal set; }
    public GameState GameState { get; internal set; } = GameState.Running;
    public IEnumerable<EnemyShipState> CurrentEnemies => CurrentEncounter.Enemies.Where(enemy => !enemy.IsDestroyed);
    /// <summary>Bridge accessibility option; disabling it makes all active local contacts visible without Sensorium confirmation.</summary>
    public bool RequireSensoriumConfirmationForBridgeContacts { get; set; } = true;
    /// <summary>Sensorium-confirmed enemies available to bridge UI and controls.</summary>
    public IEnumerable<EnemyShipState> VisibleEnemies => CurrentEnemies
        .Where(enemy => !RequireSensoriumConfirmationForBridgeContacts ||
                        CurrentEncounter.IsBridgeContactVisible(enemy.EnemyId));
    /// <summary>Convenience access to the first active enemy; use CurrentEnemies for encounter logic.</summary>
    public EnemyShipState? CurrentEnemy => CurrentEnemies.FirstOrDefault();
    public long Tick { get; internal set; }
    /// <summary>Elapsed local time for the selected encounter; hyperspace travel never advances it.</summary>
    public double TimeSeconds => CurrentEncounter.TimeSeconds;

    internal WorldState(ShipState ship, EncounterState[] encounters, BoardComputerProfile? playerBoardComputer = null,
        ShipSubclass playerSubclass = ShipSubclass.Patrol, EnemySensorDefinition? playerSensor = null)
    {
        Ship = ship;
        PlayerBoardComputer = playerBoardComputer ?? BoardComputerProfile.StandardMk3;
        PlayerBoardComputer.Validate();
        PlayerSubclass = playerSubclass;
        PlayerSensor = playerSensor ?? EnemySensorDefinitions.ArgusS200;
        Encounters = Array.AsReadOnly(encounters);
        CurrentEncounter = encounters[0];
    }
}
