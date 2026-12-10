using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Conduit;

/// <summary>
/// Class 2 of 2 for the seasonal "Team Sunflower" winter mode.
/// One lightweight, allocation-minimal <see cref="FrameworkElement"/> rendered via <see cref="OnRender"/>:
///   · soft white-dot snowfall in the shell (sidebar + top bar, never obscuring logs or test rows)
///   · animated 3-swag warm fairy string lights with gentle wind sway in the top bar
///   · live snow heightmap on the top edge of the white sheet + animated pixel-art blue snowplow buggy
///   · lush Team Sunflower Christmas tree, antique lantern and interactive snowdrift playground in the Run sidebar:
///       drag or scrub quickly across the snowdrift to roll snowballs that visibly rotate &amp; grow bigger;
///       stack 3 balls and a high-craft Snowman pops to life! Click the shovel to launch the snowplow &amp; reset.
/// Completely detached (0 % CPU) when <see cref="WinterTheme.IsEnabled"/> is false, minimized or over RDP.
/// </summary>
internal sealed class WinterOverlay : FrameworkElement
{
    public static readonly DependencyProperty ShowSidebarSceneProperty = DependencyProperty.Register(
        nameof(ShowSidebarScene), typeof(bool), typeof(WinterOverlay),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    public bool ShowSidebarScene
    {
        get => (bool)GetValue(ShowSidebarSceneProperty);
        set => SetValue(ShowSidebarSceneProperty, value);
    }

    // ── Layout constants matching MainWindow / RunView ──
    private const double TopBarHeight = 56.0;
    private const double SidebarWidth = 300.0;
    private const double SheetRightInset = 8.0;
    private const double PlaygroundHeight = 165.0;
    private const int FlakeCount = 140;
    private const int HeightmapBins = 240;

    // ── Simulation state (fixed arrays, zero per-frame allocations) ──
    private readonly Random _rng = new(2026);
    private readonly Stopwatch _clock = new();
    private readonly Flake[] _flakes = new Flake[FlakeCount];
    private readonly float[] _sheetSnow = new float[HeightmapBins];
    private readonly List<Particle> _particles = new(96);
    private readonly List<Snowman> _snowmen = new(3);
    private readonly List<Point> _rollTrail = new(24);

    private bool _running;
    private bool _initialized;
    private bool _windowActive = true;
    private double _lastSeconds;
    private double _renderAccum;
    private double _time;
    private double _windPhase;

    // Snowplow state (drives across top edge of the white sheet)
    private bool _plowActive;
    private double _plowX;
    private double _plowWaveHeight;

    // Gimmick A: Rare Santa & Reindeer Sleigh fly-by across the top bar
    private bool _santaActive;
    private double _santaProgress; // 0..1 across window width
    private double _nextSantaAt = 660.0;
    private int _topperClicks;
    private double _topperClickDecay;

    // Gimmick B: Secret 3× tree trunk chop → VW Golf 2 pickup → fresh tree regrows!
    // States: 0 = Standing, 1 = Falling, 2 = GolfArriving, 3 = GolfLoading, 4 = GolfDeparting, 5 = Regrowing
    private int _treeState;
    private int _chopCount;
    private double _chopAnim;      // 0..1 axe swing + tree shake
    private double _treePhaseTime; // elapsed seconds in current state
    private double _golfX;
    private double _golfWheelDeg;
    private bool _hoverTrunk;
    private bool _hoverTopper;

    // Interactive snowball rolling state (sidebar snowdrift)
    private bool _isDraggingRoll;
    private bool _hoverMitten;
    private bool _hoverShovel;
    private double _lastMouseX;
    private double _lastMouseY;
    private double _fastScrubEnergy;
    private RollingBall _rolling;
    private FlyingBall _flying;
    private int _stackBalls;      // 0..2 balls currently stacked in the active slot
    private double _stackBounce;  // spring timer on ball landing
    private double _hintOpacity;

    // Snowman build slots on the right side of the 300 px sidebar (up to 3 snowmen!)
    private static readonly (double X, double Scale)[] SnowmanSlots =
    [
        (238, 1.00),
        (184, 0.90),
        (268, 0.78),
    ];

    // Frozen vector geometries for the lush 5-tier evergreen tree & hills (created once, zero nested classes)
    private static readonly Geometry HillFar = ParseGeo("M 0,382 C 48,358 118,364 186,376 C 234,384 270,368 300,374 L 300,460 L 0,460 Z");
    private static readonly Geometry HillMid = ParseGeo("M 0,400 C 66,382 138,394 210,388 C 252,385 280,390 300,396 L 300,460 L 0,460 Z");
    private static readonly Geometry HillFront = ParseGeo("M 0,412 C 54,398 116,404 174,412 C 222,418 264,402 300,408 L 300,460 L 0,460 Z");
    private static readonly Geometry LanternPost = ParseGeo("M 28,414 L 28,313 C 28,301 42,301 42,312 L 42,317");
    private static readonly Geometry LanternScroll = ParseGeo("M 28,325 C 34,325 37,320 35,315");
    private static readonly Geometry LanternRoof = ParseGeo("M 35,321 L 42,315 L 49,321 Z");
    private static readonly Geometry LanternSnow = ParseGeo("M 36,319 C 39,315 45,315 48,319 Z");
    private static readonly Geometry Trunk = ParseGeo("M 107,384 L 125,384 L 129,414 L 103,414 Z");
    private static readonly Geometry TrunkHighlight = ParseGeo("M 109,384 L 116,384 L 117,414 L 107,414 Z");
    private static readonly Geometry BackCore = ParseGeo("M 116,162 C 132,202 162,278 188,384 C 164,396 140,392 116,394 C 92,392 68,396 44,384 C 70,278 100,202 116,162 Z");
    private static readonly Geometry Tier5 = ParseGeo("M 40,380 C 52,364 64,348 80,334 L 152,334 C 168,348 180,364 192,378 C 184,386 175,386 168,380 C 163,390 151,392 142,384 C 135,393 123,394 115,386 C 107,394 94,393 87,384 C 78,392 66,390 60,381 C 52,387 44,386 40,380 Z");
    private static readonly Geometry Tier5Tufts = ParseGeo("M 46,376 C 60,360 76,354 92,362 C 86,376 64,384 46,376 Z M 88,378 C 102,362 128,362 142,378 C 128,388 102,388 88,378 Z M 140,362 C 156,354 172,360 186,376 C 168,384 146,376 140,362 Z");
    private static readonly Geometry Tier5Snow = ParseGeo("M 42,378 C 50,369 60,367 68,372 C 72,375 68,380 62,380 C 56,383 47,384 42,378 Z M 92,380 C 102,373 112,376 120,374 C 128,372 136,375 139,380 C 131,384 122,382 115,385 C 106,386 97,384 92,380 Z M 162,374 C 171,369 183,369 190,377 C 184,383 173,383 167,379 C 163,378 160,376 162,374 Z");
    private static readonly Geometry Tier4Shadow = ParseGeo("M 54,346 C 88,358 144,358 178,346 L 166,332 L 66,332 Z");
    private static readonly Geometry Tier4 = ParseGeo("M 49,340 C 62,320 76,302 92,288 L 140,288 C 156,302 170,320 183,338 C 174,346 164,346 156,339 C 148,348 136,348 128,341 C 119,350 107,349 99,341 C 90,348 78,347 71,339 C 63,346 54,346 49,340 Z");
    private static readonly Geometry Tier4Tufts = ParseGeo("M 56,336 C 70,318 90,316 106,326 C 96,340 72,344 56,336 Z M 124,324 C 142,314 162,318 176,334 C 160,343 134,340 124,324 Z");
    private static readonly Geometry Tier4Snow = ParseGeo("M 51,338 C 60,328 71,328 80,334 C 83,337 78,341 71,340 C 64,343 56,344 51,338 Z M 106,338 C 116,332 128,333 138,337 C 142,340 136,344 129,342 C 122,345 112,344 106,338 Z M 158,332 C 168,326 177,329 182,337 C 175,342 165,342 158,336 Z");
    private static readonly Geometry Tier3Shadow = ParseGeo("M 66,302 C 96,313 136,313 166,302 L 154,288 L 78,288 Z");
    private static readonly Geometry Tier3 = ParseGeo("M 60,296 C 72,276 86,258 100,244 L 132,244 C 146,258 160,276 172,294 C 164,302 154,301 146,294 C 137,304 125,304 116,296 C 107,304 94,303 86,294 C 77,302 66,302 60,296 Z");
    private static readonly Geometry Tier3Tufts = ParseGeo("M 68,292 C 84,274 106,274 122,290 C 108,300 82,300 68,292 Z M 118,280 C 134,270 152,274 166,291 C 150,299 128,296 118,280 Z");
    private static readonly Geometry Tier3Snow = ParseGeo("M 62,294 C 70,285 82,284 92,291 C 86,297 71,299 62,294 Z M 128,292 C 140,284 156,285 170,293 C 162,299 150,298 144,294 C 138,297 132,296 128,292 Z");
    private static readonly Geometry Tier2Shadow = ParseGeo("M 78,256 C 100,266 132,266 154,256 L 144,244 L 88,244 Z");
    private static readonly Geometry Tier2 = ParseGeo("M 73,252 C 84,232 96,216 108,202 L 124,202 C 136,216 148,232 159,250 C 151,258 142,257 134,250 C 125,259 112,259 103,251 C 94,258 82,258 73,252 Z");
    private static readonly Geometry Tier2Snow = ParseGeo("M 75,250 C 84,241 96,241 106,248 C 100,254 84,255 75,250 Z M 130,248 C 139,242 150,242 157,249 C 150,254 138,254 130,248 Z");
    private static readonly Geometry Tier1 = ParseGeo("M 87,212 C 97,192 107,174 116,158 C 125,174 135,192 145,212 C 138,218 130,216 123,210 C 116,218 109,217 103,210 C 96,216 91,217 87,212 Z");
    private static readonly Geometry Tier1Snow = ParseGeo("M 90,210 C 98,201 109,202 118,208 C 127,202 137,203 143,210 C 136,215 127,213 122,209 C 116,214 108,213 103,209 C 98,213 93,213 90,210 Z");
    private static readonly Geometry Garlands = ParseGeo(
        "M 95,196 C 108,207 126,206 138,194 " +
        "M 81,236 C 102,252 130,249 150,232 " +
        "M 68,280 C 98,300 136,296 162,274 " +
        "M 57,324 C 94,346 140,342 174,318 " +
        "M 48,364 C 92,388 144,384 184,358");

    private static readonly Point[] TreeLights =
    [
        new(104, 202), new(128, 200),
        new(90, 242), new(116, 247), new(141, 239),
        new(78, 286), new(108, 293), new(146, 285),
        new(68, 330), new(100, 338), new(134, 336), new(164, 325),
        new(62, 369), new(96, 377), new(136, 376), new(170, 366),
    ];

    private static readonly (double X, double Y, double Scale, double Rot)[] Sunflowers =
    [
        (119, 191, 0.74, -8), (99, 230, 0.86, -14), (135, 233, 0.80, 12),
        (84, 272, 0.92, -11), (122, 269, 0.84, 7), (148, 278, 0.82, 15),
        (74, 316, 0.95, -12), (117, 314, 0.98, 4), (154, 318, 0.90, 11),
        (86, 358, 0.96, -8), (144, 360, 0.93, 12),
    ];

    // Pre-baked static backdrop & tree (drawn in TWO cached GPU commands per frame instead of ~260 Draw calls,
    // while letting the tree shake, tip over, ride on the Golf 2 roof and regrow smoothly!).
    private static readonly DrawingGroup StaticBackdrop = BuildStaticBackdrop();
    private static readonly DrawingGroup StaticTree = BuildStaticTree();

    private static Geometry ParseGeo(string path)
    {
        var g = Geometry.Parse(path);
        g.Freeze();
        return g;
    }

    private static DrawingGroup BuildStaticBackdrop()
    {
        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            dc.DrawGeometry(WinterTheme.GroundFarBrush, null, HillFar);
            dc.DrawGeometry(WinterTheme.GroundMidBrush, null, HillMid);
            dc.DrawGeometry(WinterTheme.GroundFrontBrush, null, HillFront);
            dc.DrawEllipse(WinterTheme.IceShadow, null, new Point(30, 414), 12, 3.2);

            // Antique wrought-iron lantern post & housing
            dc.DrawGeometry(null, WinterTheme.IronPen, LanternPost);
            dc.DrawGeometry(null, WinterTheme.IronThinPen, LanternScroll);
            dc.DrawRoundedRectangle(WinterTheme.HatBody, null, new Rect(22, 410, 12, 5), 2, 2);
            dc.DrawGeometry(WinterTheme.HatBody, null, LanternRoof);
            dc.DrawGeometry(WinterTheme.PureWhite, null, LanternSnow);
            dc.DrawRoundedRectangle(WinterTheme.BulbWarmCore, WinterTheme.IronThinPen, new Rect(36.5, 321, 11, 14), 2, 2);
            dc.DrawRoundedRectangle(WinterTheme.PureWhite, null, new Rect(39, 323, 6, 10), 1.5, 1.5);
            dc.DrawRoundedRectangle(WinterTheme.HatBody, null, new Rect(38, 335, 8, 3), 1, 1);
        }
        group.Freeze();
        return group;
    }

