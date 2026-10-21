using Godot;
using System.Globalization;
using SpaceSim.Core.Ships;
using SpaceSim.Core.Simulation;
using SpaceSim.Core.Navigation;
using SpaceSim.Core.Power;
using SpaceSim.Core.AI;
using SpaceSim.Core.Combat;
using SpaceSim.Core.Generation;
using SpaceSim.Core.Weapons;
using SpaceSim.GodotClient.Input;
using SpaceSim.GodotClient.Rendering;
using SpaceSim.GodotClient.UI;
using SpaceSim.GodotClient.Testing;
using SpaceSim.GodotClient.Audio;
using SpaceSim.GodotClient.Logging;
using SpaceSim.GodotClient.Voice;
using SpaceSim.Stations;
using SpaceSim.Stations.Armarium;
using SpaceSim.Stations.Debug;
using SpaceSim.Stations.Voltarium;
using SpaceSim.Stations.Sensorium;
using SpaceSim.Stations.Commands;
using NVector3 = System.Numerics.Vector3;
using NQuaternion = System.Numerics.Quaternion;

namespace SpaceSim.GodotClient;

public partial class Flight : Node
{
    private const string BridgePreferencesPath = "user://bridge_preferences.cfg";
    private const float NomadSideThrusterLeverArmMeters = 11.53f;
    private Simulation _simulation = null!;
    private readonly KeyboardShipControl _keyboard = new();
    private readonly ArenaView _arena = new();
    private readonly ShipView _ship = new();
    private readonly Dictionary<int, EnemyShipView> _enemyShips = new();
    private readonly Camera2D _camera = new();
    private readonly Starfield _stars = new();
    private readonly FlightHud _hud = new();
    private readonly ThrusterStatusPanel _thrusterPanel = new();
    private BridgeUi _bridgeUi = null!;
    private LoadoutUi _loadoutUi = null!;
    private ShopUi _shopUi = null!;
    private readonly StarMap _starMap = new();
    private readonly MainMenuOverlay _mainMenu = new();
    private readonly GameOverOverlay _gameOver = new();
    private readonly SoundEffects _sounds = new();
    private readonly VoiceCommandRecorder _voiceCommandRecorder = new();
    private readonly LocalIntentService _localIntentService = new();
    private readonly PiperNotificationSpeechService _notificationSpeech = new();
    private readonly ArmariumCommandBuffer _armariumCommands = new();
    private readonly VoltariumCommandBuffer _voltariumCommands = new();
    private readonly SensoriumCommandBuffer _sensoriumCommands = new();
    private readonly CommandConsoleCommandBuffer _commandConsoleCommands = new();
    private StationServer? _stationServer;
    private NavigationCommand _pendingNavigation;
    private NVector3 _previousPosition;
    private NQuaternion _previousRotation;
    private ShipCommand _lastCommand;
    private bool _smokeTest;
    private bool _warpSmokeTest;
    private bool _enemySmokeTest;
    private int _enemyGameOverFrames;
    private bool _enemySmokeRestarted;
    private WarpSmokeScenario? _warpScenario;
    private bool _smokeSawShot;
    private bool _smokeSawHit;
    private bool _powerSmokeAdjusted;
    private float _visualTime;
    private string? _capturePath;
    private bool _capturing;
    private float _cameraZoom = 1f;
    private bool _freeCameraMode;
    private Vector2 _freeCameraPosition;
    private int? _selectedEnemyId;
    private AutopilotController? _autopilot;
    private int? _autopilotTargetId;
    private long _armariumTargetHitSequence;
    private float _armariumLastTargetHitBearingDegrees;
    private Vector2? _hyperspaceEntryPoint;
    private HyperspacePhase _lastHyperspacePhase;
    private bool _sensoriumEnabled = true;
    private bool _quickStartEnabled;
    private bool _starMapRevealed;
    private bool _voiceInputEnabled = true;
    private bool _voiceOutputEnabled = true;
    private bool _startDuelDirect;
    private bool _duelMode;
    private bool _shootingRangeMode;
    private bool _duelFinished;
    private EnemyShipClass _duelEnemyShipClass = EnemyShipClass.Corvette;
    private DuelShipSelection? _duelPlayerLoadout;
    private DuelShipSelection? _duelEnemyLoadout;
    private DuelAiLogger? _duelLogger;
    private BoosterConfiguration _boosterConfiguration = BoosterConfiguration.Default;
    private bool _notificationStateInitialized;
    private bool _wasAutopilotActive;
    private bool _wasWarpDriveReady;
    private bool _wasShieldFull;
    private bool _wasShieldRebooting;
    private bool _wasShopInDockingRange;
    private readonly HashSet<int> _knownBridgeContactIds = [];
    private string? _pendingVoiceCommand;
    private string? _pendingVoiceTranscript;
    private float? _pendingReactorCompletionLevel;

    public override void _Ready()
    {
        Engine.PhysicsTicksPerSecond = SimulationSettings.TickRate;
        _smokeTest = OS.GetCmdlineUserArgs().Contains("--smoke-test");
        _warpSmokeTest = OS.GetCmdlineUserArgs().Contains("--warp-smoke-test");
        _enemySmokeTest = OS.GetCmdlineUserArgs().Contains("--enemy-smoke-test");
        _startDuelDirect = OS.GetCmdlineUserArgs().Contains("--duel");
        _capturePath = OS.GetCmdlineUserArgs().FirstOrDefault(arg => arg.StartsWith("--capture="))?[10..];
        _quickStartEnabled = LoadQuickStartEnabled();
        _starMapRevealed = LoadStarMapRevealed();
        _voiceInputEnabled = LoadVoiceInputEnabled();
        _voiceOutputEnabled = LoadVoiceOutputEnabled();
        _boosterConfiguration = LoadBoosterConfiguration();
        _duelMode = _startDuelDirect;
        _simulation = !_smokeTest && !_warpSmokeTest && !_enemySmokeTest && _startDuelDirect
            ? CreateDuelSimulation()
            : !_smokeTest && !_warpSmokeTest && !_enemySmokeTest && _quickStartEnabled
                ? CreateQuickStartSimulation()
                : CreateSimulation();
        _bridgeUi = GD.Load<PackedScene>("res://UI/Bridge/BridgeUI.tscn").Instantiate<BridgeUi>();
        _loadoutUi = GD.Load<PackedScene>("res://UI/Loadout/LoadoutUI.tscn").Instantiate<LoadoutUi>();
        _shopUi = GD.Load<PackedScene>("res://UI/Shop/ShopUI.tscn").Instantiate<ShopUi>();
        _sensoriumEnabled = LoadSensoriumEnabled();
        _keyboard.MainThrottleRiseSeconds = _simulation.Settings.Power.BridgeMainThrottleRiseSeconds;
        _keyboard.MainThrottleFallSeconds = _simulation.Settings.Power.BridgeMainThrottleFallSeconds;
        BindWorld();
        InitializeNotificationState();
        _previousPosition = _simulation.World.Ship.Position;
        _previousRotation = _simulation.World.Ship.Rotation;
        _hud.WarpMapRequested += () =>
        {
            if (!_duelMode) _pendingNavigation = new NavigationCommand(EnterHyperspace: true);
        };
        _hud.HyperspaceJumpRequested += ConfirmHyperspaceEntry;
        _bridgeUi.WarpMapRequested += () =>
        {
            if (!_duelMode) _pendingNavigation = new NavigationCommand(EnterHyperspace: true);
        };
        _starMap.JumpRequested += id => _pendingNavigation = new NavigationCommand(id);
        _mainMenu.SensoriumEnabled = _sensoriumEnabled;
        _mainMenu.SensoriumEnabledChanged += SetSensoriumEnabled;
        _mainMenu.QuickStartEnabled = _quickStartEnabled;
        _mainMenu.QuickStartEnabledChanged += SetQuickStartEnabled;
        _mainMenu.StarMapRevealed = _starMapRevealed;
        _mainMenu.StarMapRevealedChanged += SetStarMapRevealed;
        _mainMenu.VoiceInputEnabled = _voiceInputEnabled;
        _mainMenu.VoiceInputEnabledChanged += SetVoiceInputEnabled;
        _mainMenu.VoiceOutputEnabled = _voiceOutputEnabled;
        _mainMenu.VoiceOutputEnabledChanged += SetVoiceOutputEnabled;
        _mainMenu.BoosterConfiguration = _boosterConfiguration;
        _mainMenu.BoosterConfigurationChanged += SetBoosterConfiguration;
        _mainMenu.StartRequested += StartFromMainMenu;
        _mainMenu.ShootingRangeRequested += StartShootingRange;
        _mainMenu.DuelRequested += StartDuel;
        _mainMenu.ResumeRequested += ResumeGame;
        _mainMenu.MainMenuRequested += ReturnToMainMenu;
        _mainMenu.QuitRequested += () => GetTree().Quit();
        _gameOver.MainMenuRequested += ReturnToMainMenu;
        // A direct encounter restart used to rebuild a partially disposed mode and could crash.
        // Use the same clean lifecycle as a fresh application start instead.
        _gameOver.RestartRequested += ReturnToMainMenu;
        _gameOver.QuitRequested += () => GetTree().Quit();
        var backdrop = new CanvasLayer { Layer = -10 };
        AddChild(backdrop);
        backdrop.AddChild(_stars);
        AddChild(_arena);
        AddChild(_ship);
        _ship.ZIndex = 2;
        AddChild(_camera);
        _camera.Enabled = true;
        AddChild(_sounds);
        _voiceCommandRecorder.StatusChanged += UpdateVoiceCommandStatus;
        _voiceCommandRecorder.TranscriptionCompleted += HandleVoiceTranscription;
        AddChild(_voiceCommandRecorder);
        AddChild(_notificationSpeech);
        var cockpit = new CanvasLayer { Layer = 10 };
        AddChild(cockpit);
        cockpit.AddChild(_hud);
        cockpit.AddChild(_thrusterPanel);
        cockpit.AddChild(_bridgeUi);
        cockpit.AddChild(_loadoutUi);
        cockpit.AddChild(_shopUi);
        cockpit.AddChild(_starMap);
        cockpit.AddChild(_gameOver);
        cockpit.AddChild(_mainMenu);
        StartStationServer();
        _lastHyperspacePhase = _simulation.World.HyperspacePhase;
        StartDuelLogIfNeeded();
        if (!_smokeTest && !_warpSmokeTest && !_enemySmokeTest && !_quickStartEnabled && !_startDuelDirect)
            _mainMenu.ShowMain();
        if (_warpSmokeTest) _warpScenario = new WarpSmokeScenario(_simulation.World, _hud, _starMap);
        GD.Print("SpaceSim " + ProjectSettings.GetSetting("application/config/version", "2.4.0").AsString() +
            " | Core 60 Hz | Armarium, Voltarium and Sensorium station server enabled");
    }

