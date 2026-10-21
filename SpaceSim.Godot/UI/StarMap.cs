using Godot;
using SpaceSim.Core.Navigation;
using SpaceSim.Core.Simulation;
using SpaceSim.Core.Combat;
using SpaceSim.GodotClient.Rendering;

namespace SpaceSim.GodotClient.UI;

/// <summary>
/// Campaign navigation display. Immediate neighbouring points can broadcast a nearby hostile or station;
/// the optional revealed mode exposes all point contents for development and testing.
/// </summary>
public partial class StarMap : Control
{
    private static readonly Vector2[] NodeLayout =
    [
        new(.10f, .30f), new(.29f, .14f), new(.49f, .26f), new(.70f, .12f), new(.89f, .30f),
        new(.17f, .70f), new(.38f, .58f), new(.58f, .78f), new(.76f, .58f), new(.91f, .80f)
    ];

    private static readonly (int From, int To)[] Routes =
    [
        (0, 1), (1, 2), (2, 3), (3, 4), (0, 5), (5, 6), (6, 2), (6, 7), (7, 8), (8, 4), (8, 9)
    ];

    public WorldState World { get; set; } = null!;
    /// <summary>Development navigation aid: expose every point's local content.</summary>
    public bool RevealAllPoints { get; set; }
    public event Action<int>? JumpRequested;
    public Button JumpButton { get; } = CockpitButton.Create("JUMP");
    public Button CloseButton { get; } = CockpitButton.Create("RETURN TO FLIGHT  [ESC]");
    private readonly Dictionary<int, Button> _destinations = new();
    public int? SelectedEncounterId { get; private set; }
    private Rect2 _panel;
    private Rect2 _mapArea;
    private Vector2 _destinationSize;