    private static DrawingGroup BuildStaticTree()
    {
        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            // Trunk
            dc.DrawGeometry(WinterTheme.BarkDark, null, Trunk);
            dc.DrawGeometry(WinterTheme.BarkLight, null, TrunkHighlight);

            // 5 scalloped evergreen tiers + sub-tufts + shadows + sculpted snow drapes
            dc.DrawGeometry(WinterTheme.PineShadowBrush, null, BackCore);
            dc.DrawGeometry(WinterTheme.PineMidBrush, null, Tier5);
            dc.DrawGeometry(WinterTheme.PineLightBrush, null, Tier5Tufts);
            dc.DrawGeometry(WinterTheme.SnowDrapeBrush, null, Tier5Snow);
            dc.DrawGeometry(WinterTheme.UnderShadow, null, Tier4Shadow);
            dc.DrawGeometry(WinterTheme.PineMidBrush, null, Tier4);
            dc.DrawGeometry(WinterTheme.PineLightBrush, null, Tier4Tufts);
            dc.DrawGeometry(WinterTheme.SnowDrapeBrush, null, Tier4Snow);
            dc.DrawGeometry(WinterTheme.UnderShadow, null, Tier3Shadow);
            dc.DrawGeometry(WinterTheme.PineMidBrush, null, Tier3);
            dc.DrawGeometry(WinterTheme.PineLightBrush, null, Tier3Tufts);
            dc.DrawGeometry(WinterTheme.SnowDrapeBrush, null, Tier3Snow);
            dc.DrawGeometry(WinterTheme.UnderShadow, null, Tier2Shadow);
            dc.DrawGeometry(WinterTheme.PineLightBrush, null, Tier2);
            dc.DrawGeometry(WinterTheme.SnowDrapeBrush, null, Tier2Snow);
            dc.DrawGeometry(WinterTheme.PineLightBrush, null, Tier1);
            dc.DrawGeometry(WinterTheme.SnowDrapeBrush, null, Tier1Snow);

            // Garland wires + all 12 painterly Team Sunflower blossoms
            dc.DrawGeometry(null, WinterTheme.GarlandPen, Garlands);
            DrawSunflower(dc, 116, 158, 1.48, 0);
            foreach (var (fx, fy, fScale, fRot) in Sunflowers)
                DrawSunflower(dc, fx, fy, fScale, fRot);
        }
        group.Freeze();
        return group;
    }

    public WinterOverlay()
    {
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor);
        SnapsToDevicePixels = false;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        SizeChanged += (_, _) => { if (_running) InvalidateVisual(); };
        WinterTheme.Changed += OnWinterThemeChanged;
    }

    /// <summary>Launches the pixel-art blue snowplow buggy across the top edge of the white sheet.</summary>
    public void TriggerSnowplow()
    {
        if (!WinterTheme.IsEnabled) return;
        if (!_plowActive)
        {
            _plowActive = true;
            _plowX = SidebarWidth - 46;
            _plowWaveHeight = 5.0;
            // Ensure there is a satisfying dusting to push even right after enabling winter mode.
            for (int i = 4; i < HeightmapBins - 4; i++)
            {
                double t = (double)i / HeightmapBins;
                float minSnow = (float)(4.5 + (2.5 * Math.Sin(t * Math.PI * 5.0)));
                if (_sheetSnow[i] < minSnow) _sheetSnow[i] = minSnow;
            }
        }
    }

    /// <summary>Launches the rare Santa &amp; 3-reindeer sleigh fly-by across the top bar midnight sky.</summary>
    public void TriggerSantaSleigh()
    {
        if (!WinterTheme.IsEnabled || _santaActive || !SystemParameters.ClientAreaAnimation) return;
        _santaActive = true;
        _santaProgress = 0;
        _nextSantaAt = _time + 600.0 + (_rng.NextDouble() * 300.0);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is { } win)
        {
            _windowActive = win.IsActive;
            win.StateChanged += OnWindowStateChanged;
            win.Activated += OnWindowActivationChanged;
            win.Deactivated += OnWindowActivationChanged;
        }
        SyncLoop();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is { } win)
        {
            win.StateChanged -= OnWindowStateChanged;
            win.Activated -= OnWindowActivationChanged;
            win.Deactivated -= OnWindowActivationChanged;
        }
        StopLoop();
    }

    private void OnWindowStateChanged(object? sender, EventArgs e) => SyncLoop();

    private void OnWindowActivationChanged(object? sender, EventArgs e)
    {
        _windowActive = Window.GetWindow(this)?.IsActive ?? true;
    }

    private void OnWinterThemeChanged(object? sender, EventArgs e)
    {
        if (WinterTheme.IsEnabled && !_initialized) SeedScene();
        SyncLoop();
        InvalidateVisual();
    }

    private void SyncLoop()
    {
        bool minimized = Window.GetWindow(this)?.WindowState == WindowState.Minimized;
        bool shouldRun = IsLoaded
            && WinterTheme.IsEnabled
            && !minimized
            && !SystemParameters.IsRemoteSession;

        Visibility = WinterTheme.IsEnabled ? Visibility.Visible : Visibility.Collapsed;

        if (shouldRun && !_running)
        {
            if (!_initialized) SeedScene();
            _running = true;
            _clock.Restart();
            _lastSeconds = 0;
            CompositionTarget.Rendering += OnFrame;
        }
        else if (!shouldRun && _running)
        {
            StopLoop();
        }
    }

    private void StopLoop()
    {
        if (!_running) return;
        _running = false;
        CompositionTarget.Rendering -= OnFrame;
        _clock.Stop();
    }

    private void SeedScene()
    {
        _initialized = true;
        double w = ActualWidth > 100 ? ActualWidth : 1280;
        double h = ActualHeight > 100 ? ActualHeight : 840;
        for (int i = 0; i < FlakeCount; i++)
        {
            _flakes[i] = SpawnFlake(w, h, randomY: true);
        }

        // Seed a natural scalloped snow pillow on the top edge of the white sheet.
        for (int i = 0; i < HeightmapBins; i++)
        {
            double t = (double)i / (HeightmapBins - 1);
            double edgeFade = Math.Sin(t * Math.PI);
            double wave = 5.5 + (2.6 * Math.Sin(t * 17.0)) + (1.4 * Math.Cos(t * 31.0));
            _sheetSnow[i] = (float)(wave * Math.Pow(edgeFade, 0.35));
        }

        // Start with 1 charming Team Sunflower Snowman already built so the scene feels alive right away!
        _snowmen.Clear();
        _snowmen.Add(new Snowman
        {
            SlotIndex = 0,
            StyleIndex = 0,
            BirthProgress = 1.0,
            NextBlinkAt = 3.2,
        });
        _stackBalls = 0;
        _nextSantaAt = 600.0 + (_rng.NextDouble() * 300.0);
    }

    private Flake SpawnFlake(double w, double h, bool randomY)
    {
        // 72 % fall inside the left sidebar, 28 % drift across the top bar onto the sheet top edge.
        bool inSidebar = _rng.NextDouble() < 0.72;
        double x = inSidebar
            ? _rng.NextDouble() * (SidebarWidth - 6)
            : SidebarWidth + (_rng.NextDouble() * Math.Max(200, w - SidebarWidth - 16));
        double y = randomY
            ? (inSidebar ? _rng.NextDouble() * h : _rng.NextDouble() * TopBarHeight)
            : -(_rng.NextDouble() * 14);
        bool bokeh = inSidebar && _rng.NextDouble() < 0.14;
        return new Flake
        {
            X = x,
            Y = y,
            Radius = bokeh ? 3.2 + (_rng.NextDouble() * 2.2) : 1.05 + (_rng.NextDouble() * 1.45),
            SpeedY = bokeh ? 16 + (_rng.NextDouble() * 12) : 22 + (_rng.NextDouble() * 26),
            DriftAmp = 6 + (_rng.NextDouble() * 12),
            Phase = _rng.NextDouble() * Math.PI * 2,
            Opacity = bokeh ? 0.55 : 0.45 + (_rng.NextDouble() * 0.45),
            InSidebar = inSidebar,
            IsBokeh = bokeh,
        };
    }

    // ── Smart HitTest: click-through EVERYWHERE except the bottom sidebar snow playground & secret tree hotspots ──

    private Rect TrunkHitRect => new(94, ActualHeight - 78, 44, 42);
    private Rect TopperHitRect => new(94, ActualHeight - 318, 44, 44);
    private Rect MittenHitRect => new(10, ActualHeight - 44, 30, 34);
    private Rect ShovelHitRect => new(42, ActualHeight - 46, 34, 36);

    protected override HitTestResult? HitTestCore(PointHitTestParameters hitTestParameters)
    {
        if (!WinterTheme.IsEnabled || !ShowSidebarScene) return null;
        var p = hitTestParameters.HitPoint;
        if (p.X >= 0 && p.X <= SidebarWidth && p.Y >= ActualHeight - PlaygroundHeight && p.Y <= ActualHeight)
            return new PointHitTestResult(this, p);
        if (_treeState == 0 && ActualHeight >= 520 && TopperHitRect.Contains(p))
            return new PointHitTestResult(this, p);
        return null;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!WinterTheme.IsEnabled || !ShowSidebarScene) return;

        var p = e.GetPosition(this);
        _hoverMitten = MittenHitRect.Contains(p);
        _hoverShovel = ShovelHitRect.Contains(p);
        _hoverTrunk = _treeState == 0 && TrunkHitRect.Contains(p);
        _hoverTopper = _treeState == 0 && TopperHitRect.Contains(p);
        Cursor = (_hoverMitten || _hoverShovel || _hoverTrunk || _hoverTopper || p.Y >= ActualHeight - 96) ? Cursors.Hand : Cursors.Arrow;

        double dx = p.X - _lastMouseX;
        double dy = p.Y - _lastMouseY;
        _lastMouseX = p.X;
        _lastMouseY = p.Y;

        double snowGroundY = ActualHeight - 44;
        bool onSnow = p.X > 76 && p.X < SidebarWidth - 8 && p.Y >= ActualHeight - 115;

        if (_isDraggingRoll)
        {
            AdvanceSnowballRoll(p.X, snowGroundY, dx);
        }
        else if (onSnow && !_hoverMitten && !_hoverShovel && !_hoverTrunk && _snowmen.Count < SnowmanSlots.Length && !_flying.Active)
        {
            // Even WITHOUT clicking: moving quickly across the snowdrift starts rolling a snowball!
            double speed = Math.Abs(dx) + (Math.Abs(dy) * 0.35);
            if (speed > 6.5)
            {
                _fastScrubEnergy = Math.Min(1.0, _fastScrubEnergy + (speed * 0.025));
                if (_fastScrubEnergy > 0.32)
                {
                    if (!_rolling.Active) StartRollingBall(p.X, snowGroundY);
                    AdvanceSnowballRoll(p.X, snowGroundY, dx);
                }
            }
        }
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        if (!WinterTheme.IsEnabled || !ShowSidebarScene) return;

        var p = e.GetPosition(this);
        _lastMouseX = p.X;
        _lastMouseY = p.Y;

        // Secret Gimmick A trigger: 3× click on the Sunflower Crown Topper → Santa Sleigh fly-by!
        if (_treeState == 0 && TopperHitRect.Contains(p))
        {
            _topperClicks++;
            _topperClickDecay = 2.0;
            SpawnSnowBurst(116, ActualHeight - 298, 6, gold: true);
            if (_topperClicks >= 3)
            {
                _topperClicks = 0;
                TriggerSantaSleigh();
            }
            e.Handled = true;
            return;
        }

        // Secret Gimmick B trigger: 3× click on the tree trunk → Axe chop → VW Golf 2 pickup → regrow!
        if (_treeState == 0 && TrunkHitRect.Contains(p))
        {
            ChopTreeTrunk();
            e.Handled = true;
            return;
        }

        if (ShovelHitRect.Contains(p))
        {
            TriggerSnowplow();
            ClearSidebarSnowmen();
            e.Handled = true;
            return;
        }

        if (MittenHitRect.Contains(p))
        {
            // Helpful nudge: if all 3 snowmen exist, make room; otherwise show the rolling hint!
            if (_snowmen.Count >= SnowmanSlots.Length) ClearSidebarSnowmen();
            _hintOpacity = 1.0;
            SpawnSnowBurst(190, ActualHeight - 48, 10, gold: false);
            e.Handled = true;
            return;
        }

        // Start dragging a growing snowball anywhere on the snowdrift!
        if (p.X >= 10 && p.X <= SidebarWidth - 6 && p.Y >= ActualHeight - 120)
        {
            if (_snowmen.Count >= SnowmanSlots.Length) ClearSidebarSnowmen();
            _isDraggingRoll = true;
            CaptureMouse();
            StartRollingBall(p.X, ActualHeight - 44);
            e.Handled = true;
        }
    }

    private void ChopTreeTrunk()
    {
        if (_treeState != 0) return;
        _chopCount++;
        _chopAnim = 1.0;
        double trunkY = ActualHeight - 58;
        SpawnSnowBurst(126, trunkY, 7, gold: true);
        SpawnSnowBurst(116, trunkY - 95, 10, gold: false);

        if (_chopCount >= 3)
        {
            _treeState = 1; // Falling!
            _treePhaseTime = 0;
            _chopCount = 0;
        }
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (!_isDraggingRoll) return;
        _isDraggingRoll = false;
        if (IsMouseCaptured) ReleaseMouseCapture();

        if (_rolling.Active)
        {
            if (_rolling.Radius >= _rolling.TargetRadius * 0.55)
                LaunchRolledBallToStack();
            else
                CancelRollingBall();
        }
        e.Handled = true;
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverMitten = false;
        _hoverShovel = false;
        _hoverTrunk = false;
        _hoverTopper = false;
        _fastScrubEnergy = 0;
        if (!_isDraggingRoll && _rolling.Active)
        {
            if (_rolling.Radius >= _rolling.TargetRadius * 0.55)
                LaunchRolledBallToStack();
            else
                CancelRollingBall();
        }
    }

    private void StartRollingBall(double x, double groundY)
    {
        if (_flying.Active || _snowmen.Count >= SnowmanSlots.Length) return;
        int slotIdx = _snowmen.Count;
        double scale = SnowmanSlots[slotIdx].Scale;
        double targetRadius = _stackBalls switch
        {
            0 => 22.0 * scale,
            1 => 16.0 * scale,
            _ => 11.8 * scale,
        };
        _rolling = new RollingBall
        {
            Active = true,
            X = Math.Clamp(x, 22, SidebarWidth - 20),
            GroundY = groundY,
            Radius = 4.8,
            TargetRadius = targetRadius,
            Angle = 0,
            IdleTime = 0,
        };
        _rollTrail.Clear();
        _rollTrail.Add(new Point(_rolling.X, groundY));
        _hintOpacity = 1.0;
    }

    private void AdvanceSnowballRoll(double targetX, double groundY, double dx)
    {
        if (!_rolling.Active) return;
        double clampedX = Math.Clamp(targetX, 20, SidebarWidth - 18);
        double step = Math.Abs(dx);
        _rolling.X = clampedX;
        _rolling.GroundY = groundY;
        _rolling.IdleTime = 0;

        if (step > 0.3)
        {
            // Physics: rolling grows the radius smoothly & rotates the ball by dx / r!
            _rolling.Angle += dx / Math.Max(6.0, _rolling.Radius);
            _rolling.Radius = Math.Min(_rolling.TargetRadius, _rolling.Radius + (step * 0.095));

            if (_rollTrail.Count == 0 || Math.Abs(_rollTrail[^1].X - clampedX) > 4.0)
            {
                _rollTrail.Add(new Point(clampedX, groundY + 2));
                if (_rollTrail.Count > 22) _rollTrail.RemoveAt(0);
            }

            // Spray tiny snow crumbs as the ball rolls!
            if (_rng.NextDouble() < 0.45 && _particles.Count < 90)
            {
                _particles.Add(new Particle
                {
                    X = clampedX - (Math.Sign(dx) * _rolling.Radius * 0.5),
                    Y = groundY - 2,
                    Vx = (-Math.Sign(dx) * (18 + (_rng.NextDouble() * 34))) + ((_rng.NextDouble() - 0.5) * 20),
                    Vy = -(26 + (_rng.NextDouble() * 44)),
                    Radius = 1.4 + (_rng.NextDouble() * 1.8),
                    Life = 0.48,
                    MaxLife = 0.48,
                    IsGold = false,
                });
            }
        }

        // As soon as the ball reaches full size, hop it straight onto the snowman stack!
        if (_rolling.Radius >= _rolling.TargetRadius - 0.15)
        {
            _isDraggingRoll = false;
            if (IsMouseCaptured) ReleaseMouseCapture();
            LaunchRolledBallToStack();
        }
    }

    private void LaunchRolledBallToStack()
    {
        if (!_rolling.Active || _snowmen.Count >= SnowmanSlots.Length) return;
        int slotIdx = _snowmen.Count;
        var (slotX, scale) = SnowmanSlots[slotIdx];
        double baseY = ActualHeight - 40;
        double targetY = _stackBalls switch
        {
            0 => baseY - (20 * scale),
            1 => baseY - (51 * scale),
            _ => baseY - (75 * scale),
        };

        _flying = new FlyingBall
        {
            Active = true,
            StartX = _rolling.X,
            StartY = _rolling.GroundY - _rolling.Radius,
            TargetX = slotX,
            TargetY = targetY,
            Radius = _rolling.TargetRadius,
            Progress = 0,
        };
        _rolling.Active = false;
        _fastScrubEnergy = 0;
        _rollTrail.Clear();
    }

    private void CancelRollingBall()
    {
        SpawnSnowBurst(_rolling.X, _rolling.GroundY - _rolling.Radius, 7, gold: false);
        _rolling.Active = false;
        _fastScrubEnergy = 0;
        _rollTrail.Clear();
    }

    private void ClearSidebarSnowmen()
    {
        double baseY = ActualHeight - 48;
        foreach (var sm in _snowmen)
        {
            var (sx, _) = SnowmanSlots[sm.SlotIndex];
            SpawnSnowBurst(sx, baseY - 25, 16, gold: false);
        }
        _snowmen.Clear();
        _stackBalls = 0;
        _rolling.Active = false;
        _flying.Active = false;
        _rollTrail.Clear();
    }

    private void SpawnSnowBurst(double x, double y, int count, bool gold)
    {
        for (int i = 0; i < count && _particles.Count < 110; i++)
        {
            double ang = _rng.NextDouble() * Math.PI * 2;
            double spd = 30 + (_rng.NextDouble() * (gold ? 95 : 65));
            _particles.Add(new Particle
            {
                X = x,
                Y = y,
                Vx = Math.Cos(ang) * spd,
                Vy = (Math.Sin(ang) * spd) - 35,
                Radius = gold ? 2.0 + (_rng.NextDouble() * 2.2) : 1.8 + (_rng.NextDouble() * 2.0),
                Life = gold ? 0.85 : 0.55,
                MaxLife = gold ? 0.85 : 0.55,
                IsGold = gold,
            });
        }
    }

    // ── Frame Update Loop ──

    private void OnFrame(object? sender, EventArgs e)
    {
        if (!_running || ActualWidth <= 0 || ActualHeight <= 0) return;

        double now = _clock.Elapsed.TotalSeconds;
        double rawDt = Math.Max(0.0, now - _lastSeconds);
        _lastSeconds = now;

        // Adaptive FPS throttle so leaving winter mode on all day stays < 1 % CPU even on 144 Hz / 240 Hz monitors:
        //   · 60 FPS during active motion (rolling snowball, flying ball, snowplow driving, snowman pop)
        //   · 30 FPS during calm ambient snowfall while window is focused
        //   · 10 FPS while window is in the background (saves battery while working in other apps)
        bool highMotion = _rolling.Active || _flying.Active || _plowActive || _santaActive || _treeState != 0 || _chopAnim > 0 || _stackBounce > 0 || _particles.Count > 0;
        double minInterval = highMotion ? (1.0 / 60.0) : _windowActive ? (1.0 / 30.0) : (1.0 / 10.0);
        _renderAccum += rawDt;
        if (_renderAccum < minInterval) return;

        double dt = Math.Min(0.1, _renderAccum);
        _renderAccum = 0;
        _time += dt;
        _windPhase += dt * 0.85;

        double w = ActualWidth;
        double h = ActualHeight;

        // 1. Update soft white-dot snowfall & deposit onto the white sheet top edge.
        double sheetLeft = SidebarWidth + 6;
        double sheetWidth = Math.Max(100, w - sheetLeft - SheetRightInset - 6);
        float maxSnow = 0;

        for (int i = 0; i < FlakeCount; i++)
        {
            ref var f = ref _flakes[i];
            f.Y += f.SpeedY * dt;
            f.X += Math.Sin((_time * 1.1) + f.Phase) * f.DriftAmp * dt;

            if (f.InSidebar)
            {
                if (f.Y > h - 32 || f.X < -6 || f.X > SidebarWidth + 4)
                    f = SpawnFlake(w, h, randomY: false);
            }
            else
            {
                if (f.Y >= TopBarHeight - 2)
                {
                    int bin = (int)Math.Clamp((f.X - sheetLeft) / sheetWidth * (HeightmapBins - 1), 1, HeightmapBins - 2);
                    _sheetSnow[bin] = Math.Min(18f, _sheetSnow[bin] + 0.34f);
                    _sheetSnow[bin - 1] = Math.Min(18f, _sheetSnow[bin - 1] + 0.14f);
                    _sheetSnow[bin + 1] = Math.Min(18f, _sheetSnow[bin + 1] + 0.14f);
                    f = SpawnFlake(w, h, randomY: false);
                }
            }
        }

        // Smooth snow heightmap slightly & auto-trigger snowplow if snow piles high!
        for (int i = 1; i < HeightmapBins - 1; i++)
        {
            if (_sheetSnow[i] > maxSnow) maxSnow = _sheetSnow[i];
        }
        if (maxSnow > 15.8f && !_plowActive && SystemParameters.ClientAreaAnimation)
        {
            TriggerSnowplow();
        }

        // 2. Update Pixel-Art Blue Snowplow Buggy driving across the top edge of the white sheet!
        if (_plowActive)
        {
            double plowSpeed = 135.0; // px/sec – charming, unhurried chug!
            _plowX += plowSpeed * dt;
            double bladeTipX = _plowX + 64;
            int bladeBin = (int)((bladeTipX - sheetLeft) / sheetWidth * (HeightmapBins - 1));

            if (bladeBin >= 0 && bladeBin < HeightmapBins)
            {
                float cleared = 0;
                for (int b = Math.Max(0, bladeBin - 6); b <= bladeBin; b++)
                {
                    cleared += _sheetSnow[b];
                    _sheetSnow[b] *= 0.12f;
                }
                _plowWaveHeight = Math.Clamp((_plowWaveHeight * 0.94) + (cleared * 0.18), 5.0, 21.0);

                // Push mass gently ahead of the blade.
                for (int k = 1; k <= 8 && bladeBin + k < HeightmapBins; k++)
                {
                    float ridge = (float)(_plowWaveHeight * Math.Exp(-k * 0.28));
                    if (_sheetSnow[bladeBin + k] < ridge) _sheetSnow[bladeBin + k] = ridge;
                }

                // Spray white snow arcs over the plow blade + puff exhaust behind the tractor!
                if (_rng.NextDouble() < 0.72 && _particles.Count < 110)
                {
                    _particles.Add(new Particle
                    {
                        X = bladeTipX + 2,
                        Y = TopBarHeight - 8 - (_rng.NextDouble() * 8),
                        Vx = 28 + (_rng.NextDouble() * 54),
                        Vy = -(36 + (_rng.NextDouble() * 52)),
                        Radius = 1.6 + (_rng.NextDouble() * 2.0),
                        Life = 0.55,
                        MaxLife = 0.55,
                        IsGold = false,
                    });
                }
            }

            if (_plowX > w + 48)
            {
                _plowActive = false;
                _plowWaveHeight = 0;
            }
        }

        // 3. Update rolling idle timeout (for no-click fast scrub).
        if (_rolling.Active && !_isDraggingRoll)
        {
            _rolling.IdleTime += dt;
            _fastScrubEnergy = Math.Max(0, _fastScrubEnergy - (dt * 0.9));
            if (_rolling.IdleTime > 0.45)
            {
                if (_rolling.Radius >= _rolling.TargetRadius * 0.55) LaunchRolledBallToStack();
                else CancelRollingBall();
            }
        }

        // 4. Update parabolic hop for stacked snowball → snowman birth on 3rd ball!
        if (_flying.Active)
        {
            _flying.Progress += dt * 2.75;
            if (_flying.Progress >= 1.0)
            {
                _flying.Active = false;
                _stackBalls++;
                _stackBounce = 1.0;
                SpawnSnowBurst(_flying.TargetX, _flying.TargetY, 12, gold: false);

                if (_stackBalls >= 3 && _snowmen.Count < SnowmanSlots.Length)
                {
                    int slotIdx = _snowmen.Count;
                    _snowmen.Add(new Snowman
                    {
                        SlotIndex = slotIdx,
                        StyleIndex = slotIdx % 3,
                        BirthProgress = 0.0,
                        NextBlinkAt = _time + 2.5 + (_rng.NextDouble() * 3.0),
                    });
                    _stackBalls = 0;
                    // Celebratory golden Team Sunflower sparkle burst!
                    SpawnSnowBurst(_flying.TargetX, _flying.TargetY - 8, 22, gold: true);
                }
            }
        }

        if (_stackBounce > 0) _stackBounce = Math.Max(0, _stackBounce - (dt * 3.2));
        if (_hintOpacity > 0 && !_rolling.Active) _hintOpacity = Math.Max(0, _hintOpacity - (dt * 0.45));

        // 5. Update built snowmen (birth pop animation + adorable periodic eye blink).
        for (int i = 0; i < _snowmen.Count; i++)
        {
            var sm = _snowmen[i];
            if (sm.BirthProgress < 1.0) sm.BirthProgress = Math.Min(1.0, sm.BirthProgress + (dt * 2.6));
            if (_time >= sm.NextBlinkAt)
            {
                sm.BlinkTimer = 0.14;
                sm.NextBlinkAt = _time + 3.0 + (_rng.NextDouble() * 4.2);
            }
            if (sm.BlinkTimer > 0) sm.BlinkTimer = Math.Max(0, sm.BlinkTimer - dt);
            _snowmen[i] = sm;
        }

        // 6. Update Gimmick A: Rare Santa & Reindeer Sleigh fly-by across the top bar!
        if (_topperClickDecay > 0)
        {
            _topperClickDecay -= dt;
            if (_topperClickDecay <= 0) _topperClicks = 0;
        }
        if (!_santaActive && _windowActive && _time >= _nextSantaAt)
        {
            TriggerSantaSleigh();
        }
        if (_santaActive)
        {
            _santaProgress += dt / 4.2;
            if (_santaProgress >= 1.0)
            {
                _santaActive = false;
            }
            else if (_rng.NextDouble() < 0.65 && _particles.Count < 110)
            {
                double sx = -150 + (_santaProgress * (w + 300));
                double sy = 38 - (Math.Sin(_santaProgress * Math.PI) * 20);
                _particles.Add(new Particle
                {
                    X = sx + 8,
                    Y = sy + 16 + ((_rng.NextDouble() - 0.5) * 6),
                    Vx = -(20 + (_rng.NextDouble() * 35)),
                    Vy = 8 + (_rng.NextDouble() * 18),
                    Radius = 1.4 + (_rng.NextDouble() * 1.8),
                    Life = 0.72,
                    MaxLife = 0.72,
                    IsGold = true,
                });
            }
        }

        // 7. Update Gimmick B: Axe chop → Timber → VW Golf 2 pickup → Sprout regrows!
        if (_chopAnim > 0) _chopAnim = Math.Max(0, _chopAnim - (dt * 2.9));
        if (_treeState != 0)
        {
            _treePhaseTime += dt;
            double topY = h - 456;
            switch (_treeState)
            {
                case 1: // Falling (0.75 s)
                    if (_treePhaseTime >= 0.75)
                    {
                        SpawnSnowBurst(212, topY + 392, 18, gold: false);
                        _treeState = 2; // GolfArriving
                        _treePhaseTime = 0;
                        _golfX = -225;
                    }
                    break;
                case 2: // GolfArriving (1.35 s, pulls smoothly in from left to x=34)
                {
                    double t = Math.Min(1.0, _treePhaseTime / 1.35);
                    double ease = 1.0 - Math.Pow(1.0 - t, 3);
                    double nextX = -225 + (259 * ease);
                    _golfWheelDeg += (nextX - _golfX) * 3.8;
                    _golfX = nextX;
                    if (t >= 1.0)
                    {
                        _treeState = 3; // GolfLoading (strap tree onto roof!)
                        _treePhaseTime = 0;
                        SpawnSnowBurst(128, topY + 332, 10, gold: false);
                    }
                    break;
                }
                case 3: // GolfLoading (0.55 s)
                    if (_treePhaseTime >= 0.55)
                    {
                        _treeState = 4; // GolfDeparting
                        _treePhaseTime = 0;
                    }
                    break;
                case 4: // GolfDeparting (1.75 s, chugs out right behind the white sheet!)
                {
                    double t = Math.Min(1.0, _treePhaseTime / 1.75);
                    double ease = t * t * (2.2 - (1.2 * t));
                    double nextX = 34 + (310 * ease);
                    _golfWheelDeg += (nextX - _golfX) * 3.8;
                    _golfX = nextX;
                    if (_rng.NextDouble() < 0.45 && _particles.Count < 110 && _golfX < SidebarWidth + 10)
                    {
                        _particles.Add(new Particle
                        {
                            X = _golfX + 12,
                            Y = topY + 402,
                            Vx = -(18 + (_rng.NextDouble() * 24)),
                            Vy = -(14 + (_rng.NextDouble() * 18)),
                            Radius = 2.5 + (_rng.NextDouble() * 2.5),
                            Life = 0.55,
                            MaxLife = 0.55,
                            IsGold = false,
                        });
                    }
                    if (t >= 1.0)
                    {
                        _treeState = 5; // Regrowing
                        _treePhaseTime = 0;
                        SpawnSnowBurst(116, topY + 398, 16, gold: true);
                    }
                    break;
                }
                case 5: // Regrowing (2.2 s: 0.45 s beat → sprout pops & springs up to full Sunflower tree!)
                    if (_treePhaseTime >= 2.2)
                    {
                        _treeState = 0;
                        _treePhaseTime = 0;
                        SpawnSnowBurst(116, topY + 158, 14, gold: true);
                    }
                    break;
            }
        }

        // 8. Update particles (snow spray, snow crumbs, wood chips, golden sparkles).
        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            var pt = _particles[i];
            pt.Life -= dt;
            if (pt.Life <= 0)
            {
                _particles.RemoveAt(i);
                continue;
            }
            pt.X += pt.Vx * dt;
            pt.Y += pt.Vy * dt;
            pt.Vy += (pt.IsGold ? 65.0 : 145.0) * dt;
            _particles[i] = pt;
        }

        InvalidateVisual();
    }

    // ════════════════════════════════════════════════════════════════════════
    // RENDERING (single DrawingContext pass – crisp, zero visual-tree bloat!)
    // ════════════════════════════════════════════════════════════════════════

    protected override void OnRender(DrawingContext dc)
    {
        if (!WinterTheme.IsEnabled || ActualWidth <= 0 || ActualHeight <= 0) return;

        double w = ActualWidth;
        double h = ActualHeight;

        // 1. Soft white-dot snowfall in the shell (sidebar + topbar only).
        DrawSnowfall(dc);

        // 2. Animated 3-swag warm fairy string lights across the free middle of the top bar.
        DrawTopBarStringLights(dc, w);

        // 2b. Rare Santa & 3-reindeer sleigh flying across the midnight top bar sky!
        if (_santaActive) DrawSantaSleigh(dc, w);

        // 3. Dynamic snow pillow along the top edge of the white sheet + pixel-art snowplow buggy!
        DrawSheetSnowAndPlow(dc, w);

        // 4. Sidebar winter diorama: lush Team Sunflower tree, lantern, snowdrift, snowmen & rolling motion!
        if (ShowSidebarScene && h >= 520)
        {
            DrawSidebarDiorama(dc, h);
        }

        // 5. Foreground spray & golden celebration sparkle particles.
        DrawParticles(dc);
    }

    private void DrawSnowfall(DrawingContext dc)
    {
        for (int i = 0; i < FlakeCount; i++)
        {
            ref readonly var f = ref _flakes[i];
            if (f.IsBokeh)
            {
                dc.PushOpacity(f.Opacity);
                dc.DrawEllipse(WinterTheme.SoftFlakeBrush, null, new Point(f.X, f.Y), f.Radius, f.Radius);
                dc.Pop();
            }
            else
            {
                dc.PushOpacity(f.Opacity);
                dc.DrawEllipse(WinterTheme.PureWhite, null, new Point(f.X, f.Y), f.Radius, f.Radius);
                dc.Pop();
            }
        }
    }

    private void DrawTopBarStringLights(DrawingContext dc, double windowWidth)
    {
        double left = 216;
        double right = Math.Max(left + 160, windowWidth - 430);
        if (right - left < 180) return;

        double span = right - left;
        double sway = Math.Sin(_windPhase) * 2.4;

        // Three graceful catenary swags anchored along the top window edge.
        double p0 = left;
        double p1 = left + (span * 0.32);
        double p2 = left + (span * 0.70);
        double p3 = right;

        var wire = new StreamGeometry();
        using (var ctx = wire.Open())
        {
            ctx.BeginFigure(new Point(p0, 0), false, false);
            ctx.QuadraticBezierTo(new Point(((p0 + p1) * 0.5) + sway, 32), new Point(p1, 3), true, false);
            ctx.QuadraticBezierTo(new Point(((p1 + p2) * 0.5) - (sway * 1.15), 40), new Point(p2, 4), true, false);
            ctx.QuadraticBezierTo(new Point(((p2 + p3) * 0.5) + sway, 31), new Point(p3, 1), true, false);
        }
        dc.DrawGeometry(null, WinterTheme.WireDarkPen, wire);
        dc.DrawGeometry(null, WinterTheme.WireHighlightPen, wire);

        // Draw warm glowing teardrop bulbs along each swag.
        DrawSwagBulbs(dc, p0, 0, ((p0 + p1) * 0.5) + sway, 32, p1, 3, 4, 0);
        DrawSwagBulbs(dc, p1, 3, ((p1 + p2) * 0.5) - (sway * 1.15), 40, p2, 4, 5, 4);
        DrawSwagBulbs(dc, p2, 4, ((p2 + p3) * 0.5) + sway, 31, p3, 1, 4, 9);
    }

    private void DrawSwagBulbs(DrawingContext dc, double x0, double y0, double cx, double cy, double x1, double y1, int count, int seedOffset)
    {
        for (int i = 1; i <= count; i++)
        {
            double t = (double)i / (count + 1);
            double omt = 1.0 - t;
            double bx = (omt * omt * x0) + (2 * omt * t * cx) + (t * t * x1);
            double by = (omt * omt * y0) + (2 * omt * t * cy) + (t * t * y1);

            // Tangent angle for natural bulb hang + gentle breeze swing
            double dx = (2 * omt * (cx - x0)) + (2 * t * (x1 - cx));
            double dy = (2 * omt * (cy - y0)) + (2 * t * (y1 - cy));
            double deg = (Math.Atan2(dy, dx) * 180.0 / Math.PI) * 0.42;

            int kind = (i + seedOffset) % 3;
            double twinkle = 0.84 + (0.16 * Math.Sin((_time * 2.1) + ((i + seedOffset) * 1.7)));
            var halo = kind == 0 ? WinterTheme.BulbHaloGold : kind == 1 ? WinterTheme.BulbHaloWarm : WinterTheme.BulbHaloPeach;
            var core = kind == 0 ? WinterTheme.BulbGoldCore : kind == 1 ? WinterTheme.BulbWarmCore : WinterTheme.BulbPeachCore;

            dc.PushTransform(new TranslateTransform(bx, by));
            dc.PushTransform(new RotateTransform(deg));

            dc.PushOpacity(twinkle);
            dc.DrawEllipse(halo, null, new Point(0, 6.2), 16.5, 16.5);
            dc.Pop();

            // Socket + glowing teardrop glass bulb + specular highlight
            dc.DrawRoundedRectangle(WinterTheme.SocketBrush, null, new Rect(-1.6, -0.4, 3.2, 3.2), 0.7, 0.7);
            dc.DrawEllipse(core, null, new Point(0, 6.0), 2.5, 3.5);
            dc.DrawEllipse(WinterTheme.PureWhite, null, new Point(-0.7, 4.9), 0.75, 1.3);

            dc.Pop();
            dc.Pop();
        }
    }

    private void DrawSheetSnowAndPlow(DrawingContext dc, double windowWidth)
    {
        double sheetLeft = SidebarWidth + 6;
        double sheetWidth = Math.Max(100, windowWidth - sheetLeft - SheetRightInset - 6);
        double baseY = TopBarHeight + 1.0;

        // Draw dynamic snow heightmap pillow along the rounded top edge of the white sheet.
        var snowGeo = new StreamGeometry();
        using (var ctx = snowGeo.Open())
        {
            ctx.BeginFigure(new Point(sheetLeft, baseY), true, true);
            for (int i = 0; i < HeightmapBins; i++)
            {
                double x = sheetLeft + ((double)i / (HeightmapBins - 1) * sheetWidth);
                double y = baseY - _sheetSnow[i];
                ctx.LineTo(new Point(x, y), true, false);
            }
            ctx.LineTo(new Point(sheetLeft + sheetWidth, baseY + 1.5), true, false);
            ctx.LineTo(new Point(sheetLeft, baseY + 1.5), true, false);
        }
        dc.DrawGeometry(WinterTheme.SnowDrapeBrush, WinterTheme.SnowEdgePen, snowGeo);

        // Draw Pixel-Art Blue Snowplow Buggy when plowing!
        if (_plowActive)
        {
            bool beaconOn = ((int)(_time * 4.5) % 2) == 0;
            double spriteW = 66;
            double spriteH = 38;
            double drawY = baseY - spriteH + 1;

            if (beaconOn)
            {
                dc.DrawEllipse(WinterTheme.BeaconHalo, null, new Point(_plowX + 24, drawY + 3), 18, 18);
            }

            // Soft chugging exhaust cloud behind the tractor
            double puff = (_time * 3.0) % 1.0;
            dc.PushOpacity(0.32 * (1.0 - puff));
            dc.DrawEllipse(WinterTheme.PureWhite, null, new Point(_plowX - (puff * 14), drawY + 13 - (puff * 10)), 2.8 + (puff * 3.5), 2.8 + (puff * 3.5));
            dc.Pop();

            var sprite = beaconOn ? WinterTheme.SnowplowBeaconOn : WinterTheme.SnowplowBeaconOff;
            dc.DrawImage(sprite, new Rect(_plowX, drawY, spriteW, spriteH));
        }
    }

    private void DrawSidebarDiorama(DrawingContext dc, double windowHeight)
    {
        double topY = windowHeight - 456;
        dc.PushTransform(new TranslateTransform(0, topY));

        // 1. Pre-baked static backdrop (hills & antique lantern post)
        dc.DrawDrawing(StaticBackdrop);

        // 2. Dynamic breathing warm lantern glow
        double lanternPulse = 0.90 + (0.10 * Math.Sin(_time * 2.7));
        dc.PushOpacity(0.42 * lanternPulse);
        dc.DrawEllipse(WinterTheme.LanternGlow, null, new Point(46, 412), 52, 14);
        dc.Pop();
        dc.PushOpacity(lanternPulse);
        dc.DrawEllipse(WinterTheme.LanternGlow, null, new Point(42, 330), 62, 62);
        dc.Pop();

        // 3. Team Sunflower Tree + Secret Axe Chop → VW Golf 2 Pickup → Regrow sequence!
        DrawTreeAndGolfSequence(dc);

        // 4. Built snowmen (up to 3, each with cozy outfit, blinking eyes & wave!)
        for (int i = 0; i < _snowmen.Count; i++)
        {
            DrawSnowman(dc, _snowmen[i], 418);
        }

        // 5. In-progress stacked snowballs (1/3 or 2/3) before the 3rd ball pops the snowman!
        if (_stackBalls > 0 && _snowmen.Count < SnowmanSlots.Length)
        {
            DrawPartialSnowmanStack(dc, _snowmen.Count, 418);
        }

        // 6. Rolling snow trail + currently rolling growing snowball!
        if (_rollTrail.Count >= 2)
        {
            var trail = new StreamGeometry();
            using (var ctx = trail.Open())
            {
                ctx.BeginFigure(new Point(_rollTrail[0].X, _rollTrail[0].Y - topY), false, false);
                for (int i = 1; i < _rollTrail.Count; i++)
                    ctx.LineTo(new Point(_rollTrail[i].X, _rollTrail[i].Y - topY), true, false);
            }
            dc.DrawGeometry(null, WinterTheme.TrailPen, trail);
        }

        if (_rolling.Active)
        {
            double localY = _rolling.GroundY - topY;
            DrawRollingSnowball(dc, _rolling.X, localY - _rolling.Radius, _rolling.Radius, _rolling.Angle, _rolling.Radius / _rolling.TargetRadius);
        }

        // 7. Parabolic flying snowball arcing onto the snowman stack!
        if (_flying.Active)
        {
            double t = _flying.Progress;
            double x = _flying.StartX + ((_flying.TargetX - _flying.StartX) * t);
            double arcHeight = 46.0 * Math.Sin(t * Math.PI);
            double y = (_flying.StartY + ((_flying.TargetY - _flying.StartY) * t)) - arcHeight - topY;
            DrawShadedSnowball(dc, x, y, _flying.Radius);
        }

        // 8. Pixel-Art Blue Mitten & Snow Shovel sitting cleanly in the bottom-left snowdrift!
        DrawSidebarTools(dc);

        dc.Pop();
    }

    private void DrawSantaSleigh(DrawingContext dc, double windowWidth)
    {
        double sx = -150 + (_santaProgress * (windowWidth + 300));
        double sy = 34 - (Math.Sin(_santaProgress * Math.PI) * 20);
        double tiltDeg = -8.0 * Math.Cos(_santaProgress * Math.PI);

        dc.PushClip(new RectangleGeometry(new Rect(0, 0, windowWidth, TopBarHeight + 14)));
        dc.PushTransform(new TranslateTransform(sx, sy));
        dc.PushTransform(new RotateTransform(tiltDeg, 70, 14));
        dc.DrawImage(WinterTheme.SantaSleighSprite, new Rect(0, 0, 140, 28));
        // Rudolph's glowing red nose halo at the front!
        dc.DrawEllipse(WinterTheme.RudolphHalo, null, new Point(139, 5), 11, 11);
        dc.Pop();
        dc.Pop();
        dc.Pop();
    }

    private void DrawTreeAndGolfSequence(DrawingContext dc)
    {
        // Clip cleanly at SidebarWidth so the Golf 2 drives neatly behind the white sheet!
        dc.PushClip(new RectangleGeometry(new Rect(0, 0, SidebarWidth, 460)));

        if (_treeState == 0)
        {
            // Normal standing Team Sunflower Tree (with subtle shake if just chopped!)
            double shakeDeg = _chopAnim > 0 ? Math.Sin(_chopAnim * Math.PI * 3.0) * 5.2 * _chopAnim : 0;
            dc.DrawEllipse(WinterTheme.IceShadow, null, new Point(116, 414), 56, 8);

            dc.PushTransform(new RotateTransform(shakeDeg, 116, 414));
            double starPulse = 0.88 + (0.12 * Math.Sin(_time * 2.2));
            dc.PushOpacity(starPulse);
            dc.DrawEllipse(WinterTheme.StarAura, null, new Point(116, 158), 44, 44);
            dc.Pop();

            dc.DrawDrawing(StaticTree);
            dc.DrawEllipse(WinterTheme.PureWhite, null, new Point(116, 414), 16, 3.8);

            // Visible V-notch carved into trunk after chop 1 or 2
            if (_chopCount > 0)
            {
                double depth = _chopCount == 1 ? 6 : 11;
                var notch = new StreamGeometry();
                using (var ctx = notch.Open())
                {
                    ctx.BeginFigure(new Point(127, 393), true, true);
                    ctx.LineTo(new Point(127 - depth, 398), true, false);
                    ctx.LineTo(new Point(127, 403), true, false);
                }
                dc.DrawGeometry(WinterTheme.NightSkyBrush, null, notch);
            }

            // Twinkling tree fairy dots
            for (int i = 0; i < TreeLights.Length; i++)
            {
                var pt = TreeLights[i];
                double glow = 0.65 + (0.35 * Math.Sin((_time * 2.8) + (i * 1.3)));
                dc.PushOpacity(glow);
                dc.DrawEllipse(WinterTheme.BulbHaloWarm, null, pt, 6.2, 6.2);
                dc.DrawEllipse(WinterTheme.PureWhite, null, pt, 1.5, 1.5);
                dc.Pop();
            }
            dc.Pop();

            // Forged lumberjack axe swinging into the trunk on click!
            if (_chopAnim > 0)
            {
                double swingDeg = -58 + ((1.0 - _chopAnim) * 48);
                dc.PushTransform(new TranslateTransform(124, 376));
                dc.PushTransform(new RotateTransform(swingDeg, 36, 14));
                dc.DrawDrawing(WinterTheme.AxeDrawing);
                dc.Pop();
                dc.Pop();
            }
        }
        else if (_treeState == 1)
        {
            // Timber! Tipping smoothly from 0° to 84° onto the snowdrift
            DrawStump(dc, 116, 414);
            double t = Math.Min(1.0, _treePhaseTime / 0.75);
            double angle = 84.0 * t * t;
            dc.DrawEllipse(WinterTheme.IceShadow, null, new Point(116 + (t * 68), 416), 56, 7);
            dc.PushTransform(new RotateTransform(angle, 116, 406));
            dc.DrawDrawing(StaticTree);
            dc.Pop();
        }
        else if (_treeState is 2 or 3 or 4)
        {
            // Wooden stump stays in the snow while the Tornado-Red VW Golf 2 pulls in & hauls the tree off!
            DrawStump(dc, 116, 414);

            // Fallen tree lying on snow (state 2) → hopping onto roof (state 3) → strapped on roof (state 4)
            if (_treeState == 2)
            {
                dc.PushTransform(new RotateTransform(84, 116, 406));
                dc.DrawDrawing(StaticTree);
                dc.Pop();
            }

            // Draw our 1:1 VW Golf 2 (scaled nicely to ~185 px wide in the 300 px sidebar!)
            const double carScale = 0.86;
            double carTopY = 286;

            // Tree strapped horizontally on top of the Golf 2 roof rack!
            if (_treeState is 3 or 4)
            {
                double hop = _treeState == 3 ? Math.Sin(Math.Min(1.0, _treePhaseTime / 0.55) * Math.PI) * 24 : 0;
                double loadT = _treeState == 3 ? Math.Min(1.0, _treePhaseTime / 0.55) : 1.0;
                double tx = 116 + ((_golfX + 54 - 116) * loadT);
                double ty = 406 + ((carTopY + 68 - 406) * loadT) - hop;
                double treeS = 1.0 - (0.36 * loadT);

                dc.PushTransform(new TranslateTransform(tx, ty));
                dc.PushTransform(new RotateTransform(87));
                dc.PushTransform(new ScaleTransform(treeS, treeS));
                dc.PushTransform(new TranslateTransform(-116, -406));
                dc.DrawDrawing(StaticTree);
                dc.Pop();
                dc.Pop();
                dc.Pop();
                dc.Pop();
            }

            dc.DrawEllipse(WinterTheme.IceShadow, null, new Point(_golfX + 98, 418), 80, 6);
            dc.PushTransform(new TranslateTransform(_golfX, carTopY));
            dc.PushTransform(new ScaleTransform(carScale, carScale));
            dc.DrawDrawing(WinterTheme.Golf2BodyDrawing);

            // Golden tie-down straps when tree is loaded on roof rack!
            if (_treeState == 4 || (_treeState == 3 && _treePhaseTime > 0.35))
            {
                dc.DrawRoundedRectangle(WinterTheme.SunflowerGold, null, new Rect(64, 67, 2.6, 15), 1, 1);
                dc.DrawRoundedRectangle(WinterTheme.SunflowerGold, null, new Rect(108, 67, 2.6, 15), 1, 1);
            }

            // Spinning multi-slot Golf 2 alloy wheels!
            dc.PushTransform(new TranslateTransform(56, 136));
            dc.PushTransform(new RotateTransform(_golfWheelDeg));
            dc.DrawDrawing(WinterTheme.Golf2WheelDrawing);
            dc.Pop();
            dc.Pop();

            dc.PushTransform(new TranslateTransform(170, 136));
            dc.PushTransform(new RotateTransform(_golfWheelDeg));
            dc.DrawDrawing(WinterTheme.Golf2WheelDrawing);
            dc.Pop();
            dc.Pop();

            dc.Pop();
            dc.Pop();
        }
        else if (_treeState == 5)
        {
            // Fresh sapling pops out of the snow & springs elastically back into the full Sunflower tree!
            double t = Math.Clamp((_treePhaseTime - 0.45) / 1.75, 0, 1);
            if (t <= 0)
            {
                DrawStump(dc, 116, 414);
            }
            else
            {
                double spring = t >= 1.0 ? 1.0 : 1.0 - (Math.Pow(2, -7 * t) * Math.Cos(t * Math.PI * 2.5));
                double s = 0.14 + (0.86 * spring);
                dc.DrawEllipse(WinterTheme.IceShadow, null, new Point(116, 414), 56 * Math.Min(1.0, s), 8 * Math.Min(1.0, s));
                dc.PushTransform(new TranslateTransform(116, 414));
                dc.PushTransform(new ScaleTransform(s, s));
                dc.PushTransform(new TranslateTransform(-116, -414));
                dc.DrawDrawing(StaticTree);
                dc.Pop();
                dc.Pop();
                dc.Pop();
            }
        }

        dc.Pop();
    }

    private static void DrawStump(DrawingContext dc, double cx, double groundY)
    {
        dc.DrawEllipse(WinterTheme.IceShadow, null, new Point(cx, groundY + 1), 16, 3.8);
        dc.DrawRoundedRectangle(WinterTheme.BarkDark, null, new Rect(cx - 10, groundY - 11, 20, 12), 2, 2);
        dc.DrawEllipse(WinterTheme.WoodChipBrush, null, new Point(cx, groundY - 11), 10, 2.8);
        dc.DrawEllipse(WinterTheme.StumpInnerBrush, null, new Point(cx, groundY - 11), 6, 1.6);
    }

    private static void DrawSunflower(DrawingContext dc, double cx, double cy, double scale, double rotDeg)
    {
        dc.PushTransform(new TranslateTransform(cx, cy));
        if (Math.Abs(rotDeg) > 0.01) dc.PushTransform(new RotateTransform(rotDeg));
        dc.PushTransform(new ScaleTransform(scale, scale));

        // Soft shadow on pine needles + warm golden aura
        dc.DrawEllipse(WinterTheme.UnderShadow, null, new Point(0.6, 1.5), 7.8, 7.8);
        dc.DrawEllipse(WinterTheme.StarAura, null, new Point(0, 0), 11.5, 11.5);

        // Tiny green sepal leaves peeking out
        dc.PushTransform(new RotateTransform(-24, -6.4, 4.0));
        dc.DrawEllipse(WinterTheme.SepalGreen, null, new Point(-6.4, 4.0), 3.0, 1.4);
        dc.Pop();
        dc.PushTransform(new RotateTransform(24, 6.4, 3.8));
        dc.DrawEllipse(WinterTheme.SepalGreen, null, new Point(6.4, 3.8), 3.0, 1.4);
        dc.Pop();

        // Back amber petals (8 at 22.5° offset)
        for (int i = 0; i < 8; i++)
        {
            dc.PushTransform(new RotateTransform(22.5 + (i * 45.0)));
            dc.DrawEllipse(WinterTheme.SunflowerAmber, null, new Point(0, -5.5), 1.85, 3.35);
            dc.Pop();
        }

        // Front luminous sunflower-gold petals (8 at 0° steps)
        for (int i = 0; i < 8; i++)
        {
            dc.PushTransform(new RotateTransform(i * 45.0));
            dc.DrawEllipse(WinterTheme.SunflowerGold, null, new Point(0, -5.6), 2.0, 3.55);
            if (i is 0 or 1 or 7)
                dc.DrawEllipse(WinterTheme.SunflowerHighlight, null, new Point(0, -6.5), 0.85, 1.7);
            dc.Pop();
        }

        // Rich dark seeded center
        dc.DrawEllipse(WinterTheme.SunflowerCore, null, new Point(0, 0), 3.6, 3.6);
        dc.DrawEllipse(WinterTheme.SunflowerCoreDark, null, new Point(0, 0), 2.2, 2.2);
        dc.DrawEllipse(WinterTheme.BarkLight, null, new Point(-0.9, -0.8), 0.55, 0.55);

        dc.Pop();
        if (Math.Abs(rotDeg) > 0.01) dc.Pop();
        dc.Pop();
    }

    private void DrawSnowman(DrawingContext dc, Snowman sm, double groundY)
    {
        var (cx, s) = SnowmanSlots[sm.SlotIndex];

        // Elastic overshoot pop-in scale when freshly built!
        double p = sm.BirthProgress;
        double popScale = p >= 1.0 ? 1.0 : 1.0 + (Math.Sin(p * Math.PI * 1.5) * 0.16 * (1.0 - p));
        double totalScale = s * popScale;

        dc.DrawEllipse(WinterTheme.IceShadow, null, new Point(cx, groundY + 4), 26 * s, 5.8 * s);

        dc.PushTransform(new TranslateTransform(cx, groundY));
        dc.PushTransform(new ScaleTransform(totalScale, totalScale));

        // Gentle cheerful arm wave on birth!
        double wave = p < 1.0 ? Math.Sin(p * Math.PI * 4) * 14.0 : Math.Sin((_time * 1.4) + sm.SlotIndex) * 2.5;

        // Expressive twig arms
        dc.PushTransform(new RotateTransform(-wave, -15, -52));
        dc.DrawLine(WinterTheme.TwigPen, new Point(-15, -52), new Point(-34, -64));
        dc.DrawLine(WinterTheme.TwigPen, new Point(-28, -60), new Point(-32, -69));
        dc.DrawLine(WinterTheme.TwigPen, new Point(-26, -59), new Point(-36, -58));
        dc.Pop();

        dc.PushTransform(new RotateTransform(wave, 15, -52));
        dc.DrawLine(WinterTheme.TwigPen, new Point(15, -52), new Point(34, -66));
        dc.DrawLine(WinterTheme.TwigPen, new Point(27, -61), new Point(32, -70));
        dc.DrawLine(WinterTheme.TwigPen, new Point(26, -59), new Point(36, -58));
        dc.Pop();

        // 3 plump, 3D-shaded snowballs
        DrawShadedSnowball(dc, 0, -20, 22.5);
        DrawShadedSnowball(dc, 0, -51, 16.5);
        DrawShadedSnowball(dc, 0, -75, 12.6);

        // Glossy coal buttons
        for (int b = 0; b < 3; b++)
        {
            double by = -56 + (b * 7.5);
            dc.DrawEllipse(WinterTheme.Coal, null, new Point(0, by), 2.0, 2.0);
            dc.DrawEllipse(WinterTheme.PureWhite, null, new Point(-0.6, by - 0.6), 0.55, 0.55);
        }

        // Cozy knitted scarf (3 unique team outfits!)
        Brush scarfMain = sm.StyleIndex switch { 0 => WinterTheme.SunflowerAmber, 1 => WinterTheme.CyanKnit, _ => WinterTheme.PineScarf };
        Brush scarfStripe = sm.StyleIndex switch { 0 => WinterTheme.SunflowerGold, 1 => WinterTheme.CyanKnitLight, _ => WinterTheme.SunflowerGold };
        dc.DrawRoundedRectangle(scarfMain, null, new Rect(-13.5, -65.5, 27, 6.2), 3.1, 3.1);
        dc.DrawRoundedRectangle(scarfMain, null, new Rect(6.5, -62, 6.8, 19), 2.5, 2.5);
        dc.DrawRoundedRectangle(scarfStripe, null, new Rect(7.2, -56, 5.4, 2.2), 0.8, 0.8);
        dc.DrawRoundedRectangle(scarfStripe, null, new Rect(7.2, -50.5, 5.4, 2.2), 0.8, 0.8);

        // Rosy winter cheeks
        dc.DrawEllipse(WinterTheme.CheekPink, null, new Point(-6.8, -72.5), 2.7, 1.5);
        dc.DrawEllipse(WinterTheme.CheekPink, null, new Point(6.8, -72.5), 2.7, 1.5);

        // Glossy coal eyes (with adorable periodic blink!)
        if (sm.BlinkTimer > 0)
        {
            dc.DrawLine(WinterTheme.BlinkPen, new Point(-5.8, -77.5), new Point(-2.6, -77.5));
            dc.DrawLine(WinterTheme.BlinkPen, new Point(2.6, -77.5), new Point(5.8, -77.5));
        }
        else
        {
            dc.DrawEllipse(WinterTheme.Coal, null, new Point(-4.2, -77.6), 1.75, 1.75);
            dc.DrawEllipse(WinterTheme.Coal, null, new Point(4.2, -77.6), 1.75, 1.75);
            dc.DrawEllipse(WinterTheme.PureWhite, null, new Point(-4.8, -78.2), 0.55, 0.55);
            dc.DrawEllipse(WinterTheme.PureWhite, null, new Point(3.6, -78.2), 0.55, 0.55);
        }

        // Shaded carrot nose
        var nose = new StreamGeometry();
        using (var ctx = nose.Open())
        {
            ctx.BeginFigure(new Point(0, -76.0), true, true);
            ctx.LineTo(new Point(11.5, -73.8), true, false);
            ctx.LineTo(new Point(0, -72.0), true, false);
        }
        dc.DrawGeometry(WinterTheme.CarrotOrange, null, nose);

        // Warm coal smile
        dc.DrawEllipse(WinterTheme.Coal, null, new Point(-4.2, -69.5), 0.95, 0.95);
        dc.DrawEllipse(WinterTheme.Coal, null, new Point(-1.6, -68.2), 0.95, 0.95);
        dc.DrawEllipse(WinterTheme.Coal, null, new Point(1.6, -68.2), 0.95, 0.95);
        dc.DrawEllipse(WinterTheme.Coal, null, new Point(4.2, -69.5), 0.95, 0.95);

        // Hat / Knit Beanie per outfit!
        if (sm.StyleIndex == 0)
        {
            // Team Sunflower Signature Top Hat + mini Sunflower tucked into golden band!
            dc.DrawRoundedRectangle(WinterTheme.Coal, null, new Rect(-15.5, -87.5, 31, 3.8), 1.9, 1.9);
            dc.DrawRoundedRectangle(WinterTheme.HatBody, null, new Rect(-10.2, -103, 20.4, 16.5), 2.2, 2.2);
            dc.DrawRectangle(WinterTheme.SunflowerAmber, null, new Rect(-10.2, -90.5, 20.4, 3.2));
            dc.DrawEllipse(WinterTheme.PureWhite, null, new Point(0, -103), 8.2, 2.2);
            DrawSunflower(dc, -9.8, -90.0, 0.65, -14);
        }
        else
        {
            // Cozy Ribbed Knit Pom-Pom Beanie (Nordic Cyan or Holiday Berry)
            Brush knitMain = sm.StyleIndex == 1 ? WinterTheme.CyanKnit : WinterTheme.BerryKnit;
            Brush knitLight = sm.StyleIndex == 1 ? WinterTheme.CyanKnitLight : WinterTheme.BerryKnitLight;
            dc.DrawEllipse(knitMain, null, new Point(0, -88), 11.2, 10.5);
            dc.DrawRoundedRectangle(knitLight, null, new Rect(-12.2, -89.2, 24.4, 5.2), 2.6, 2.6);
            dc.DrawRoundedRectangle(knitMain, null, new Rect(-11.2, -88.2, 22.4, 3.2), 1.6, 1.6);
            // Fluffy white pom-pom on top
            dc.DrawEllipse(WinterTheme.PureWhite, null, new Point(0, -99.5), 4.6, 4.4);
        }

        dc.Pop();
        dc.Pop();
    }

    private void DrawPartialSnowmanStack(DrawingContext dc, int slotIdx, double groundY)
    {
        var (cx, s) = SnowmanSlots[slotIdx];
        double squash = 1.0 + (Math.Sin(_stackBounce * Math.PI) * 0.12);
        double stretch = 1.0 / squash;

        dc.DrawEllipse(WinterTheme.IceShadow, null, new Point(cx, groundY + 4), 24 * s, 5.2 * s);
        dc.PushTransform(new TranslateTransform(cx, groundY));
        dc.PushTransform(new ScaleTransform(s * squash, s * stretch));

        DrawShadedSnowball(dc, 0, -20, 22.0);
        if (_stackBalls >= 2)
            DrawShadedSnowball(dc, 0, -51, 16.0);

        // Soft dotted outline hinting at the next ball!
        double nextY = _stackBalls == 1 ? -51 : -75;
        double nextR = _stackBalls == 1 ? 15.5 : 11.5;
        dc.DrawEllipse(null, WinterTheme.GhostBallPen, new Point(0, nextY), nextR, nextR);
        dc.Pop();
        dc.Pop();

        // Crisp subtle counter badge ("1 / 3" or "2 / 3")
        DrawMiniBadge(dc, cx, groundY - (98 * s), $"{_stackBalls} / 3");
    }

    private void DrawRollingSnowball(DrawingContext dc, double cx, double cy, double r, double angleRad, double fullness)
    {
        dc.DrawEllipse(WinterTheme.IceShadow, null, new Point(cx, cy + r + 1), r * 1.12, Math.Max(2.5, r * 0.25));
        DrawShadedSnowball(dc, cx, cy, r);

        // Rotating snow-facet glints so you literally SEE the snowball rolling!
        dc.PushTransform(new TranslateTransform(cx, cy));
        dc.PushTransform(new RotateTransform(angleRad * 180.0 / Math.PI));
        dc.DrawEllipse(WinterTheme.TrackSnow, null, new Point(r * 0.38, -r * 0.16), Math.Max(1.2, r * 0.16), Math.Max(1.0, r * 0.12));
        dc.DrawEllipse(WinterTheme.TrackSnow, null, new Point(-r * 0.34, r * 0.26), Math.Max(1.0, r * 0.13), Math.Max(1.0, r * 0.11));
        dc.DrawEllipse(WinterTheme.PureWhite, null, new Point(-r * 0.22, -r * 0.36), Math.Max(1.1, r * 0.14), Math.Max(1.0, r * 0.11));
        dc.Pop();
        dc.Pop();

        // Subtle growth progress arc around the rolling ball
        if (fullness > 0.08 && fullness < 0.99)
        {
            double startDeg = -90;
            double endDeg = startDeg + (360.0 * Math.Clamp(fullness, 0.05, 0.98));
            double rr = r + 4.0;
            var arc = new StreamGeometry();
            using (var ctx = arc.Open())
            {
                double r1 = startDeg * Math.PI / 180.0;
                double r2 = endDeg * Math.PI / 180.0;
                ctx.BeginFigure(new Point(cx + (Math.Cos(r1) * rr), cy + (Math.Sin(r1) * rr)), false, false);
                ctx.ArcTo(new Point(cx + (Math.Cos(r2) * rr), cy + (Math.Sin(r2) * rr)), new Size(rr, rr), 0, endDeg - startDeg > 180, SweepDirection.Clockwise, true, false);
            }
            dc.DrawGeometry(null, WinterTheme.RollRingPen, arc);
        }
    }

    private static void DrawShadedSnowball(DrawingContext dc, double cx, double cy, double r)
    {
        dc.DrawEllipse(WinterTheme.Snowball3D, null, new Point(cx, cy), r, r);
    }

    private void DrawSidebarTools(DrawingContext dc)
    {
        // Pixel-Art Mitten (Build Snowman) + Snow Shovel (Trigger Snowplow & Clear)
        var mittenRect = new Rect(14, 418, 22, 28);
        var shovelRect = new Rect(44, 412, 30, 34);

        if (_hoverMitten || _rolling.Active)
            dc.DrawRoundedRectangle(WinterTheme.PillBg, WinterTheme.ToolActivePen, new Rect(10, 414, 30, 35), 8, 8);
        if (_hoverShovel)
            dc.DrawRoundedRectangle(WinterTheme.PillBg, WinterTheme.ToolActivePen, new Rect(41, 409, 36, 40), 8, 8);

        dc.DrawImage(WinterTheme.MittenSprite, mittenRect);
        dc.DrawImage(WinterTheme.ShovelSprite, shovelRect);

        if (_hoverShovel)
            DrawMiniBadge(dc, 60, 398, "Plow & reset");
        else if (_hoverMitten || _hintOpacity > 0.05)
        {
            dc.PushOpacity(_hoverMitten ? 1.0 : _hintOpacity);
            DrawMiniBadge(dc, 128, 398, "Roll 3 balls → Snowman");
            dc.Pop();
        }
    }

    private void DrawMiniBadge(DrawingContext dc, double cx, double cy, string label)
    {
        var ft = new FormattedText(label, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal),
            10.5, WinterTheme.PureWhite, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        double pw = ft.Width + 14;
        double ph = ft.Height + 6;
        double x = Math.Clamp(cx - (pw * 0.5), 8, SidebarWidth - pw - 8);
        dc.DrawRoundedRectangle(WinterTheme.PillBg, null, new Rect(x, cy - (ph * 0.5), pw, ph), 9, 9);
        dc.DrawText(ft, new Point(x + 7, cy - (ft.Height * 0.5)));
    }

    private void DrawParticles(DrawingContext dc)
    {
        for (int i = 0; i < _particles.Count; i++)
        {
            var pt = _particles[i];
            double alpha = Math.Clamp(pt.Life / pt.MaxLife, 0, 1);
            dc.PushOpacity(alpha);
            if (pt.IsGold)
            {
                dc.DrawEllipse(WinterTheme.SunflowerGold, null, new Point(pt.X, pt.Y), pt.Radius, pt.Radius);
                dc.DrawEllipse(WinterTheme.PureWhite, null, new Point(pt.X, pt.Y), pt.Radius * 0.45, pt.Radius * 0.45);
            }
            else
            {
                dc.DrawEllipse(WinterTheme.PureWhite, null, new Point(pt.X, pt.Y), pt.Radius, pt.Radius);
            }
            dc.Pop();
        }
    }

    // ── Lightweight value structs (zero heap churn) ──

    private struct Flake
    {
        public double X, Y, Radius, SpeedY, DriftAmp, Phase, Opacity;
        public bool InSidebar, IsBokeh;
    }

    private struct Particle
    {
        public double X, Y, Vx, Vy, Radius, Life, MaxLife;
        public bool IsGold;
    }

    private struct RollingBall
    {
        public bool Active;
        public double X, GroundY, Radius, TargetRadius, Angle, IdleTime;
    }

    private struct FlyingBall
    {
        public bool Active;
        public double StartX, StartY, TargetX, TargetY, Radius, Progress;
    }

    private struct Snowman
    {
        public int SlotIndex;
        public int StyleIndex;
        public double BirthProgress;
        public double BlinkTimer;
        public double NextBlinkAt;
    }
}