    private Simulation CreateSimulation()
    {
        if (_enemySmokeTest)
            return new Simulation(new SimulationSettings { TargetCount = 0, EncounterTwoTargetCount = 0 },
                enemyInitial: new ShipInitialState(new NVector3(900, 0, 0), YawRadians: MathF.PI / 2));
        int testTargetCount = _warpSmokeTest ? 10 : 1;
        return _smokeTest || _warpSmokeTest
            ? new Simulation(new SimulationSettings { TargetCount = testTargetCount },
                initialTargets: Enumerable.Range(0, testTargetCount).Select(i =>
                    i == 0 ? new NVector3(0, 0, -300) : new NVector3(200 + 40 * i, 0, 200)), spawnEnemy: false,
                shootingRangeMode: true)
            : new Simulation(CreateGameplaySettings(startInHyperspace: true), randomSeed: Random.Shared.Next());
    }

    private Simulation CreateQuickStartSimulation()
    {
        var simulation = new Simulation(CreateGameplaySettings(startInHyperspace: true), randomSeed: Random.Shared.Next());
        int enemyEncounterId = simulation.World.Encounters.First(encounter => encounter.Enemies.Any()).Id;
        simulation.Step(default, new NavigationCommand(QuickStartEncounterId: enemyEncounterId, QuickStartDistanceMeters: 3_000f));
        return simulation;
    }

    private Simulation CreateShootingRangeSimulation()
    {
        var settings = CreateGameplaySettings(startInHyperspace: false);
        return new Simulation(settings, randomSeed: Random.Shared.Next(), spawnEnemy: false, shootingRangeMode: true);
    }

    private Simulation CreateDuelSimulation()
    {
        var random = new Random(unchecked((int)Time.GetTicksMsec()));
        float separationBearing = (float)(random.NextDouble() * MathF.Tau);
        float playerCourse = (float)(random.NextDouble() * MathF.Tau);
        float enemyCourse = (float)(random.NextDouble() * MathF.Tau);
        ShipInitialState player = new(NVector3.Zero, CourseVector(playerCourse) * (float)(random.NextDouble() * 100d), -playerCourse);
        ShipInitialState enemy = new(CourseVector(separationBearing) * 2_000f,
            CourseVector(enemyCourse) * (float)(random.NextDouble() * 100d), -enemyCourse);
        var settings = new SimulationSettings
        {
            TargetCount = 0,
            EncounterTwoTargetCount = 0,
            EncounterThreeTargetCount = 0,
            EncounterFourTargetCount = 0,
            Power = new PowerSettings { ReactorSimulationEnabled = false },
            Hull = new HullSettings { EnableSubsystemDamage = false },
            EnemyExplosion = new EnemyExplosionSettings { Enabled = false }
        };
        ApplyBoosterConfiguration(settings, _boosterConfiguration);
        GeneratedShipLoadout? playerLoadout = _duelPlayerLoadout?.Loadout;
        GeneratedShipLoadout? enemyLoadout = _duelEnemyLoadout?.Loadout;
        return new Simulation(settings, player, random.Next(), enemyInitial: enemy, duelMode: true,
            duelAiModel: EnemyAiModel.Kestrel, playerTuning: playerLoadout?.Tuning, enemyTuning: enemyLoadout?.Tuning,
            playerBoardComputer: playerLoadout?.BoardComputer, playerSubclass: playerLoadout?.Subclass ?? ShipSubclass.Patrol,
            duelBoardComputer: enemyLoadout?.BoardComputer, duelEnemyShipClass: enemyLoadout?.ShipClass ?? _duelEnemyShipClass,
            duelPlayerMassKg: playerLoadout?.Hull.MassKg, duelPlayerMaximumHull: playerLoadout?.Hull.MaximumHull,
            duelEnemyLoadout: enemyLoadout, duelEnemyName: _duelEnemyLoadout?.Name,
            playerSensor: playerLoadout?.Sensor);
    }

    private static NVector3 CourseVector(float course) => new(MathF.Sin(course), 0f, -MathF.Cos(course));

    private SimulationSettings CreateGameplaySettings(bool startInHyperspace) =>
        CreateGameplaySettings(_boosterConfiguration, startInHyperspace);

    private static SimulationSettings CreateGameplaySettings(BoosterConfiguration configuration, bool startInHyperspace)
    {
        var settings = new SimulationSettings { StartInHyperspace = startInHyperspace };
        ApplyBoosterConfiguration(settings, configuration);
        return settings;
    }

    private static void ApplyBoosterConfiguration(SimulationSettings settings, BoosterConfiguration configuration)
    {
        BoosterConfiguration value = configuration.Clamp();
        settings.MainThrustNewtons = value.MainBoosterKilonewtons * 1_000f;
        settings.ReverseThrustNewtons = value.ReverseBoosterKilonewtons * 1_000f;
        settings.YawTorqueNewtonMeters = value.SideBoosterKilonewtons * 1_000f * NomadSideThrusterLeverArmMeters;
        settings.MaximumYawAngularVelocityRadiansPerSecond = value.MaximumRotationDegreesPerSecond * MathF.PI / 180f;
        settings.MaximumNominalSpeedMetersPerSecond = value.MaximumForwardSpeedMetersPerSecond;
        settings.MaximumReverseSpeedMetersPerSecond = value.MaximumReverseSpeedMetersPerSecond;
        settings.Power.BridgeMainThrottleRiseSeconds = value.MainRampUpSeconds;
    }

    private void BindWorld()
    {
        _simulation.World.RequireSensoriumConfirmationForBridgeContacts = !_duelMode && _sensoriumEnabled;
        _arena.World = _simulation.World;
        _hud.World = _simulation.World;
        _hud.Settings = _simulation.Settings;
        _thrusterPanel.World = _simulation.World;
        _bridgeUi.World = _simulation.World;
        _loadoutUi.World = _simulation.World;
        _shopUi.World = _simulation.World;
        _shopUi.GameSimulation = _simulation;
        _starMap.World = _simulation.World;
        _starMap.RevealAllPoints = _starMapRevealed;
    }

    private void InitializeNotificationState()
    {
        _wasAutopilotActive = _autopilot is not null;
        _wasWarpDriveReady = _simulation.World.WarpDrive.IsReady;
        _wasShieldFull = IsShieldFull();
        _wasShieldRebooting = _simulation.World.Ship.Shield.IsRebooting;
        _wasShopInDockingRange = IsShopInDockingRange();
        _pendingReactorCompletionLevel = null;
        _knownBridgeContactIds.Clear();
        _notificationSpeech.Clear();
        if (_simulation.World.IsPlayerInRealSpace && _sensoriumEnabled && !_duelMode)
            _knownBridgeContactIds.UnionWith(_simulation.World.VisibleEnemies.Select(enemy => enemy.EnemyId));
        _notificationStateInitialized = true;
    }

    /// <summary>
    /// Adapts authoritative simulation events and state transitions to the presentation-only
    /// Bridge queue. It never changes the simulation state or station commands.
    /// </summary>
    private void ProcessBridgeNotifications(SensoriumCommand sensoriumCommand)
    {
        if (!_notificationStateInitialized) return;

        foreach (SimulationEvent item in _simulation.Events)
        {
            switch (item)
            {
                case SubsystemDamaged { TargetOwner: WeaponOwner.Player, Subsystem: ShipSubsystem.Reactor }:
                    Notify(BridgeNotificationStation.Voltarium, "REACTOR DAMAGED", BridgeNotificationSeverity.Critical);
                    break;
                case SubsystemDamaged { TargetOwner: WeaponOwner.Player, Subsystem: ShipSubsystem.Lance }:
                    Notify(BridgeNotificationStation.Armarium, "WEAPON SYSTEM DAMAGED", BridgeNotificationSeverity.Warning);
                    break;
                case SubsystemDisabled { TargetOwner: WeaponOwner.Player, Subsystem: ShipSubsystem.Lance }:
                    Notify(BridgeNotificationStation.Armarium, "LANCE OFFLINE", BridgeNotificationSeverity.Critical);
                    break;
                case ShieldDepleted { TargetOwner: WeaponOwner.Player }:
                    Notify(BridgeNotificationStation.Shields, "SHIELDS COLLAPSED", BridgeNotificationSeverity.Critical);
                    Notify(BridgeNotificationStation.Shields, "SHIELD REBOOT STARTED", BridgeNotificationSeverity.Warning);
                    break;
                case LootCollected { Type: SpaceSim.Core.Loot.LootDropType.Credits } collected:
                    Notify(BridgeNotificationStation.Bridge, $"SALVAGE: +{collected.Value} CREDITS", BridgeNotificationSeverity.InfoGood);
                    break;
                case LootCollected { Type: SpaceSim.Core.Loot.LootDropType.Fuel } collected:
                    Notify(BridgeNotificationStation.Voltarium, $"SALVAGE: +{collected.Value} FUEL", BridgeNotificationSeverity.InfoGood);
                    break;
                case LootCollected { Type: SpaceSim.Core.Loot.LootDropType.RepairKit }:
                    Notify(BridgeNotificationStation.Bridge, "SALVAGE: REPAIR KIT STORED", BridgeNotificationSeverity.InfoGood);
                    break;
                case EnteredHyperspace:
                case EncounterChanged:
                    // Contacts belong to an encounter. Re-entry must not report every old
                    // contact as "lost" after the player has left local space.
                    _knownBridgeContactIds.Clear();
                    _notificationSpeech.Clear();
                    break;
            }
        }

        bool autopilotActive = _autopilot is not null;
        if (autopilotActive != _wasAutopilotActive)
            Notify(BridgeNotificationStation.Bridge,
                autopilotActive ? "AUTOPILOT ENGAGED" : "AUTOPILOT DISENGAGED",
                BridgeNotificationSeverity.InfoNeutral);
        _wasAutopilotActive = autopilotActive;

        bool warpReady = _simulation.World.WarpDrive.IsReady;
        if (warpReady && !_wasWarpDriveReady)
            Notify(BridgeNotificationStation.Bridge, "WARP DRIVE READY", BridgeNotificationSeverity.InfoGood);
        _wasWarpDriveReady = warpReady;

        bool shieldFull = IsShieldFull();
        if (shieldFull && !_wasShieldFull)
            Notify(BridgeNotificationStation.Shields, "SHIELDS CHARGED", BridgeNotificationSeverity.InfoGood);
        _wasShieldFull = shieldFull;

        bool shieldRebooting = _simulation.World.Ship.Shield.IsRebooting;
        if (!shieldRebooting && _wasShieldRebooting)
            Notify(BridgeNotificationStation.Shields, "SHIELD REBOOT COMPLETE", BridgeNotificationSeverity.InfoGood);
        _wasShieldRebooting = shieldRebooting;

        ProcessReactorCommandConfirmation();
        ProcessSensoriumNotifications(sensoriumCommand);
    }