    public Button DestinationButton(int id) => _destinations[id];

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        foreach (EncounterState encounter in World.Encounters)
        {
            Button button = CockpitButton.Create(encounter.JumpPointDesignation);
            button.Pressed += () => { SelectedEncounterId = encounter.Id; Refresh(); };
            _destinations.Add(encounter.Id, button);
            AddChild(button);
        }
        AddChild(JumpButton);
        AddChild(CloseButton);
        CloseButton.Pressed += Close;
        JumpButton.Pressed += () =>
        {
            if (World.HyperspacePhase == HyperspacePhase.SelectingDestination &&
                SelectedEncounterId is { } id &&
                (id != World.CurrentEncounter.Id || World.HyperspaceOriginEncounterId is null))
                JumpRequested?.Invoke(id);
        };
        Refresh();
        Hide();
    }

    public void Open()
    {
        SelectedEncounterId = null;
        Refresh();
        Show();
    }

    public void Close() => Hide();

    public override void _Process(double delta)
    {
        if (Visible) Refresh();
    }

    public void Refresh()
    {
        Vector2 viewport = GetViewportRect().Size;
        Vector2 panelSize = new(MathF.Min(1_180f, viewport.X - 40f), MathF.Min(720f, viewport.Y - 30f));
        _panel = new Rect2((viewport - panelSize) / 2f, panelSize);
        _mapArea = new Rect2(_panel.Position + new Vector2(36, 142),
            new Vector2(_panel.Size.X - 72, MathF.Max(230, _panel.Size.Y - 260)));
        _destinationSize = new Vector2(126, 48);

        foreach (EncounterState encounter in World.Encounters)
        {
            Button button = _destinations[encounter.Id];
            bool current = encounter.Id == World.CurrentEncounter.Id;
            button.Disabled = (current && World.HyperspaceOriginEncounterId is not null) ||
                              World.HyperspacePhase != HyperspacePhase.SelectingDestination;
            bool neighbouring = IsNeighbourOfCurrent(encounter.Id);
            string state = PointStatus(encounter, current, neighbouring);
            button.Text = $"{encounter.JumpPointDesignation}\n{state}";
            button.Size = _destinationSize;
            button.Position = PointPosition(encounter.Id - 1) - _destinationSize / 2f;
        }

        JumpButton.Disabled = World.HyperspacePhase != HyperspacePhase.SelectingDestination || SelectedEncounterId is null ||
            (SelectedEncounterId == World.CurrentEncounter.Id && World.HyperspaceOriginEncounterId is not null);
        JumpButton.Size = new Vector2(170, 44);
        JumpButton.Position = _panel.Position + new Vector2(_panel.Size.X - 202, _panel.Size.Y - 58);
        CloseButton.Size = new Vector2(235, 44);
        CloseButton.Position = _panel.Position + new Vector2(32, _panel.Size.Y - 58);
        CloseButton.Visible = World.IsPlayerInRealSpace;
        QueueRedraw();
    }

    public override void _Draw()
    {
        Vector2 viewport = GetViewportRect().Size;
        DrawRect(new Rect2(Vector2.Zero, viewport), new Color("02040a"));
        DrawRect(_panel, new Color(0.025f, 0.045f, 0.073f, .98f));
        DrawRect(_panel, ViewSettings.Line, false, 1);

        Vector2 origin = _panel.Position;
        Text(origin + new Vector2(32, 38), "STELLAR NAVIGATION MAP", 23, ViewSettings.Text);
        Text(origin + new Vector2(32, 64), RevealAllPoints
            ? "DEVELOPMENT: all jump-point contacts revealed."
            : "Neighbouring enemy and market signals are shown before entry.", 14, ViewSettings.Muted);
        Text(origin + new Vector2(_panel.Size.X - 278, 37), "LIVE / SIMULATION RUNNING", 12, ViewSettings.Cyan);
        Text(origin + new Vector2(_panel.Size.X - 278, 61), $"SECTOR TIME  {World.TimeSeconds:0.0} S", 13, ViewSettings.Muted);

        DrawSectorIntelligence(origin);
        DrawRect(_mapArea, ViewSettings.Alpha(ViewSettings.Line, .55f), false, 1);
        DrawStars();
        foreach ((int from, int to) in Routes)
            DrawLine(PointPosition(from), PointPosition(to), ViewSettings.Alpha(ViewSettings.Line, .62f), 1, true);

        foreach (EncounterState encounter in World.Encounters)
        {
            Vector2 point = PointPosition(encounter.Id - 1);
            bool current = encounter.Id == World.CurrentEncounter.Id;
            bool neighbouring = IsNeighbourOfCurrent(encounter.Id);
            bool selected = SelectedEncounterId == encounter.Id;
            bool hasSignal = HasSignal(encounter);
            Color color = current || encounter.IsVisited ? ViewSettings.Cyan :
                (RevealAllPoints || (neighbouring && hasSignal)) ? ViewSettings.Green : ViewSettings.Amber;
            DrawCircle(point, selected ? 9 : 7, color);
            DrawArc(point, selected ? 25 : 17, 0, MathF.Tau, 40, color, selected ? 2f : 1.2f, true);
            if (current) Text(point + new Vector2(-40, -37), "YOU ARE HERE", 11, color);
            else if (neighbouring && hasSignal && !RevealAllPoints)
                Text(point + new Vector2(-38, -37), encounter.Shop is not null ? "SHOP" : "ENEMY", 11, color);
        }

        float y = _panel.Size.Y - 126;
        WarpDriveState drive = World.WarpDrive;
        Color chargeColor = drive.IsReady ? ViewSettings.Cyan : ViewSettings.Amber;
        Text(origin + new Vector2(32, y), "WARP DRIVE", 12, ViewSettings.Muted);
        Text(origin + new Vector2(155, y), drive.IsReady ? "100% / READY" :
            $"{drive.ChargeFraction * 100:0}% / {drive.RemainingSeconds:0.0} S", 15, chargeColor);
        string status = SelectedEncounterId is { } selectedId ? $"SELECTED DESTINATION: JP-{selectedId:00}" : "SELECT A JUMP POINT";
        Text(origin + new Vector2(32, y + 48), status, 13, ViewSettings.Muted);
        DrawRect(new Rect2(origin + new Vector2(32, y + 16), new Vector2(_panel.Size.X - 64, 5)), ViewSettings.Line);
        DrawRect(new Rect2(origin + new Vector2(32, y + 16), new Vector2((_panel.Size.X - 64) * drive.ChargeFraction, 5)), chargeColor);
    }

    private void DrawSectorIntelligence(Vector2 origin)
    {
        int visited = World.Encounters.Count(encounter => encounter.IsVisited);
        int discoveredInterceptors = World.Encounters.Where(encounter => encounter.IsVisited)
            .SelectMany(encounter => encounter.Enemies).Count(enemy => enemy.ShipClass == EnemyShipClass.Interceptor);
        int discoveredCorvettes = World.Encounters.Where(encounter => encounter.IsVisited)
            .SelectMany(encounter => encounter.Enemies).Count(enemy => enemy.ShipClass == EnemyShipClass.Corvette);
        int discoveredFrigates = World.Encounters.Where(encounter => encounter.IsVisited)
            .SelectMany(encounter => encounter.Enemies).Count(enemy => enemy.ShipClass == EnemyShipClass.Frigate);
        int discoveredMarkets = World.Encounters.Count(encounter => encounter.IsVisited && encounter.Shop is not null);

        Text(origin + new Vector2(32, 95), "SECTOR INTELLIGENCE", 12, ViewSettings.Muted);
        Text(origin + new Vector2(190, 95), $"JUMP POINTS  {World.Encounters.Count}     VISITED  {visited}/{World.Encounters.Count}", 13, ViewSettings.Text);
        Text(origin + new Vector2(32, 119), "POSSIBLE FINDINGS", 11, ViewSettings.Muted);
        Text(origin + new Vector2(190, 119), "2 INTERCEPTORS / 1 CORVETTE / 1 FRIGATE / 1 MARKET", 12, ViewSettings.Amber);
        float discoveredX = _panel.Size.X >= 950f ? 610f : _panel.Size.X * .60f;
        Text(origin + new Vector2(discoveredX, 95), "DISCOVERED", 12, ViewSettings.Muted);
        Text(origin + new Vector2(discoveredX, 119),
            $"I {discoveredInterceptors}/2  C {discoveredCorvettes}/1  F {discoveredFrigates}/1  M {discoveredMarkets}/1", 12, ViewSettings.Cyan);
        Text(origin + new Vector2(32, 137), $"CURRENT POSITION  {World.CurrentEncounter.JumpPointDesignation}", 12, ViewSettings.Cyan);
        Text(origin + new Vector2(250, 137), RevealAllPoints ? "STARMAP REVEALED" : "ADJACENT CONTACT SIGNALS ENABLED", 12,
            RevealAllPoints ? ViewSettings.Green : ViewSettings.Muted);
    }

    private void DrawStars()
    {
        for (int index = 0; index < 58; index++)
        {
            float x = _mapArea.Position.X + 9 + (index * 131 % Math.Max(1, (int)_mapArea.Size.X - 18));
            float y = _mapArea.Position.Y + 7 + (index * 71 % Math.Max(1, (int)_mapArea.Size.Y - 14));
            DrawCircle(new Vector2(x, y), index % 5 == 0 ? 1.4f : .8f, ViewSettings.Alpha(ViewSettings.Muted, .42f));
        }
    }

    private Vector2 PointPosition(int index)
    {
        Vector2 normalized = NodeLayout[Math.Clamp(index, 0, NodeLayout.Length - 1)];
        return _mapArea.Position + normalized * _mapArea.Size;
    }

    private bool IsNeighbourOfCurrent(int encounterId)
    {
        int currentIndex = World.CurrentEncounter.Id - 1;
        int encounterIndex = encounterId - 1;
        return Routes.Any(route => (route.From == currentIndex && route.To == encounterIndex) ||
                                   (route.To == currentIndex && route.From == encounterIndex));
    }

    private static bool HasSignal(EncounterState encounter) =>
        encounter.Shop is not null || encounter.Enemies.Any(enemy => !enemy.IsDestroyed);

    private string PointStatus(EncounterState encounter, bool current, bool neighbouring)
    {
        if (current) return "YOU ARE HERE";
        bool hasEnemy = encounter.Enemies.Any(enemy => !enemy.IsDestroyed);
        bool hasShop = encounter.Shop is not null;
        if (RevealAllPoints)
            return hasEnemy ? "ENEMY SPOTTED" : hasShop ? "SHOP" : "NO CONTACTS";
        if (neighbouring && hasEnemy) return "ENEMY SPOTTED";
        if (neighbouring && hasShop) return "SHOP";
        return encounter.IsVisited ? "VISITED" : "UNKNOWN";
    }

    private void Text(Vector2 position, string value, int size, Color color) =>
        DrawString(ThemeDB.FallbackFont, position, value, fontSize: size, modulate: color);
}