    /// <summary>
    /// A Bridge reactor command is only confirmed after the physical ramp has reached its requested level.
    /// A newer Voltarium change supersedes the outstanding confirmation.
    /// </summary>
    private void ProcessReactorCommandConfirmation()
    {
        if (_pendingReactorCompletionLevel is not float requestedLevel) return;

        var reactor = _simulation.World.Ship.Reactor;
        const float tolerance = .05f;
        if (MathF.Abs(reactor.TargetOperatingLevelPercent - requestedLevel) > tolerance)
        {
            _pendingReactorCompletionLevel = null;
            return;
        }

        if (MathF.Abs(reactor.OperatingLevelPercent - requestedLevel) > tolerance) return;

        Notify(BridgeNotificationStation.Voltarium, $"REACTOR AT {requestedLevel:0.#}%", BridgeNotificationSeverity.InfoNeutral);
        _pendingReactorCompletionLevel = null;
    }

    private void ProcessSensoriumNotifications(SensoriumCommand sensoriumCommand)
    {
        ProcessShopDockingNotification();
        if (!_sensoriumEnabled || _duelMode) return;

        if (sensoriumCommand.ActiveSonarPing)
            Notify(BridgeNotificationStation.Sensorium, "ACTIVE SONAR ENABLED", BridgeNotificationSeverity.Warning);

        if (sensoriumCommand.ConfirmedEnemyId is int identifiedId)
        {
            EnemyShipState? identified = _simulation.World.CurrentEnemies
                .FirstOrDefault(enemy => enemy.EnemyId == identifiedId);
            if (identified is not null)
                Notify(BridgeNotificationStation.Sensorium, $"CONTACT IDENTIFIED: {identified.Name}",
                    BridgeNotificationSeverity.InfoGood);
        }

        if (!_simulation.World.IsPlayerInRealSpace) return;

        HashSet<int> visibleContactIds = _simulation.World.VisibleEnemies
            .Select(enemy => enemy.EnemyId)
            .ToHashSet();
        foreach (int lostId in _knownBridgeContactIds.Except(visibleContactIds).ToArray())
        {
            Notify(BridgeNotificationStation.Sensorium, "CONTACT LOST", BridgeNotificationSeverity.Warning);
            _knownBridgeContactIds.Remove(lostId);
        }

        foreach (int newId in visibleContactIds.Except(_knownBridgeContactIds))
        {
            Notify(BridgeNotificationStation.Sensorium, "NEW CONTACT DETECTED", BridgeNotificationSeverity.InfoNeutral);
            _knownBridgeContactIds.Add(newId);
        }
    }

    private bool IsShopInDockingRange() =>
        _simulation.World.IsPlayerInRealSpace &&
        _simulation.World.CurrentEncounter.Shop is { } shop &&
        shop.IsInInteractionRange(_simulation.World.Ship.Position);

    private void ProcessShopDockingNotification()
    {
        bool inDockingRange = IsShopInDockingRange();
        // A station broadcasts its own docking beacon. It remains visible even when
        // the optional Sensorium station is disabled, so the player is never left
        // without the 200 m docking cue in the dedicated market encounter.
        if (inDockingRange && !_wasShopInDockingRange && !_duelMode)
            Notify(BridgeNotificationStation.Sensorium, "STATION IN DOCKING RANGE", BridgeNotificationSeverity.InfoNeutral);
        _wasShopInDockingRange = inDockingRange;
    }

    private bool IsShieldFull()
    {
        var shield = _simulation.World.Ship.Shield;
        return shield.CurrentShield >= shield.MaximumShield - .001f;
    }

    private void Notify(BridgeNotificationStation station, string text, BridgeNotificationSeverity severity)
    {
        _bridgeUi.PostNotification(station, text, severity);
        if (_voiceOutputEnabled) _notificationSpeech.Speak(text);
    }

    private void ProcessCommandConsole()
    {
        while (_commandConsoleCommands.TryRead(out string input))
        {
            string command = NormalizeConsoleCommand(input);
            (bool accepted, string message) result = ExecuteConsoleCommand(command);
            bool isVoiceCommand = string.Equals(command, _pendingVoiceCommand, StringComparison.Ordinal);
            string message = isVoiceCommand
                ? $"VOICE '{_pendingVoiceTranscript}' — {result.message}"
                : result.message;
            if (isVoiceCommand)
            {
                _pendingVoiceCommand = null;
                _pendingVoiceTranscript = null;
            }
            _stationServer?.UpdateCommandConsoleState(new CommandConsoleState(command, message, result.accepted,
                _simulation.World.Tick));
        }
    }

    private void UpdateVoiceCommandStatus(string message) =>
        _stationServer?.UpdateCommandConsoleState(new CommandConsoleState("VOICE", message, true, _simulation.World.Tick));

    private async void HandleVoiceTranscription(VoiceTranscriptionResult result)
    {
        if (!_voiceInputEnabled) return;
        if (!result.Success)
        {
            _stationServer?.UpdateCommandConsoleState(new CommandConsoleState("VOICE", result.Message, false,
                _simulation.World.Tick));
            return;
        }

        if (!VoiceCommandNormalizer.TryToCanonicalCommand(result.Transcript, out string command))
        {
            _stationServer?.UpdateCommandConsoleState(new CommandConsoleState("VOICE", "VOICE INTENT ANALYZING…", true,
                _simulation.World.Tick));
            IntentInterpretation interpretation = await _localIntentService.InterpretAsync(result.Transcript);
            if (!interpretation.Resolved || string.IsNullOrWhiteSpace(interpretation.Command))
            {
                _stationServer?.UpdateCommandConsoleState(new CommandConsoleState("VOICE", interpretation.Message, false,
                    _simulation.World.Tick));
                return;
            }
            command = interpretation.Command;
        }

        _pendingVoiceCommand = command;
        _pendingVoiceTranscript = result.Transcript;
        _commandConsoleCommands.Request(command);
        _stationServer?.UpdateCommandConsoleState(new CommandConsoleState(command,
            $"VOICE RECOGNIZED: {result.Transcript}", true, _simulation.World.Tick));
    }

    private (bool accepted, string message) ExecuteConsoleCommand(string command)
    {
        if (command == "SHOP") return BuildShopListing();
        if (command.StartsWith("BUY ", StringComparison.Ordinal)) return BuyShopItem(command[4..]);
        if (command == "LOADOUT") return (true, BuildLoadoutReport());
        if (command == "STATUS") return (true, BuildStatusReport());
        if (command == "INVENTORY") return (true, $"INVENTORY\n\nREPAIR KIT: {_simulation.World.Inventory.RepairKitCount}");
        if (command.StartsWith("REPAIR ", StringComparison.Ordinal)) return RepairSubsystem(command[7..]);
        if (TryDescribeItem(command, out string itemDescription)) return (true, itemDescription);

        if (command == "AUTOPILOT ON")
        {
            if (TryEnableAutopilot(out string message)) return (true, message);
            return (false, message);
        }
        if (command == "AUTOPILOT OFF")
        {
            bool wasActive = _autopilot is not null;
            _autopilot = null;
            _autopilotTargetId = null;
            return (true, wasActive ? "AUTOPILOT DISENGAGED" : "AUTOPILOT ALREADY OFF");
        }
        if (command == "SONAR ON")
        {
            if (!_sensoriumEnabled) return (false, "SENSORIUM DISABLED");
            if (!_simulation.World.IsPlayerInRealSpace) return (false, "SONAR UNAVAILABLE IN HYPERSPACE");
            _sensoriumCommands.RequestActiveSonarPing();
            return (true, "ACTIVE SONAR PING SENT");
        }
        if (command == "SONAR OFF") return (true, "SONAR STANDBY");
        if (command.StartsWith("REACTOR ", StringComparison.Ordinal))
        {
            if (_duelMode || !_simulation.Settings.Power.ReactorSimulationEnabled)
                return (false, "REACTOR CONTROL UNAVAILABLE");
            if (!_simulation.World.IsPlayerInRealSpace) return (false, "REACTOR CONTROL UNAVAILABLE IN HYPERSPACE");

            string value = command[8..].Trim().TrimEnd('%').Replace(',', '.');
            if (!float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float level) ||
                !float.IsFinite(level) || level < 0f || level > 100f)
                return (false, "REACTOR VALUE MUST BE 0-100%");

            _voltariumCommands.SetOperatingLevel(level);
            _pendingReactorCompletionLevel = level;
            return (true, $"REACTOR RAMPING TO {level:0.#}%");
        }
        return (false, "UNKNOWN COMMAND - TRY: SHOP, BUY, LOADOUT, STATUS, INVENTORY, REPAIR, AUTOPILOT, REACTOR, SONAR");
    }

    private (bool accepted, string message) BuildShopListing()
    {
        if (!IsShopInDockingRange()) return (false, "DOCKING RANGE REQUIRED");
        return (true, $"SHOP - STATION MARKET\n\nITEM                 TYPE          PRICE\nREPAIR KIT           CONSUMABLE    {ShopServices.RepairKitCost} CREDITS\nFUEL REFILL          SERVICE       {ShopServices.FuelRefillCost} CREDITS\nHULL REPAIR          SERVICE       {ShopServices.HullRepairCost} CREDITS");
    }

    private (bool accepted, string message) BuyShopItem(string item)
    {
        item = item.Trim().Trim('"');
        if (!ShopServices.TryParse(item, out ShopService service)) return (false, "UNKNOWN SHOP ITEM");
        ShopPurchaseResult result = _simulation.TryPurchaseShopService(service);
        return result.Succeeded
            ? (true, $"PURCHASE COMPLETE\n{result.Message}\nREMAINING CREDITS: {_simulation.World.Credits}")
            : (false, result.Message);
    }

    private (bool accepted, string message) RepairSubsystem(string value)
    {
        if (!TryParseRepairTarget(value, out ShipRepairTarget target))
            return (false, "UNKNOWN SYSTEM - TRY: ARMARIUM, SHIELDS, VOLTARIUM, SENSORIUM, MAIN BOOSTER, REVERSE BOOSTER, PORT THRUSTER, STARBOARD THRUSTER");
        SystemRepairResult result = ShipRepairSystem.TryRepair(_simulation.World.Ship, _simulation.World.Inventory, target);
        return (result.Succeeded, result.Message);
    }

    private string BuildLoadoutReport()
    {
        var tuning = _simulation.World.Ship.Tuning;
        EnemySensorDefinition sensor = _simulation.World.PlayerSensor;
        return $"CURRENT LOADOUT\n\nBOW WEAPON\n{tuning.BowWeapon.Name}\nDAMAGE {tuning.BowWeapon.Damage:0.#} | RANGE {tuning.BowWeapon.RangeMeters:0} M | CHARGE {tuning.BowWeapon.ChargeSeconds:0.#} S | DRAW {tuning.BowWeapon.PowerDraw:0} PU\n\nSHIELD GENERATOR\n{tuning.Shield.Name}\nSHIELD {tuning.Shield.MaximumHitPoints:0.#} | RECHARGE {tuning.Shield.RechargeSeconds:0.#} S | REBOOT {tuning.Shield.RebootSeconds:0.#} S | DRAW {tuning.Shield.PowerDraw:0} PU\n\nREACTOR\n{tuning.Reactor.Name}\nOUTPUT {tuning.Reactor.MaximumOutputPower:0} PU | RAMP {tuning.Reactor.RampUpSeconds:0.#} S | FUEL {tuning.Reactor.MaximumFuelUsagePerMinute:0.#} U/MIN\n\nSENSOR ARRAY\n{sensor.Name}\nRANGE {sensor.MinimumRangeMeters:0}-{sensor.MaximumRangeMeters:0} M | DRAW {sensor.PowerUsage:0} PU\n\nMAIN BOOSTER\n{tuning.MainBooster.Name}\nTHRUST {tuning.MainBooster.ThrustNewtons / 1000f:0.#} KN | RAMP {tuning.MainBooster.RampUpSeconds:0.#} S | MAX {tuning.MainBooster.MaximumSpeedMetersPerSecond:0} M/S | DRAW {tuning.MainBooster.PowerDraw:0} PU\n\nREVERSE BOOSTER\n{tuning.ReverseBooster.Name}\nTHRUST {tuning.ReverseBooster.ThrustNewtons / 1000f:0.#} KN | MAX {tuning.ReverseBooster.MaximumSpeedMetersPerSecond:0} M/S | DRAW {tuning.ReverseBooster.PowerDraw:0} PU\n\nSIDE BOOSTER\n{tuning.SideBooster.Name}\nTHRUST {tuning.SideBooster.ThrustNewtons / 1000f:0.#} KN | MAX ROTATION {tuning.SideBooster.MaximumRotationDegreesPerSecond:0.#} DEG/S | DRAW {tuning.SideBooster.PowerDraw:0} PU";
    }

    private string BuildStatusReport()
    {
        var ship = _simulation.World.Ship;
        var power = ship.Power;
        string armarium = FormatSystemStatus("ARMARIUM", power.WeaponsAvailable, power.MaximumWeaponsDraw, ship.Systems.LanceCondition);
        string shields = FormatSystemStatus("SHIELDS", power.ShieldsAvailable, power.MaximumShieldsDraw, ship.Systems.ShieldGeneratorCondition);
        string voltarium = FormatSystemStatus("VOLTARIUM", power.EffectiveReactorOutput,
            ship.Reactor.MaximumOutputPower, ship.Systems.ReactorCondition);
        string sensorium = FormatExternalSystemStatus("SENSORIUM", ship.Systems.SensorsCondition);
        return $"SHIP STATUS\n\nFUEL: {ship.Reactor.Fuel:0.#} / {ship.Reactor.FuelCapacity:0.#}\nHULL: {ship.Hull.CurrentHull:0.#} / {ship.Hull.MaximumHull:0.#}\nSHIELDS: {ship.Shield.CurrentShield:0.#} / {ship.Shield.MaximumShield:0.#}\n\n{armarium}\n\n{shields}\n\n{voltarium}\n\n{sensorium}";
    }

    private static string FormatSystemStatus(string name, float availablePower, float maximumPower, float condition)
    {
        string powerStatus = availablePower <= .001f ? "OFFLINE" :
            availablePower >= maximumPower - .001f ? "ONLINE" : "LIMITED";
        return $"{name}\nPOWER: {availablePower:0.#} / {maximumPower:0.#} PU\nSTATUS: {powerStatus}\nCONDITION: {ConditionStatus(condition)}";
    }

    private static string FormatExternalSystemStatus(string name, float condition) =>
        $"{name}\nPOWER: EXTERNAL\nSTATUS: {(condition <= .001f ? "OFFLINE" : "ONLINE")}\nCONDITION: {ConditionStatus(condition)}";

    private static string ConditionStatus(float condition) => condition switch
    {
        >= .999f => "INTACT",
        <= .001f => "OFFLINE",
        _ => "DAMAGED"
    };

    private static bool TryParseRepairTarget(string value, out ShipRepairTarget target)
    {
        target = value switch
        {
            "ARMARIUM" or "LANCE" => ShipRepairTarget.Armarium,
            "SHIELDS" or "SHIELD GENERATOR" => ShipRepairTarget.Shields,
            "VOLTARIUM" or "REACTOR" => ShipRepairTarget.Voltarium,
            "SENSORIUM" or "SENSORS" => ShipRepairTarget.Sensorium,
            "MAIN BOOSTER" => ShipRepairTarget.MainBooster,
            "REVERSE BOOSTER" => ShipRepairTarget.ReverseBooster,
            "PORT THRUSTER" or "SIDE LEFT" => ShipRepairTarget.PortThruster,
            "STARBOARD THRUSTER" or "SIDE RIGHT" => ShipRepairTarget.StarboardThruster,
            _ => default
        };
        return value is "ARMARIUM" or "LANCE" or "SHIELDS" or "SHIELD GENERATOR" or "VOLTARIUM" or "REACTOR" or
            "SENSORIUM" or "SENSORS" or "MAIN BOOSTER" or "REVERSE BOOSTER" or "PORT THRUSTER" or "SIDE LEFT" or
            "STARBOARD THRUSTER" or "SIDE RIGHT";
    }

    private static bool TryDescribeItem(string name, out string description)
    {
        BowWeaponDefinition? weapon = BowWeaponDefinitions.All.FirstOrDefault(item => item.Name == name);
        if (weapon is not null)
        {
            description = $"{weapon.Name}\nTYPE: BOW WEAPON\n\nDAMAGE: {weapon.Damage:0.#}\nRANGE: {weapon.RangeMeters:0} M\nCHARGE TIME: {weapon.ChargeSeconds:0.#} S\nPOWER DRAW: {weapon.PowerDraw:0} PU\nTURRET ARC: +/-{weapon.TurretMaximumAngleDegrees:0.#} DEG\nTURRET RATE: {weapon.TurretDegreesPerSecond:0.##} DEG/S";
            return true;
        }
        ShieldDefinition? shield = ShieldDefinitions.All.FirstOrDefault(item => item.Name == name);
        if (shield is not null)
        {
            description = $"{shield.Name}\nTYPE: SHIELD GENERATOR\n\nSHIELD HP: {shield.MaximumHitPoints:0.#}\nRECHARGE TIME: {shield.RechargeSeconds:0.#} S\nREBOOT: {shield.RebootSeconds:0.#} S\nPOWER DRAW: {shield.PowerDraw:0} PU";
            return true;
        }
        ReactorDefinition? reactor = ReactorDefinitions.All.FirstOrDefault(item => item.Name == name);
        if (reactor is not null)
        {
            description = $"{reactor.Name}\nTYPE: REACTOR\n\nMAX OUTPUT: {reactor.MaximumOutputPower:0} PU\nFUEL USAGE MAX: {reactor.MaximumFuelUsagePerMinute:0.#} U/MIN\nRAMP UP: {reactor.RampUpSeconds:0.#} S";
            return true;
        }
        EnemySensorDefinition? sensor = EnemySensorDefinitions.All.FirstOrDefault(item => item.Name == name);
        if (sensor is not null)
        {
            description = $"{sensor.Name}\nTYPE: SENSOR ARRAY\n\nMIN RANGE: {sensor.MinimumRangeMeters:0} M\nMAX RANGE: {sensor.MaximumRangeMeters:0} M\nPOWER DRAW: {sensor.PowerUsage:0} PU";
            return true;
        }
        MainBoosterDefinition? main = BoosterDefinitions.MainAll.FirstOrDefault(item => item.Name == name);
        if (main is not null)
        {
            description = $"{main.Name}\nTYPE: MAIN BOOSTER\n\nTHRUST: {main.ThrustNewtons / 1000f:0.#} KN\nRAMP UP: {main.RampUpSeconds:0.#} S\nMAX SPEED: {main.MaximumSpeedMetersPerSecond:0} M/S\nPOWER DRAW: {main.PowerDraw:0} PU";
            return true;
        }
        ReverseBoosterDefinition? reverse = BoosterDefinitions.ReverseAll.FirstOrDefault(item => item.Name == name);
        if (reverse is not null)
        {
            description = $"{reverse.Name}\nTYPE: REVERSE BOOSTER\n\nTHRUST: {reverse.ThrustNewtons / 1000f:0.#} KN\nMAX REVERSE SPEED: {reverse.MaximumSpeedMetersPerSecond:0} M/S\nPOWER DRAW: {reverse.PowerDraw:0} PU";
            return true;
        }
        SideBoosterDefinition? side = BoosterDefinitions.SideAll.FirstOrDefault(item => item.Name == name);
        if (side is not null)
        {
            description = $"{side.Name}\nTYPE: SIDE BOOSTER\n\nTHRUST: {side.ThrustNewtons / 1000f:0.#} KN\nMAX ROTATION: {side.MaximumRotationDegreesPerSecond:0.#} DEG/S\nPOWER DRAW: {side.PowerDraw:0} PU";
            return true;
        }
        description = string.Empty;
        return false;
    }

    private static string NormalizeConsoleCommand(string input) => string.Join(' ', input.Trim().ToUpperInvariant()
        .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private bool TryEnableAutopilot(out string message)
    {
        if (_autopilot is not null)
        {
            message = "AUTOPILOT ALREADY ACTIVE";
            return true;
        }
        if (!_simulation.World.IsPlayerInRealSpace)
        {
            message = "AUTOPILOT UNAVAILABLE IN HYPERSPACE";
            return false;
        }
        EnemyShipState? target = _simulation.World.VisibleEnemies
            .FirstOrDefault(enemy => enemy.EnemyId == _selectedEnemyId) ??
            _simulation.World.VisibleEnemies.FirstOrDefault();
        if (target is null)
        {
            message = "AUTOPILOT REQUIRES A CONTACT";
            return false;
        }

        _autopilot = new AutopilotController(_simulation.Settings.EnemyAi,
            _simulation.World.Ship.Tuning.ReverseThrustNewtons / _simulation.World.Ship.MassKg,
            _simulation.World.PlayerBoardComputer, _simulation.World.PlayerSubclass,
            unchecked((int)_simulation.World.Tick + target.EnemyId));
        _autopilotTargetId = target.EnemyId;
        _keyboard.Clear();
        message = $"AUTOPILOT ENGAGED: {target.Name}";
        return true;
    }

    private void StartStationServer()
    {
        try
        {
            var assets = new Dictionary<string, string>
            {
                ["armarium/index.html"] = Godot.FileAccess.GetFileAsString("res://Armarium/index.html"),
                ["armarium/armarium.css"] = Godot.FileAccess.GetFileAsString("res://Armarium/armarium.css"),
                ["armarium/armarium.js"] = Godot.FileAccess.GetFileAsString("res://Armarium/armarium.js"),
                ["voltarium/index.html"] = Godot.FileAccess.GetFileAsString("res://Voltarium/index.html"),
                ["voltarium/voltarium.css"] = Godot.FileAccess.GetFileAsString("res://Voltarium/voltarium.css"),
                ["voltarium/voltarium.js"] = Godot.FileAccess.GetFileAsString("res://Voltarium/voltarium.js"),
                ["sensorium/index.html"] = Godot.FileAccess.GetFileAsString("res://Sensorium/index.html"),
                ["sensorium/sensorium.css"] = Godot.FileAccess.GetFileAsString("res://Sensorium/sensorium.css"),
                ["sensorium/sensorium.js"] = Godot.FileAccess.GetFileAsString("res://Sensorium/sensorium.js"),
                ["debug/index.html"] = Godot.FileAccess.GetFileAsString("res://Debug/index.html"),
                ["debug/debug.css"] = Godot.FileAccess.GetFileAsString("res://Debug/debug.css"),
                ["debug/debug.js"] = Godot.FileAccess.GetFileAsString("res://Debug/debug.js"),
                ["commands/index.html"] = Godot.FileAccess.GetFileAsString("res://Commands/index.html"),
                ["commands/commands.css"] = Godot.FileAccess.GetFileAsString("res://Commands/commands.css"),
                ["commands/commands.js"] = Godot.FileAccess.GetFileAsString("res://Commands/commands.js")
            };
            _stationServer = new StationServer(new StationServerOptions(), assets, _armariumCommands, _voltariumCommands,
                _sensoriumCommands, _commandConsoleCommands, GD.Print);
            _stationServer.Start();
            PublishArmariumState();
            _stationServer.UpdateVoltariumState(VoltariumStateBuilder.Build(_simulation.World));
            _stationServer.UpdateSensoriumState(SensoriumStateBuilder.Build(_simulation.World));
            _stationServer.UpdateEnemyDebugState(EnemyDebugStateBuilder.Build(_simulation.World, _simulation.Settings));
            _stationServer.UpdateCommandConsoleState(CommandConsoleState.Waiting);
            GD.Print($"Armarium available at {_stationServer.ArmariumUrl}");
            GD.Print($"Voltarium available at {_stationServer.VoltariumUrl}");
            GD.Print($"Sensorium available at {_stationServer.SensoriumUrl}");
            GD.Print($"Enemy AI debug station available at {_stationServer.DebugUrl}");
            GD.Print($"Command console available at {_stationServer.CommandsUrl}");
        }
        catch (Exception exception)
        {
            GD.PushWarning($"Armarium station server did not start: {exception.Message}");
        }
    }

    public override void _ExitTree()
    {
        CompleteDuelLog("aborted");
        _localIntentService.Dispose();
        _notificationSpeech.Clear();
        _stationServer?.Dispose();
        _stationServer = null;
    }

    public override void _Input(InputEvent input)
    {
        if (_gameOver.Visible) return;
        if (_shopUi.IsOpen) return;
        if (_mainMenu.IsOpen)
        {
            if (input is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
            {
                _mainMenu.HandleEscape();
                GetViewport().SetInputAsHandled();
            }
            return;
        }
        if (_voiceInputEnabled && _simulation.World.IsPlayerInRealSpace && !_starMap.Visible && input is InputEventKey voiceKey &&
            (voiceKey.PhysicalKeycode == Key.V || voiceKey.Keycode == Key.V))
        {
            if (voiceKey.Pressed && !voiceKey.Echo) _voiceCommandRecorder.StartRecording();
            else if (!voiceKey.Pressed) _ = _voiceCommandRecorder.StopRecordingAsync();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (_simulation.World.IsPlayerInRealSpace && !_starMap.Visible &&
            input is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            _keyboard.Clear();
            _mainMenu.ShowPause();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (_simulation.World.IsPlayerInRealSpace && !_starMap.Visible && input is InputEventKey { Pressed: true, Echo: false } loadoutKey &&
            (loadoutKey.PhysicalKeycode == Key.L || loadoutKey.Keycode == Key.L))
        {
            _loadoutUi.Open();
            _keyboard.Clear();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (!_duelMode && _simulation.World.IsPlayerInRealSpace && !_starMap.Visible &&
            input is InputEventKey { Pressed: true, Echo: false } shopKey &&
            (shopKey.PhysicalKeycode == Key.E || shopKey.Keycode == Key.E) &&
            _simulation.World.CurrentEncounter.Shop is { } shop &&
            shop.IsInInteractionRange(_simulation.World.Ship.Position))
        {
            _shopUi.Open();
            _keyboard.Clear();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (_simulation.World.HyperspacePhase == HyperspacePhase.PlanningEntry &&
            input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } entryClick &&
            IsTacticalMapPoint(entryClick.Position))
        {
            _hyperspaceEntryPoint = ScreenToWorld(entryClick.Position);
            // The Jump button can be clicked in the same rendered frame as the map click.
            // Keep its state in sync instead of waiting for the next HUD process pass.
            _hud.IsHyperspacePlanning = true;
            _hud.HasHyperspaceEntryPoint = true;
            GetViewport().SetInputAsHandled();
            return;
        }
        if (_simulation.World.IsPlayerInRealSpace && !_starMap.Visible && input is InputEventKey { Pressed: true, Echo: false } autopilotKey &&
            (autopilotKey.PhysicalKeycode == Key.P || autopilotKey.Keycode == Key.P))
        {
            ToggleAutopilot();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (_simulation.World.IsPlayerInRealSpace && !_starMap.Visible && input is InputEventKey { Pressed: true, Echo: false } contactsKey &&
            (contactsKey.PhysicalKeycode == Key.T || contactsKey.Keycode == Key.T))
        {
            _bridgeUi.ToggleContacts();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (_simulation.World.IsPlayerInRealSpace && !_starMap.Visible && input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click &&
            IsTacticalMapPoint(click.Position) && _arena.TrySelectEnemy(ScreenToWorld(click.Position), out int enemyId))
        {
            _selectedEnemyId = enemyId;
            GetViewport().SetInputAsHandled();
            return;
        }
        if (_simulation.World.IsPlayerInRealSpace && !_starMap.Visible && input is InputEventKey { Pressed: true, Echo: false } key &&
            (key.PhysicalKeycode == Key.Space || key.Keycode == Key.Space))
        {
            ToggleFreeCamera();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (input is InputEventMouseButton { Pressed: true } mouse &&
            (mouse.ButtonIndex == MouseButton.WheelUp || mouse.ButtonIndex == MouseButton.WheelDown))
        {
            float direction = mouse.ButtonIndex == MouseButton.WheelUp ? 1f : -1f;
            float candidate = _cameraZoom * Mathf.Pow(TacticalCameraSettings.MouseWheelZoomFactor, direction);
            // Keep Camera2D input finite, without imposing a design-time zoom limit.
            if (float.IsFinite(candidate) && candidate > 0f)
            {
                _cameraZoom = candidate;
                _camera.Zoom = Vector2.One * _cameraZoom;
            }
            GetViewport().SetInputAsHandled();
            return;
        }
        if (_simulation.World.IsPlayerInRealSpace && _starMap.Visible && input is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            _starMap.Close();
            GetViewport().SetInputAsHandled();
        }
        else _keyboard.HandleInput(input);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationApplicationFocusOut)
        {
            _keyboard.IsFocused = false;
            _keyboard.Clear();
        }
        else if (what == NotificationApplicationFocusIn) _keyboard.IsFocused = true;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_duelFinished) return;
        if (_enemySmokeRestarted)
        {
            bool passed = _simulation.World.GameState == SpaceSim.Core.Combat.GameState.Running &&
                          _simulation.World.CurrentEncounter.Id == 1 && !_gameOver.Visible;
            GD.Print(passed
                ? "ENEMY SMOKE PASS: AI lance, Game Over overlay, frozen simulation and restart."
                : "ENEMY SMOKE FAIL: restart state is invalid.");
            GetTree().Quit(passed ? 0 : 1);
            return;
        }
        if (_mainMenu.IsOpen) return;
        if (_warpScenario is not null)
        {
            try { _lastCommand = _warpScenario.BeforeTick(); }
            catch (Exception exception)
            {
                GD.Print($"WARP SMOKE FAIL at tick {_simulation.World.Tick}: {exception.Message}");
                SetPhysicsProcess(false);
                GetTree().Quit(1);
                return;
            }
        }
        _previousPosition = _simulation.World.Ship.Position;
        _previousRotation = _simulation.World.Ship.Rotation;
        if (_warpScenario is null) _lastCommand = _smokeTest
            ? new ShipCommand(MainThrust: _simulation.World.Tick >= 181, YawLeft: _simulation.World.Tick >= 451,
                FireLance: _simulation.World.Tick == 450)
            : _keyboard.ReadCommand(allowFlightControls: _simulation.World.IsPlayerInRealSpace && !_freeCameraMode);
        if (_enemySmokeTest)
        {
            _lastCommand = default;
            if (_simulation.World.Tick == 600) _pendingNavigation = new NavigationCommand(3);
        }
        ProcessCommandConsole();
        if (_simulation.World.IsPlayerInRealSpace)
        {
            ApplyAutopilotControl();
            ApplyArmariumControl();
        }
        float? reactorLevel = _voltariumCommands.TryReadOperatingLevel(out float requestedLevel) ? requestedLevel : null;
        PowerAllocation? allocation = _voltariumCommands.TryReadAllocation(out PowerAllocation requestedAllocation)
            ? requestedAllocation : null;
        ReactorCommand reactorCommand = new(reactorLevel, allocation);
        SensoriumCommand sensoriumCommand = _sensoriumCommands.ReadCommand();
        _simulation.Step(_lastCommand, _pendingNavigation, reactorCommand,
            new SensorCommand(sensoriumCommand.ActiveSonarPing, sensoriumCommand.ConfirmedEnemyId));
        _pendingNavigation = default;
        ProcessBridgeNotifications(sensoriumCommand);
        if (_duelMode && _duelLogger is not null)
            _duelLogger.WriteSnapshot(_simulation.World, _simulation.Settings, _lastCommand, _simulation.Events);
        RecordArmariumTargetHit();
        PublishArmariumState();
        _stationServer?.UpdateVoltariumState(VoltariumStateBuilder.Build(_simulation.World));
        _stationServer?.UpdateSensoriumState(SensoriumStateBuilder.Build(_simulation.World));
        _stationServer?.UpdateEnemyDebugState(EnemyDebugStateBuilder.Build(_simulation.World, _simulation.Settings));
        if (_simulation.Events.OfType<EnteredHyperspace>().Any())
        {
            _autopilot = null;
            _autopilotTargetId = null;
            _keyboard.Clear();
            _starMap.Open();
        }
        if (_lastHyperspacePhase != _simulation.World.HyperspacePhase)
        {
            HandleHyperspacePhaseChanged(_simulation.World.HyperspacePhase);
            _lastHyperspacePhase = _simulation.World.HyperspacePhase;
        }
        if (_simulation.Events.OfType<EncounterChanged>().Any())
        {
            // Do not interpolate across different local coordinate systems.
            _previousPosition = _simulation.World.Ship.Position;
            _previousRotation = _simulation.World.Ship.Rotation;
            _starMap.Close();
            _hyperspaceEntryPoint = null;
            _freeCameraMode = false;
            _ship.Visible = true;
            _ship.StartReentry(_visualTime);
        }
        _arena.ShowEvents(_simulation.Events);
        foreach (WeaponFired shot in _simulation.Events.OfType<WeaponFired>().Where(shot => shot.Owner == WeaponOwner.Player))
            _ship.PlayLanceShot(_simulation.World.LanceAim.YawOffsetDegrees);
        foreach (WeaponFired shot in _simulation.Events.OfType<WeaponFired>().Where(shot => shot.Owner == WeaponOwner.Enemy))
            PlayEnemyLanceShot(shot);
        _sounds.Update(_simulation.World, _simulation.Settings, _lastCommand, _simulation.Events);
        bool playerDestroyed = _simulation.Events.OfType<PlayerDestroyed>().Any();
        bool enemyDestroyed = _simulation.Events.OfType<EnemyDestroyed>().Any();
        if (_duelMode && (playerDestroyed || enemyDestroyed))
        {
            _starMap.Close();
            bool playerWon = enemyDestroyed && !playerDestroyed;
            _duelLogger?.WriteSnapshot(_simulation.World, _simulation.Settings, _lastCommand, _simulation.Events);
            CompleteDuelLog(playerWon ? "player_victory" : "player_destroyed");
            _duelFinished = true;
            _gameOver.ShowResult(playerWon);
        }
        else if (playerDestroyed)
        {
            _starMap.Close();
            _gameOver.Show();
        }
        if (_enemySmokeTest && _simulation.World.GameState == SpaceSim.Core.Combat.GameState.GameOver)
        {
            _enemyGameOverFrames++;
            if (_enemyGameOverFrames >= 20)
            {
                if (!_gameOver.Visible)
                {
                    GD.Print("ENEMY SMOKE FAIL: Game Over overlay is hidden.");
                    GetTree().Quit(1);
                    return;
                }
                _gameOver.MainMenuButton.EmitSignal(Button.SignalName.Pressed);
            }
        }
        if (_warpSmokeTest && _simulation.World.Tick >= 610)
        {
            GD.Print("WARP SMOKE PASS: hyperspace exit, destination choice, entry point and re-entry.");
            GetTree().Quit();
        }
        if (_smokeTest)
        {
            _smokeSawShot |= _simulation.Events.OfType<WeaponFired>().Any();
            _smokeSawHit |= _simulation.Events.OfType<TargetHit>().Any();
            if (_simulation.World.Tick >= 510)
            {
                bool passed = _smokeSawShot && _smokeSawHit && _simulation.World.HitCount == 1 &&
                              _simulation.World.Ship.Velocity.Length() > 1f &&
                              _simulation.World.Ship.AngularVelocity.Y > 0f;
                passed &= _simulation.World.Targets.Count == 0 && _hud.GetParent() is not null;
                GD.Print(passed ? "SMOKE PASS: power UI, shields, fixed ticks, thrust, rotation, lance, hit, no respawn." : "SMOKE FAIL");
                GetTree().Quit(passed ? 0 : 1);
            }
        }
    }

    private void ApplyArmariumControl()
    {
        ArmariumCommand command = _armariumCommands.ReadCommand();
        // Armarium never changes ship physics. It only contributes normal lance mount and fire intent.
        _lastCommand = _lastCommand with
        {
            AimLanceLeft = command.AimLanceLeft,
            AimLanceRight = command.AimLanceRight,
            FireLance = _lastCommand.FireLance || command.FireLance
        };
    }

    private void RecordArmariumTargetHit()
    {
        WeaponFired? hit = _simulation.Events.OfType<WeaponFired>().FirstOrDefault(shot =>
            shot.Owner == WeaponOwner.Player && shot.HitKind is WeaponHitKind.Target or WeaponHitKind.Enemy);
        if (hit is null) return;
        _armariumTargetHitSequence++;
        _armariumLastTargetHitBearingDegrees = ArmariumStateBuilder.CalculateTargetBearingDegrees(
            _simulation.World.Ship.Position, _simulation.World.Ship.Forward, hit.End);
    }

    private void PublishArmariumState() => _stationServer?.UpdateState(ArmariumStateBuilder.Build(
        _simulation.World, _armariumTargetHitSequence, _armariumLastTargetHitBearingDegrees));

    private static bool LoadSensoriumEnabled()
    {
        return LoadBridgePreferences().GetValue("bridge", "sensorium_enabled", true).AsBool();
    }

    private static bool LoadQuickStartEnabled()
    {
        return LoadBridgePreferences().GetValue("bridge", "quick_start_enabled", false).AsBool();
    }

    private static bool LoadStarMapRevealed()
    {
        return LoadBridgePreferences().GetValue("bridge", "starmap_revealed", false).AsBool();
    }

    private static bool LoadVoiceInputEnabled()
    {
        return LoadBridgePreferences().GetValue("bridge", "voice_input_enabled", true).AsBool();
    }

    private static bool LoadVoiceOutputEnabled()
    {
        return LoadBridgePreferences().GetValue("bridge", "voice_output_enabled", true).AsBool();
    }

    private static BoosterConfiguration LoadBoosterConfiguration()
    {
        ConfigFile preferences = LoadBridgePreferences();
        BoosterConfiguration defaults = BoosterConfiguration.Default;
        return new BoosterConfiguration(
            preferences.GetValue("boosters", "main_power_kn", defaults.MainBoosterKilonewtons).AsSingle(),
            preferences.GetValue("boosters", "main_ramp_seconds", defaults.MainRampUpSeconds).AsSingle(),
            preferences.GetValue("boosters", "main_max_speed", defaults.MaximumForwardSpeedMetersPerSecond).AsSingle(),
            preferences.GetValue("boosters", "reverse_power_kn", defaults.ReverseBoosterKilonewtons).AsSingle(),
            preferences.GetValue("boosters", "reverse_max_speed", defaults.MaximumReverseSpeedMetersPerSecond).AsSingle(),
            preferences.GetValue("boosters", "side_power_kn", defaults.SideBoosterKilonewtons).AsSingle(),
            preferences.GetValue("boosters", "max_rotation_degrees_per_second", defaults.MaximumRotationDegreesPerSecond).AsSingle()).Clamp();
    }

    private void SetSensoriumEnabled(bool enabled)
    {
        _sensoriumEnabled = enabled;
        _simulation.World.RequireSensoriumConfirmationForBridgeContacts = enabled;
        var preferences = LoadBridgePreferences();
        preferences.SetValue("bridge", "sensorium_enabled", enabled);
        if (preferences.Save(BridgePreferencesPath) != Error.Ok)
            GD.PushWarning("Could not save bridge preferences.");
    }

    private void SetQuickStartEnabled(bool enabled)
    {
        _quickStartEnabled = enabled;
        var preferences = LoadBridgePreferences();
        preferences.SetValue("bridge", "quick_start_enabled", enabled);
        if (preferences.Save(BridgePreferencesPath) != Error.Ok)
            GD.PushWarning("Could not save bridge preferences.");
    }

    private void SetStarMapRevealed(bool enabled)
    {
        _starMapRevealed = enabled;
        _starMap.RevealAllPoints = enabled;
        var preferences = LoadBridgePreferences();
        preferences.SetValue("bridge", "starmap_revealed", enabled);
        if (preferences.Save(BridgePreferencesPath) != Error.Ok)
            GD.PushWarning("Could not save bridge preferences.");
    }

    private void SetVoiceInputEnabled(bool enabled)
    {
        _voiceInputEnabled = enabled;
        if (!enabled) _voiceCommandRecorder.CancelRecording();
        var preferences = LoadBridgePreferences();
        preferences.SetValue("bridge", "voice_input_enabled", enabled);
        if (preferences.Save(BridgePreferencesPath) != Error.Ok)
            GD.PushWarning("Could not save bridge preferences.");
    }

    private void SetVoiceOutputEnabled(bool enabled)
    {
        _voiceOutputEnabled = enabled;
        if (!enabled) _notificationSpeech.Clear();
        var preferences = LoadBridgePreferences();
        preferences.SetValue("bridge", "voice_output_enabled", enabled);
        if (preferences.Save(BridgePreferencesPath) != Error.Ok)
            GD.PushWarning("Could not save bridge preferences.");
    }

    private void SetBoosterConfiguration(BoosterConfiguration configuration)
    {
        _boosterConfiguration = configuration.Clamp();
        ApplyBoosterConfiguration(_simulation.Settings, _boosterConfiguration);
        _keyboard.MainThrottleRiseSeconds = _boosterConfiguration.MainRampUpSeconds;
        var preferences = LoadBridgePreferences();
        preferences.SetValue("boosters", "main_power_kn", _boosterConfiguration.MainBoosterKilonewtons);
        preferences.SetValue("boosters", "main_ramp_seconds", _boosterConfiguration.MainRampUpSeconds);
        preferences.SetValue("boosters", "main_max_speed", _boosterConfiguration.MaximumForwardSpeedMetersPerSecond);
        preferences.SetValue("boosters", "reverse_power_kn", _boosterConfiguration.ReverseBoosterKilonewtons);
        preferences.SetValue("boosters", "reverse_max_speed", _boosterConfiguration.MaximumReverseSpeedMetersPerSecond);
        preferences.SetValue("boosters", "side_power_kn", _boosterConfiguration.SideBoosterKilonewtons);
        preferences.SetValue("boosters", "max_rotation_degrees_per_second", _boosterConfiguration.MaximumRotationDegreesPerSecond);
        if (preferences.Save(BridgePreferencesPath) != Error.Ok)
            GD.PushWarning("Could not save booster configuration.");
    }

    private static ConfigFile LoadBridgePreferences()
    {
        var preferences = new ConfigFile();
        preferences.Load(BridgePreferencesPath);
        return preferences;
    }

    private void StartFromMainMenu()
    {
        _duelMode = false;
        _shootingRangeMode = false;
        if (_quickStartEnabled)
        {
            RestartGame(quickStart: true);
            _mainMenu.Hide();
            return;
        }

        _mainMenu.Hide();
        _starMap.Open();
    }

    private void StartShootingRange()
    {
        RestartGame(shootingRange: true);
        _mainMenu.Hide();
    }

    private void StartDuel(DuelShipSelection playerLoadout, DuelShipSelection enemyLoadout)
    {
        _duelPlayerLoadout = playerLoadout;
        _duelEnemyLoadout = enemyLoadout;
        _duelEnemyShipClass = enemyLoadout.Loadout.ShipClass;
        RestartGame(duel: true);
        _mainMenu.Hide();
    }

    private void ResumeGame()
    {
        _keyboard.Clear();
        _mainMenu.Hide();
    }

    private void ReturnToMainMenu()
    {
        RestartGame();
        _mainMenu.ShowMain();
    }

    private void RestartGame(bool quickStart = false, bool duel = false, bool shootingRange = false)
    {
        CompleteDuelLog("aborted");
        _duelMode = duel;
        _shootingRangeMode = shootingRange;
        _duelFinished = false;
        _simulation = duel ? CreateDuelSimulation() : shootingRange ? CreateShootingRangeSimulation() :
            quickStart ? CreateQuickStartSimulation() : CreateSimulation();
        _keyboard.MainThrottleRiseSeconds = _simulation.Settings.Power.BridgeMainThrottleRiseSeconds;
        _keyboard.MainThrottleFallSeconds = _simulation.Settings.Power.BridgeMainThrottleFallSeconds;
        BindWorld();
        _bridgeUi.ClearNotifications();
        InitializeNotificationState();
        _previousPosition = _simulation.World.Ship.Position;
        _previousRotation = _simulation.World.Ship.Rotation;
        _lastCommand = default;
        _pendingNavigation = default;
        StartDuelLogIfNeeded();
        _freeCameraMode = false;
        _freeCameraPosition = _ship.Position;
        _selectedEnemyId = null;
        _autopilot = null;
        _autopilotTargetId = null;
        _arena.ResetVisuals();
        _sounds.ResetForNewSession();
        _starMap.Close();
        _gameOver.Hide();
        _enemyGameOverFrames = 0;
        _armariumCommands.Clear();
        _commandConsoleCommands.Clear();
        _hyperspaceEntryPoint = null;
        _lastHyperspacePhase = _simulation.World.HyperspacePhase;
        if (_enemySmokeTest) _enemySmokeRestarted = true;
    }

    private void CompleteDuelLog(string outcome)
    {
        if (_duelLogger is null) return;
        _duelLogger.Complete(_simulation.World, outcome);
        _duelLogger = null;
    }

    private void StartDuelLogIfNeeded()
    {
        if (!_duelMode || _duelLogger is not null) return;
        EnemyAiModel model = _simulation.World.CurrentEncounter.EnemyAi?.Model ?? EnemyAiModel.Kestrel;
        _duelLogger = new DuelAiLogger(model, _duelPlayerLoadout?.Name ?? "SCHIFF 1", _duelEnemyLoadout?.Name ?? "SCHIFF 2");
        _duelLogger.WriteSnapshot(_simulation.World, _simulation.Settings, _lastCommand, Array.Empty<SimulationEvent>());
        GD.Print($"1VS1 AI log: {_duelLogger.Path}");
    }

    public override void _Process(double delta)
    {
        _visualTime += (float)delta;
        // Interpolation belongs to presentation. It never writes back to the core.
        float fraction = (float)Engine.GetPhysicsInterpolationFraction();
        var state = _simulation.World.Ship;
        NVector3 position = NVector3.Lerp(_previousPosition, state.Position, fraction);
        NQuaternion rotation = NQuaternion.Slerp(_previousRotation, state.Rotation, fraction);
        NVector3 forward = NVector3.Transform(-NVector3.UnitZ, rotation);
        _ship.Position = ViewSettings.Project(position);
        _ship.Rotation = MathF.Atan2(forward.X, -forward.Z);
        _ship.SetCameraZoom(_cameraZoom);
        float effectiveMainThrust = _lastCommand.MainThrust
            ? Math.Clamp(_lastCommand.MainThrustIntensity, 0f, 1f) * state.Power.MainThrusterPowerFactor *
              state.Systems.MainBoosterCondition
            : 0f;
        _ship.Refresh(_lastCommand, _visualTime, effectiveMainThrust);
        _ship.Visible = _simulation.World.IsPlayerInRealSpace;
        RefreshEnemyShips();
        UpdateCamera((float)delta);
        _arena.ShipPosition = _ship.Position;
        _arena.ShipForward = new Vector2(forward.X, forward.Z).Normalized();
        _arena.CameraPosition = _camera.Position;
        _arena.CameraZoom = _cameraZoom;
        _arena.IsFreeCamera = _freeCameraMode;
        _arena.HidePlayerGuidance = _simulation.World.IsPlayerInHyperspace;
        _arena.HyperspaceEntryPoint = _hyperspaceEntryPoint;
        _arena.HyperspaceKnownPoint = _simulation.World.HyperspacePhase == HyperspacePhase.PlanningEntry &&
                                     _simulation.World.CurrentEncounter.LastKnownNavigationPosition is { } lastKnownPosition
            ? ViewSettings.Project(lastKnownPosition)
            : null;
        _arena.HyperspaceKnownPointIsShop = _simulation.World.CurrentEncounter.Shop is not null;
        UpdateSelectedContact();
        _hud.CameraZoom = _cameraZoom;
        _hud.IsFreeCamera = _freeCameraMode;
        _hud.IsHyperspacePlanning = _simulation.World.HyperspacePhase == HyperspacePhase.PlanningEntry;
        _hud.HasHyperspaceEntryPoint = _hyperspaceEntryPoint is not null;
        _hud.Visible = !_simulation.World.IsPlayerInRealSpace;
        _thrusterPanel.Visible = false;
        _hud.Command = _lastCommand;
        _thrusterPanel.Command = _lastCommand;
        _bridgeUi.IsBridgeActive = _simulation.World.IsPlayerInRealSpace;
        _bridgeUi.Command = _lastCommand;
        _bridgeUi.AutopilotActive = _autopilot is not null;
        _bridgeUi.AutopilotTargetName = CurrentAutopilotTarget()?.Name ?? "-";
        if (!_simulation.World.IsPlayerInRealSpace && _loadoutUi.IsOpen) _loadoutUi.Close();
        if (!_simulation.World.IsPlayerInRealSpace && _shopUi.IsOpen) _shopUi.Close();
        _hud.ArmariumOnline = _stationServer?.IsArmariumOnline == true;
        _hud.IsFocused = _keyboard.IsFocused;
        bool captureReady = _enemySmokeTest
            ? _simulation.World.GameState == SpaceSim.Core.Combat.GameState.GameOver
            : _simulation.World.Tick >= (_warpSmokeTest ? 580 : 452);
        if (_capturePath is not null && !_capturing && captureReady)
        {
            _capturing = true;
            CaptureFrame();
        }
    }

    private void RefreshEnemyShips()
    {
        HashSet<int> activeVisualEnemies = _simulation.World.VisibleEnemies
            .Where(enemy => EnemyShipView.HasVisual(enemy.ShipClass) && !enemy.IsDestroyed)
            .Select(enemy => enemy.EnemyId)
            .ToHashSet();

        foreach (int staleId in _enemyShips.Keys.Where(id => !activeVisualEnemies.Contains(id)).ToArray())
        {
            _enemyShips[staleId].QueueFree();
            _enemyShips.Remove(staleId);
        }

        foreach (EnemyShipState enemy in _simulation.World.VisibleEnemies.Where(enemy => activeVisualEnemies.Contains(enemy.EnemyId)))
        {
            if (!_enemyShips.TryGetValue(enemy.EnemyId, out EnemyShipView? view))
            {
                view = new EnemyShipView { ShipClass = enemy.ShipClass, ZIndex = 1 };
                _enemyShips.Add(enemy.EnemyId, view);
                AddChild(view);
            }

            NVector3 forward = enemy.Ship.Forward;
            view.Position = ViewSettings.Project(enemy.Ship.Position);
            view.Rotation = MathF.Atan2(forward.X, -forward.Z);
            view.SetCameraZoom(_cameraZoom);
            ShipCommand command = _simulation.World.CurrentEncounter.GetEnemyAi(enemy.EnemyId)?.LastCommand ?? default;
            float mainThrust = command.MainThrust
                ? Math.Clamp(command.MainThrustIntensity, 0f, 1f) * enemy.Ship.Power.MainThrusterPowerFactor *
                  enemy.Ship.Systems.MainBoosterCondition
                : 0f;
            view.Refresh(command, mainThrust);
            view.Visible = _simulation.World.IsPlayerInRealSpace;
        }
    }

    private void PlayEnemyLanceShot(WeaponFired shot)
    {
        EnemyShipState? firingEnemy = _simulation.World.VisibleEnemies
            .Where(enemy => EnemyShipView.HasVisual(enemy.ShipClass) && !enemy.IsDestroyed)
            .OrderBy(enemy => NVector3.DistanceSquared(enemy.Ship.Position, shot.Origin))
            .FirstOrDefault();
        if (firingEnemy is not null && _enemyShips.TryGetValue(firingEnemy.EnemyId, out EnemyShipView? view))
            view.PlayLanceShot();
    }

    private void ToggleFreeCamera()
    {
        if (_freeCameraMode)
        {
            _freeCameraMode = false;
            _freeCameraPosition = _ship.Position;
        }
        else
        {
            _freeCameraMode = true;
            _freeCameraPosition = _camera.Position;
            // Prevent a partially held bridge throttle from being applied while WASD pans the tactical map.
            _keyboard.Clear();
        }
    }

    private void UpdateCamera(float delta)
    {
        if (!_freeCameraMode)
        {
            _camera.Position = _ship.Position;
            _freeCameraPosition = _ship.Position;
        }
        else if (_keyboard.IsFocused)
        {
            Vector2 direction = new(
                (Godot.Input.IsPhysicalKeyPressed(Key.D) ? 1f : 0f) - (Godot.Input.IsPhysicalKeyPressed(Key.A) ? 1f : 0f),
                (Godot.Input.IsPhysicalKeyPressed(Key.S) ? 1f : 0f) - (Godot.Input.IsPhysicalKeyPressed(Key.W) ? 1f : 0f));
            if (direction.LengthSquared() > 0f)
                _freeCameraPosition += direction.Normalized() *
                    TacticalCameraSettings.FreePanPixelsPerSecond / MathF.Max(0.001f, _cameraZoom) * delta;
            _camera.Position = _freeCameraPosition;
        }
        _stars.CameraPosition = _camera.Position;
    }

    private void HandleHyperspacePhaseChanged(HyperspacePhase phase)
    {
        if (phase != HyperspacePhase.PlanningEntry) return;
        _starMap.Close();
        _hyperspaceEntryPoint = null;
        _freeCameraMode = true;
        NVector3? lastKnownPosition = _simulation.World.CurrentEncounter.LastKnownNavigationPosition;
        _freeCameraPosition = lastKnownPosition is null ? Vector2.Zero : ViewSettings.Project(lastKnownPosition.Value);
        _camera.Position = _freeCameraPosition;
    }

    private void ConfirmHyperspaceEntry()
    {
        if (_simulation.World.HyperspacePhase != HyperspacePhase.PlanningEntry || _hyperspaceEntryPoint is not { } entry) return;
        _pendingNavigation = new NavigationCommand(EntryPosition: ViewSettings.Unproject(entry));
    }

    private bool IsTacticalMapPoint(Vector2 screenPosition)
    {
        Vector2 size = GetViewport().GetVisibleRect().Size;
        return screenPosition.Y >= 154f && screenPosition.Y <= size.Y - 154f;
    }

    private Vector2 ScreenToWorld(Vector2 screenPosition) =>
        _camera.Position + (screenPosition - GetViewport().GetVisibleRect().Size / 2f) / MathF.Max(0.001f, _cameraZoom);

    private void UpdateSelectedContact()
    {
        var enemies = _simulation.World.VisibleEnemies.ToArray();
        if (!enemies.Any(enemy => enemy.EnemyId == _selectedEnemyId))
            _selectedEnemyId = enemies.FirstOrDefault()?.EnemyId;
        _arena.SelectedEnemyId = _selectedEnemyId;
        _hud.SelectedEnemyId = _selectedEnemyId;
        EnemyShipState? autopilotTarget = CurrentAutopilotTarget();
        if (_autopilot is not null && autopilotTarget is null)
        {
            _autopilot = null;
            _autopilotTargetId = null;
        }
        _hud.AutopilotActive = _autopilot is not null;
        _hud.AutopilotTargetName = autopilotTarget?.Name ?? "-";
    }

    private void ToggleAutopilot()
    {
        if (_autopilot is not null)
        {
            _autopilot = null;
            _autopilotTargetId = null;
            return;
        }
        TryEnableAutopilot(out _);
    }

    private void ApplyAutopilotControl()
    {
        EnemyShipState? target = CurrentAutopilotTarget();
        if (_autopilot is null || target is null)
        {
            if (_autopilot is not null)
            {
                _autopilot = null;
                _autopilotTargetId = null;
            }
            return;
        }
        ShipCommand flight = _autopilot.Tick(_simulation.World.Ship, _simulation.World.Lance, target.Ship, target.Lance,
            _simulation.World.GameState);
        // Preserve manual/Armarium weapon intents; the autopilot owns only flight controls.
        _lastCommand = _lastCommand with
        {
            MainThrust = flight.MainThrust,
            ReverseThrust = flight.ReverseThrust,
            YawLeft = flight.YawLeft,
            YawRight = flight.YawRight,
            MainThrustIntensity = flight.MainThrust ? 1f : 0f,
            ReverseThrustIntensity = flight.ReverseThrust ? 1f : 0f,
            YawIntensity = 1f
        };
    }

    private EnemyShipState? CurrentAutopilotTarget() => _autopilotTargetId is int targetId
        ? _simulation.World.VisibleEnemies.FirstOrDefault(enemy => enemy.EnemyId == targetId)
        : null;

    private async void CaptureFrame()
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        using var image = GetViewport().GetTexture().GetImage();
        Error result = image.SavePng(_capturePath!);
        GD.Print($"CAPTURE {result}: {_capturePath}");
        if ((!_smokeTest && !_warpSmokeTest && !_enemySmokeTest) || result != Error.Ok)
            GetTree().Quit(result == Error.Ok ? 0 : 1);
    }
}
