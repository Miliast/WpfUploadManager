using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Conduit;

/// <summary>
/// Separate partial file containing all Winter Mode gameplay, physics &amp; UX upgrades (since the Snowplow Buggy upgrade):
///   1. Municipal-orange vector Snowplow Truck with spinning 6-spoke wheels &amp; flashing red beacon halo
///   2. Passive Mouse Snow-Brush along the white sheet top edge (via Window.PreviewMouseMove — 0 click/WindowChrome conflict)
///   3. 13.4-second unhurried VW Golf 2 Cinema:
///        · juicy 3-hit axe chop (55 ms hit-stop, wood chips, branch snow, 8° lean, snow shockwave, lantern sway, ground thud)
///        · sharp snow brake (+3.5° pitch, bright red brake lights, front tire snow burst)
///        · 3.0 s hazards + idling + 3-phase "Hau-Ruck!" Santa-hat driver roof loading + -6 px suspension squat + straps &amp; red flag
///        · FWD front-wheelspin snow spray + high-beam flash + acceleration lift (-2.5°) + paint variants
///        · distant horizon cameo cruising right-to-left along HillFar while the fresh Team Sunflower sapling regrows
///   4. True 2.5D depth-sorted Z-layering so snowmen stand cleanly behind the Golf 2 road lane &amp; never overlap out of depth order
///   5. Smart Focus-Return / Run-Success queueing + subtle hover affordances (axe peek, tool lift, starter snowball)
/// </summary>
internal sealed partial class WinterOverlay
{
    // ── 2.5D Depth-Sorted Snowman Slots (strictly behind the Golf 2 foreground road lane y=420!) ──
    private static readonly (double X, double GroundY, double Scale)[] SnowmanSlots25D =
    [
        (244, 406, 0.94), // Slot 0: foreground hero snowman (right-center)
        (194, 400, 0.83), // Slot 1: mid-depth snowman (left of hero)
        (274, 393, 0.72), // Slot 2: distant small snowman (far-right ridge, always rendered behind!)
    ];

    private static readonly Geometry GolfHighBeamGeo = ParseGeo("M 204,108 L 288,82 L 288,152 L 204,124 Z");

    // ── Upgrade 1: Municipal Orange Snowplow Truck state ──
    private double _plowWheelDeg;

    // ── Upgrade 2: Passive Mouse Snow-Brush state ──
    private double _lastBrushX = double.NaN;
    private double _lastBrushY = double.NaN;
    private double _brushMotionTimer;

    // ── Upgrade 3: 13.4 s Golf 2 Cinema & Tree-Chop juice state ──
    private double _hitStopTimer;       // 55 ms axe impact freeze + flash spark
    private double _sceneThud;          // 0..1 damped vertical ground thud on timber impact
    private double _lanternSway;        // 0..1 damped pendulum swing on antique lantern
    private double _golfSquat;          // 0..1 damped -6 px suspension squat when tree lands on roof
    private double _tireTrackAlpha;     // 0..1 fading snow tire tracks left by Golf 2
    private double _cheerTimer;         // 0..1 snowmen wave cheerfully on run success / Golf visit
    private int _chopTrips;             // 0 = Tornado Red, 1 = Black GTI, 2 = Alpine White...
    private bool _timberThudFired;
    private bool _roofLandFired;
    private bool _strapLeftFired;
    private bool _strapRightFired;

    // ── Upgrade 5: Smart Window-Return & Discoverability state ──
    private double _deactivatedAt = -1;
    private double _pendingReturnDelay;
    private bool _pendingReturnSanta;
    private bool _pendingReturnPlow;

    // ════════════════════════════════════════════════════════════════════════
    // WINDOW HOOKS: PASSIVE SNOW-BRUSH & SMART FOCUS-RETURN TRIGGERS
    // ════════════════════════════════════════════════════════════════════════

    private void AttachUpgradesToWindow(Window win)
    {
        win.PreviewMouseMove += OnWindowPreviewMouseMove;
    }

    private void DetachUpgradesFromWindow(Window win)
    {
        win.PreviewMouseMove -= OnWindowPreviewMouseMove;
    }

    private void OnWindowActivationUpgraded(bool isActive)
    {
        if (!isActive)
        {
            _deactivatedAt = _clock.IsRunning ? _clock.Elapsed.TotalSeconds : _time;
            return;
        }

        if (!WinterTheme.IsEnabled || !SystemParameters.ClientAreaAnimation) return;

        // If a Run finished while away, or user was away > 25 s, play a crisp welcome moment ~1.3 s after returning!
        double awaySeconds = _deactivatedAt >= 0 && _clock.IsRunning
            ? _clock.Elapsed.TotalSeconds - _deactivatedAt
            : 0;
        _deactivatedAt = -1;

        if (_pendingReturnSanta)
        {
            _pendingReturnDelay = 1.15;
            _cheerTimer = 1.0;
        }
        else if (awaySeconds >= 25.0)
        {
            _pendingReturnPlow = true;
            _pendingReturnDelay = 1.35;
        }
    }

    /// <summary>
    /// Queues Santa Sleigh + Snowplow celebration if the window is currently in the background so users never miss
    /// the payoff of a long run — plays ~1.1 s after they switch back into Conduit!
    /// </summary>
    private bool TryQueueBackgroundCelebration()
    {
        if (_windowActive)
        {
            _cheerTimer = 1.0;
            return false;
        }

        _pendingReturnSanta = true;
        _pendingReturnPlow = true;
        return true;
    }

    private void OnWindowPreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (!WinterTheme.IsEnabled || ActualWidth <= 0 || ActualHeight <= 0) return;

        var p = e.GetPosition(this);
        double sheetLeft = SidebarWidth + 6;
        double sheetWidth = Math.Max(100, ActualWidth - sheetLeft - SheetRightInset - 6);

        // Passive hover band right along the white sheet top edge (y = 34..68) — never steals clicks or WindowChrome drag!
        if (p.Y < TopBarHeight - 22 || p.Y > TopBarHeight + 12 || p.X < sheetLeft || p.X > sheetLeft + sheetWidth)
        {
            _lastBrushX = double.NaN;
            _lastBrushY = double.NaN;
            return;
        }

        if (double.IsNaN(_lastBrushX))
        {
            _lastBrushX = p.X;
            _lastBrushY = p.Y;
            return;
        }

        double dx = p.X - _lastBrushX;
        double dy = p.Y - _lastBrushY;
        _lastBrushX = p.X;
        _lastBrushY = p.Y;

        double dist = Math.Sqrt((dx * dx) + (dy * dy));
        if (dist < 1.8) return;

        int centerBin = (int)Math.Clamp((p.X - sheetLeft) / sheetWidth * (HeightmapBins - 1), 1, HeightmapBins - 2);
        float displaced = 0f;
        const int brushRadius = 6;
        double strength = Math.Clamp(dist * 0.085, 0.22, 0.78);

        for (int offset = -brushRadius; offset <= brushRadius; offset++)
        {
            int idx = centerBin + offset;
            if (idx <= 0 || idx >= HeightmapBins - 1) continue;
            float current = _sheetSnow[idx];
            if (current <= 0.6f) continue;

            double falloff = Math.Exp(-(offset * offset) / 14.0);
            float cut = (float)(current * strength * falloff);
            _sheetSnow[idx] = Math.Max(0.4f, current - cut);
            displaced += cut;
        }

        if (displaced <= 0.45f) return;

        // Push a small rim ridge onto the sides of the carved trough so the snow feels tactile!
        int pushDir = dx >= 0 ? 1 : -1;
        int leadRim = centerBin + (pushDir * (brushRadius + 2));
        int trailRim = centerBin - (pushDir * (brushRadius + 1));
        if (leadRim > 1 && leadRim < HeightmapBins - 2)
            _sheetSnow[leadRim] = Math.Min(18f, _sheetSnow[leadRim] + (displaced * 0.16f));
        if (trailRim > 1 && trailRim < HeightmapBins - 2)
            _sheetSnow[trailRim] = Math.Min(18f, _sheetSnow[trailRim] + (displaced * 0.09f));

        // Spawn crisp snow crumbs cascading briefly over the white sheet edge (fade cleanly within ~34 px).
        int crumbCount = Math.Min(5, 1 + (int)(displaced * 0.28f));
        for (int i = 0; i < crumbCount && _particles.Count < 130; i++)
        {
            _particles.Add(new Particle
            {
                X = p.X + ((_rng.NextDouble() - 0.5) * 14),
                Y = TopBarHeight - 2 + (_rng.NextDouble() * 5),
                Vx = Math.Clamp(dx * 3.8, -65, 65) + ((_rng.NextDouble() - 0.5) * 34),
                Vy = 12 + (_rng.NextDouble() * 32) - (Math.Abs(dx) * 0.6),
                Radius = 1.6 + (_rng.NextDouble() * 1.9),
                Life = 0.48 + (_rng.NextDouble() * 0.18),
                MaxLife = 0.66,
                Kind = 2, // Snow crumb with soft ice rim (visible even over pure white sheet!)
            });
        }

        _brushMotionTimer = 0.65;
    }

    // ════════════════════════════════════════════════════════════════════════
    // UPGRADE 1: MUNICIPAL ORANGE SNOWPLOW TRUCK (TOP SHEET EDGE)
    // ════════════════════════════════════════════════════════════════════════

    private void UpdateOrangeSnowplowUpgraded(double dt, double w, double sheetLeft, double sheetWidth)
    {
        if (!_plowActive) return;

        const double plowSpeed = 128.0; // Unhurried municipal chug across the white sheet!
        double stepX = plowSpeed * dt;
        _plowX += stepX;
        _plowWheelDeg += stepX * 5.8;

        double bladeTipX = _plowX + 86;
        int bladeBin = (int)((bladeTipX - sheetLeft) / sheetWidth * (HeightmapBins - 1));

        if (bladeBin >= 0 && bladeBin < HeightmapBins)
        {
            float cleared = 0;
            for (int b = Math.Max(0, bladeBin - 7); b <= bladeBin; b++)
            {
                cleared += _sheetSnow[b];
                _sheetSnow[b] *= 0.10f;
            }
            _plowWaveHeight = Math.Clamp((_plowWaveHeight * 0.94) + (cleared * 0.18), 5.0, 21.0);

            for (int k = 1; k <= 9 && bladeBin + k < HeightmapBins; k++)
            {
                float ridge = (float)(_plowWaveHeight * Math.Exp(-k * 0.27));
                if (_sheetSnow[bladeBin + k] < ridge) _sheetSnow[bladeBin + k] = ridge;
            }

            // Crisp white snow spray arcing off the curved orange plow blade
            if (_rng.NextDouble() < 0.78 && _particles.Count < 130)
            {
                _particles.Add(new Particle
                {
                    X = bladeTipX + 2,
                    Y = TopBarHeight - 8 - (_rng.NextDouble() * 8),
                    Vx = 30 + (_rng.NextDouble() * 56),
                    Vy = -(38 + (_rng.NextDouble() * 54)),
                    Radius = 1.6 + (_rng.NextDouble() * 2.1),
                    Life = 0.56,
                    MaxLife = 0.56,
                    Kind = 0,
                });
            }
        }

        if (_plowX > w + 70)
        {
            _plowActive = false;
            _plowWaveHeight = 0;
        }
    }

    private void DrawOrangeSnowplowTruck(DrawingContext dc, double baseY)
    {
        if (!_plowActive) return;

        // Local truck coords: x=42..472 (width 430), y=30..196 (height 166), tire bottom y=196.
        // Scale 0.215 → ~92 px wide × 36 px tall, mirrored horizontally so it drives RIGHT cleanly!
        const double s = 0.215;
        bool beaconOn = ((int)(_time * 4.2) % 2) == 0;
        double originX = _plowX + 96.0;
        double originY = baseY - (196.0 * s);

        // Chugging warm-white exhaust cloud behind the rear dump tail
        double puff = (_time * 2.8) % 1.0;
        dc.PushOpacity(0.30 * (1.0 - puff));
        dc.DrawEllipse(WinterTheme.ExhaustBrush, null,
            new Point(_plowX - 4 - (puff * 18), baseY - 12 - (puff * 11)),
            2.6 + (puff * 3.8), 2.6 + (puff * 3.8));
        dc.Pop();

        // Subtle contact shadow under the truck tires
        dc.PushOpacity(0.24);
        dc.DrawRoundedRectangle(WinterTheme.Coal, null, new Rect(_plowX - 4, baseY - 2.5, 92, 4.2), 2, 2);
        dc.Pop();

        dc.PushTransform(new TranslateTransform(originX, originY));
        dc.PushTransform(new ScaleTransform(-s, s));

        // Flashing red warning beacon glow halo + rays (behind beacon dome!)
        if (beaconOn)
        {
            dc.DrawEllipse(WinterTheme.RedBeaconHalo, null, new Point(254, 37), 32, 32);
            dc.DrawLine(WinterTheme.RedBeaconRayPen, new Point(254, 24), new Point(254, 15));
            dc.DrawLine(WinterTheme.RedBeaconRayPen, new Point(236, 29), new Point(229, 24));
            dc.DrawLine(WinterTheme.RedBeaconRayPen, new Point(272, 29), new Point(279, 24));
        }

        // Vector municipal-orange dump truck body + curved plow blade
        dc.DrawDrawing(WinterTheme.OrangeSnowplowBodyDrawing);

        // Spinning 6-spoke heavy-duty wheels (negative angle compensates for horizontal mirror!)
        dc.PushTransform(new TranslateTransform(160, 167));
        dc.PushTransform(new RotateTransform(-_plowWheelDeg));
        dc.DrawDrawing(WinterTheme.OrangeSnowplowWheelDrawing);
        dc.Pop();
        dc.Pop();

        dc.PushTransform(new TranslateTransform(398, 167));
        dc.PushTransform(new RotateTransform(-_plowWheelDeg));
        dc.DrawDrawing(WinterTheme.OrangeSnowplowWheelDrawing);
        dc.Pop();
        dc.Pop();

        dc.Pop();
        dc.Pop();
    }

    // ════════════════════════════════════════════════════════════════════════
    // UPGRADE 3: 13.4 s VW GOLF 2 CINEMA + JUICY TREE-CHOP + HAU-RUCK LOADING
    // ════════════════════════════════════════════════════════════════════════

    private bool IsUpgradeHighMotion =>
        _hitStopTimer > 0 || _sceneThud > 0 || _lanternSway > 0 || _golfSquat > 0 ||
        _brushMotionTimer > 0 || _cheerTimer > 0 || _pendingReturnDelay > 0;

    private void ChopTreeTrunkUpgraded()
    {
        if (_treeState != 0) return;

        _chopCount++;
        _chopAnim = 1.0;
        _hitStopTimer = 0.055; // 55 ms crisp impact freeze!
        double trunkY = ActualHeight - 62;

        // Flying amber wood chips + shaken snow clumps from upper pine branches!
        SpawnTypedBurst(126, trunkY, 8, kind: 3);      // Wood chips
        SpawnTypedBurst(116, trunkY - 92, 12, kind: 0); // Shaken branch snow

        if (_chopCount >= 3)
        {
            _treeState = 1; // Beat 1: Chop & Timber (2.2 s)
            _treePhaseTime = 0;
            _chopCount = 0;
            _timberThudFired = false;
            _roofLandFired = false;
            _strapLeftFired = false;
            _strapRightFired = false;
        }
    }

    private void UpdateUpgradesFrame(double dt, double h)
    {
        if (_brushMotionTimer > 0) _brushMotionTimer = Math.Max(0, _brushMotionTimer - dt);
        if (_hitStopTimer > 0) _hitStopTimer = Math.Max(0, _hitStopTimer - dt);
        if (_sceneThud > 0) _sceneThud = Math.Max(0, _sceneThud - (dt * 2.8));
        if (_lanternSway > 0) _lanternSway = Math.Max(0, _lanternSway - (dt * 0.55));
        if (_golfSquat > 0) _golfSquat = Math.Max(0, _golfSquat - (dt * 1.15));
        if (_cheerTimer > 0) _cheerTimer = Math.Max(0, _cheerTimer - (dt * 0.28));
        if (_tireTrackAlpha > 0 && _treeState is 0 or 5)
            _tireTrackAlpha = Math.Max(0, _tireTrackAlpha - (dt * 0.14));

        // Smart Window-Return delayed welcome trigger
        if (_pendingReturnDelay > 0 && _windowActive)
        {
            _pendingReturnDelay -= dt;
            if (_pendingReturnDelay <= 0)
            {
                if (_pendingReturnSanta)
                {
                    _pendingReturnSanta = false;
                    TriggerSantaSleigh();
                }
                if (_pendingReturnPlow)
                {
                    _pendingReturnPlow = false;
                    TriggerSnowplow();
                }
            }
        }

        // Advance axe swing only after the 55 ms hit-stop finishes!
        if (_chopAnim > 0 && _hitStopTimer <= 0)
            _chopAnim = Math.Max(0, _chopAnim - (dt * 2.6));

        // 13.4-second unhurried VW Golf 2 Cinema state machine!
        if (_treeState == 0) return;

        _treePhaseTime += dt;
        double topY = h - 456;

        switch (_treeState)
        {
            case 1: // Beat 1: Chop & Timber (2.2 s: 0.08 s hit-stop → 0.97 s gravity fall → impact shockwave + 1.15 s settle!)
                if (_treePhaseTime >= 1.05 && !_timberThudFired)
                {
                    _timberThudFired = true;
                    _sceneThud = 1.0;
                    _lanternSway = 1.0;
                    SpawnTypedBurst(198, topY + 398, 22, kind: 0); // Snow shockwave cloud
                    SpawnTypedBurst(216, topY + 392, 6, kind: 1);  // Loose golden sunflower sparkles!
                }
                if (_treePhaseTime >= 2.20)
                {
                    _treeState = 2; // Beat 2: Golf 2 Arriving & Sharp Snow Brake (2.4 s)
                    _treePhaseTime = 0;
                    _golfX = -225;
                }
                break;

            case 2: // Beat 2: Sharp Snow Brake (2.4 s: 1.75 s approach → 0.65 s brake pitch & snow spray settle!)
            {
                double driveT = Math.Min(1.0, _treePhaseTime / 1.75);
                double ease = 1.0 - Math.Pow(1.0 - driveT, 3.2);
                double nextX = -225 + (273 * ease); // stops cleanly at x=48 in the 300 px sidebar!
                _golfWheelDeg += (nextX - _golfX) * 3.8;
                _golfX = nextX;
                _tireTrackAlpha = Math.Min(1.0, _tireTrackAlpha + (dt * 1.4));

                // Front tire snow burst during hard braking window (1.35..1.85 s)
                if (_treePhaseTime is >= 1.35 and <= 1.85 && _rng.NextDouble() < 0.72 && _particles.Count < 130)
                {
                    _particles.Add(new Particle
                    {
                        X = _golfX + 148,
                        Y = topY + 418,
                        Vx = 28 + (_rng.NextDouble() * 44),
                        Vy = -(24 + (_rng.NextDouble() * 34)),
                        Radius = 2.0 + (_rng.NextDouble() * 2.2),
                        Life = 0.55,
                        MaxLife = 0.55,
                        Kind = 0,
                    });
                }

                if (_treePhaseTime >= 2.40)
                {
                    _treeState = 3; // Beat 3: Hazards, Idle & 3-Phase "Hau-Ruck!" Roof Loading (3.0 s)
                    _treePhaseTime = 0;
                }
                break;
            }

            case 3: // Beat 3: Hazards + Santa-Driver "Hau-Ruck!" Loading + -6 px Squat Bounce (3.0 s)
                // Cold idling exhaust puffs behind tailpipe
                if (_rng.NextDouble() < 0.22 && _particles.Count < 130)
                {
                    _particles.Add(new Particle
                    {
                        X = _golfX + 12,
                        Y = topY + 408,
                        Vx = -(12 + (_rng.NextDouble() * 14)),
                        Vy = -(14 + (_rng.NextDouble() * 14)),
                        Radius = 2.6 + (_rng.NextDouble() * 2.4),
                        Life = 0.72,
                        MaxLife = 0.72,
                        Kind = 4, // Soft cold exhaust puff
                    });
                }

                // Exact roof landing moment (1.65 s): -6 px suspension squat + roof snow puff!
                if (_treePhaseTime >= 1.65 && !_roofLandFired)
                {
                    _roofLandFired = true;
                    _golfSquat = 1.0;
                    SpawnTypedBurst(_golfX + 94, topY + 344, 14, kind: 0);
                }
                if (_treePhaseTime >= 1.90 && !_strapLeftFired)
                {
                    _strapLeftFired = true;
                    SpawnTypedBurst(_golfX + 60, topY + 346, 5, kind: 1);
                }
                if (_treePhaseTime >= 2.18 && !_strapRightFired)
                {
                    _strapRightFired = true;
                    SpawnTypedBurst(_golfX + 100, topY + 346, 5, kind: 1);
                }

                if (_treePhaseTime >= 3.00)
                {
                    _treeState = 4; // Beat 4: FWD Wheelspin Departure (2.6 s)
                    _treePhaseTime = 0;
                }
                break;

            case 4: // Beat 4: FWD Wheelspin Departure (2.6 s: 0.45 s rev & wheelspin → 2.15 s departure right!)
            {
                if (_treePhaseTime < 0.45)
                {
                    // Front-wheel-drive wheelspin in snow before gripping!
                    _golfWheelDeg += dt * 760.0;
                }
                else
                {
                    double t = Math.Min(1.0, (_treePhaseTime - 0.45) / 2.15);
                    double ease = t * t * (2.25 - (1.25 * t));
                    double nextX = 48 + (312 * ease);
                    double spinBoost = Math.Max(0, 1.0 - (t * 2.4)) * 340.0 * dt;
                    _golfWheelDeg += ((nextX - _golfX) * 3.8) + spinBoost;
                    _golfX = nextX;
                }

                // FWD front-wheel snow spray shooting backward underneath the sill!
                if (_treePhaseTime < 1.35 && _golfX < SidebarWidth + 10 && _rng.NextDouble() < 0.78 && _particles.Count < 130)
                {
                    _particles.Add(new Particle
                    {
                        X = _golfX + 140,
                        Y = topY + 418,
                        Vx = -(48 + (_rng.NextDouble() * 58)),
                        Vy = -(14 + (_rng.NextDouble() * 26)),
                        Radius = 1.9 + (_rng.NextDouble() * 2.2),
                        Life = 0.52,
                        MaxLife = 0.52,
                        Kind = 0,
                    });
                }

                // Thick revving exhaust puffs from rear tailpipe
                if (_golfX < SidebarWidth + 14 && _rng.NextDouble() < 0.52 && _particles.Count < 130)
                {
                    _particles.Add(new Particle
                    {
                        X = _golfX + 10,
                        Y = topY + 408,
                        Vx = -(20 + (_rng.NextDouble() * 28)),
                        Vy = -(14 + (_rng.NextDouble() * 20)),
                        Radius = 3.2 + (_rng.NextDouble() * 3.2),
                        Life = 0.68,
                        MaxLife = 0.68,
                        Kind = 4,
                    });
                }

                if (_treePhaseTime >= 2.60)
                {
                    _treeState = 5; // Beat 5: Distant Horizon Cameo + Sapling Regrow (3.2 s)
                    _treePhaseTime = 0;
                    _chopTrips++;
                    SpawnTypedBurst(116, topY + 398, 12, kind: 1);
                }
                break;
            }

            case 5: // Beat 5: Horizon Cameo (0.25..3.10 s) + Fresh Sunflower Sapling Regrow (0.95..3.20 s)
                if (_treePhaseTime >= 3.20)
                {
                    _treeState = 0;
                    _treePhaseTime = 0;
                    SpawnTypedBurst(116, topY + 158, 16, kind: 1);
                }
                break;
        }
    }

    private void SpawnTypedBurst(double x, double y, int count, byte kind)
    {
        for (int i = 0; i < count && _particles.Count < 130; i++)
        {
            double ang = _rng.NextDouble() * Math.PI * 2;
            double spd = kind == 3 ? 42 + (_rng.NextDouble() * 72) : 30 + (_rng.NextDouble() * (kind == 1 ? 95 : 65));
            _particles.Add(new Particle
            {
                X = x,
                Y = y,
                Vx = Math.Cos(ang) * spd,
                Vy = (Math.Sin(ang) * spd) - (kind == 3 ? 52 : 35),
                Radius = kind == 1 ? 2.0 + (_rng.NextDouble() * 2.2) : 1.8 + (_rng.NextDouble() * 2.1),
                Life = kind == 1 ? 0.85 : 0.62,
                MaxLife = kind == 1 ? 0.85 : 0.62,
                Kind = kind,
            });
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    // UPGRADE 4: TRUE 2.5D DEPTH-SORTED SIDEBAR DIORAMA RENDERING
    // ════════════════════════════════════════════════════════════════════════

    private void DrawSidebarDioramaUpgraded(DrawingContext dc, double windowHeight)
    {
        double topY = windowHeight - 456;
        // 2.5 px damped ground thud offset when the tree slams into the snowdrift!
        double thudY = _sceneThud > 0 ? Math.Sin(_sceneThud * Math.PI * 3.0) * 2.6 * _sceneThud : 0;

        dc.PushTransform(new TranslateTransform(0, topY + thudY));
        dc.PushClip(new RectangleGeometry(new Rect(0, -16, SidebarWidth, 480)));

        // ── LAYER 1: Distant Midnight Snow Ridge + Horizon Cameo Golf 2 (Beat 5!) ──
        dc.DrawGeometry(WinterTheme.GroundFarBrush, null, HillFar);
        if (_treeState == 5 && _treePhaseTime is >= 0.25 and <= 3.10)
        {
            double ht = (_treePhaseTime - 0.25) / 2.85;
            double hx = 308 - (ht * 356); // cruises gently RIGHT → LEFT into the winter night!
            double hy = 365 + (Math.Sin(ht * Math.PI * 1.4) * 7.0);
            dc.PushTransform(new TranslateTransform(hx, hy));
            dc.DrawDrawing(WinterTheme.Golf2HorizonDrawing);
            dc.Pop();
        }

        // ── LAYER 2: Mid Background Snow Hill + Swaying Antique Lantern ──
        dc.DrawGeometry(WinterTheme.GroundMidBrush, null, HillMid);
        DrawSwayingLantern(dc);

        // ── LAYER 3: Depth-Sorted Background Snowmen (strictly small/back → big/front, BEHIND Golf 2 road!) ──
        DrawDepthSortedSnowmenAndStack(dc);

        // ── LAYER 4: Team Sunflower Tree / Stump / Falling Tree (nestled behind foreground snow lip!) ──
        DrawTreeLayerUpgraded(dc);

        // ── LAYER 5: Foreground Snow Lip + Fading Golf 2 Snow Tire Tracks ──
        dc.DrawGeometry(WinterTheme.GroundFrontBrush, null, HillFront);
        if (_tireTrackAlpha > 0.02)
        {
            dc.PushOpacity(_tireTrackAlpha * 0.72);
            double trackEnd = _treeState == 2 ? Math.Clamp(_golfX + 148, 0, SidebarWidth) : SidebarWidth;
            dc.DrawRoundedRectangle(WinterTheme.TireTrackBrush, null, new Rect(0, 421, trackEnd, 3.8), 1.8, 1.8);
            dc.DrawRoundedRectangle(WinterTheme.TireTrackBrush, null, new Rect(0, 427, Math.Max(0, trackEnd - 12), 2.2), 1.1, 1.1);
            dc.Pop();
        }

        // ── LAYER 6: VW Golf 2 Road Lane (clearly IN FRONT OF snowmen & stump!) + "Hau-Ruck!" Santa Driver ──
        if (_treeState is 2 or 3 or 4)
        {
            DrawGolf2CinemaLayer(dc);
        }

        // ── LAYER 7: Interactive Foreground (Snowball Roll Trail, Rolling/Flying Ball, Mitten & Shovel) ──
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

        if (_flying.Active)
        {
            double t = _flying.Progress;
            double x = _flying.StartX + ((_flying.TargetX - _flying.StartX) * t);
            double arcHeight = 48.0 * Math.Sin(t * Math.PI);
            double y = (_flying.StartY + ((_flying.TargetY - _flying.StartY) * t)) - arcHeight - topY;
            DrawShadedSnowball(dc, x, y, _flying.Radius);
        }

        DrawSidebarToolsUpgraded(dc);

        dc.Pop();
        dc.Pop();
    }

    private void DrawSwayingLantern(DrawingContext dc)
    {
        double swayDeg = _lanternSway > 0 ? Math.Sin(_lanternSway * Math.PI * 5.0) * 8.5 * _lanternSway : 0;
        double lanternPulse = 0.90 + (0.10 * Math.Sin(_time * 2.7));

        dc.DrawEllipse(WinterTheme.IceShadow, null, new Point(30, 408), 12, 3.2);
        dc.PushOpacity(0.42 * lanternPulse);
        dc.DrawEllipse(WinterTheme.LanternGlow, null, new Point(46, 406), 52, 14);
        dc.Pop();

        dc.PushTransform(new RotateTransform(swayDeg, 28, 408));
        dc.PushOpacity(lanternPulse);
        dc.DrawEllipse(WinterTheme.LanternGlow, null, new Point(42, 326), 60, 60);
        dc.Pop();

        dc.DrawGeometry(null, WinterTheme.IronPen, LanternPost);
        dc.DrawGeometry(null, WinterTheme.IronThinPen, LanternScroll);
        dc.DrawRoundedRectangle(WinterTheme.HatBody, null, new Rect(22, 408, 12, 5), 2, 2);
        dc.DrawGeometry(WinterTheme.HatBody, null, LanternRoof);
        dc.DrawGeometry(WinterTheme.PureWhite, null, LanternSnow);
        dc.DrawRoundedRectangle(WinterTheme.BulbWarmCore, WinterTheme.IronThinPen, new Rect(36.5, 321, 11, 14), 2, 2);
        dc.DrawRoundedRectangle(WinterTheme.PureWhite, null, new Rect(39, 323, 6, 10), 1.5, 1.5);
        dc.DrawRoundedRectangle(WinterTheme.HatBody, null, new Rect(38, 335, 8, 3), 1, 1);
        dc.Pop();
    }

    private void DrawDepthSortedSnowmenAndStack(DrawingContext dc)
    {
        // Always draw back-to-front by slot depth: Slot 2 (y=393) → Slot 1 (y=400) → Slot 0 (y=406)!
        ReadOnlySpan<int> depthOrder = [2, 1, 0];
        bool cheering = _cheerTimer > 0 || _treeState is 2 or 3 or 4;

        foreach (int slot in depthOrder)
        {
            var (cx, gy, s) = SnowmanSlots25D[slot];

            // Draw built snowman in this slot if present
            for (int i = 0; i < _snowmen.Count; i++)
            {
                if (_snowmen[i].SlotIndex == slot)
                {
                    DrawSnowmanAt(dc, _snowmen[i], cx, gy, s, cheering);
                    break;
                }
            }

            // Or draw active partial stack if this is the next slot being built!
            if (_stackBalls > 0 && _snowmen.Count == slot)
            {
                DrawPartialSnowmanStackAt(dc, cx, gy, s);
            }
        }
    }

    private void DrawTreeLayerUpgraded(DrawingContext dc)
    {
        if (_treeState == 0)
        {
            double baseLeanDeg = _chopCount == 2 ? 7.5 : 0.0;
            double shakeDeg = _chopAnim > 0 ? Math.Sin(_chopAnim * Math.PI * 3.0) * 5.6 * _chopAnim : 0;
            dc.DrawEllipse(WinterTheme.IceShadow, null, new Point(116, 408), 54, 7.5);

            dc.PushTransform(new RotateTransform(baseLeanDeg + shakeDeg, 116, 408));
            double starPulse = 0.88 + (0.12 * Math.Sin(_time * 2.2));
            dc.PushOpacity(starPulse);
            dc.DrawEllipse(WinterTheme.StarAura, null, new Point(116, 158), 44, 44);
            dc.Pop();

            dc.DrawDrawing(StaticTree);
            dc.DrawEllipse(WinterTheme.PureWhite, null, new Point(116, 408), 16, 3.6);

            // Progressive V-notch carved into trunk on chop 1 & 2
            if (_chopCount > 0)
            {
                double depth = _chopCount == 1 ? 6.5 : 12.5;
                var notch = new StreamGeometry();
                using (var ctx = notch.Open())
                {
                    ctx.BeginFigure(new Point(127, 389), true, true);
                    ctx.LineTo(new Point(127 - depth, 395), true, false);
                    ctx.LineTo(new Point(127, 401), true, false);
                }
                dc.DrawGeometry(WinterTheme.NightSkyBrush, null, notch);
            }

            // Twinkling warm tree dots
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

            // Subtle Easter-Egg Affordance: when hovering the trunk, peek the forged axe blade softly beside it!
            if (_hoverTrunk && _chopAnim <= 0)
            {
                double peekBob = Math.Sin(_time * 4.5) * 1.6;
                dc.PushOpacity(0.88);
                dc.PushTransform(new TranslateTransform(128, 376 + peekBob));
                dc.PushTransform(new RotateTransform(-26, 20, 14));
                dc.DrawDrawing(WinterTheme.AxeDrawing);
                dc.Pop();
                dc.Pop();
                dc.Pop();
            }

            // Forged lumberjack axe swinging with 55 ms hit-stop spark!
            if (_chopAnim > 0)
            {
                double swingDeg = _hitStopTimer > 0 ? -12 : -62 + ((1.0 - _chopAnim) * 52);
                dc.PushTransform(new TranslateTransform(123, 374));
                dc.PushTransform(new RotateTransform(swingDeg, 36, 14));
                dc.DrawDrawing(WinterTheme.AxeDrawing);
                dc.Pop();
                dc.Pop();

                if (_hitStopTimer > 0)
                {
                    dc.DrawLine(WinterTheme.ImpactSparkPen, new Point(125, 394), new Point(138, 385));
                    dc.DrawLine(WinterTheme.ImpactSparkPen, new Point(125, 394), new Point(142, 394));
                    dc.DrawLine(WinterTheme.ImpactSparkPen, new Point(125, 394), new Point(136, 404));
                    dc.DrawEllipse(WinterTheme.BulbGoldCore, null, new Point(125, 394), 4.2, 4.2);
                }
            }
        }
        else if (_treeState == 1)
        {
            // Beat 1: Gravity-accelerated Timber fall! (nestled cleanly behind HillFront lip!)
            DrawStump(dc, 116, 408);
            double fallT = Math.Clamp((_treePhaseTime - 0.08) / 0.97, 0.0, 1.0);
            double angle = 7.5 + (78.5 * fallT * fallT);
            dc.PushTransform(new TranslateTransform(116, 402));
            dc.PushTransform(new RotateTransform(angle));
            dc.PushTransform(new ScaleTransform(0.86, 0.86));
            dc.PushTransform(new TranslateTransform(-116, -406));
            dc.DrawDrawing(StaticTree);
            dc.Pop();
            dc.Pop();
            dc.Pop();
            dc.Pop();
        }
        else if (_treeState is 2 or 3 or 4)
        {
            DrawStump(dc, 116, 408);

            // Fallen tree stays lying behind the road during Beat 2 & Beat 3 Phase A ("Hau-Ruck!" lift)
            if (_treeState == 2 || (_treeState == 3 && _treePhaseTime < 0.95))
            {
                double heaveY = 0;
                double heaveRot = 86.0;
                if (_treeState == 3)
                {
                    // Realistic weighted "1–2 Hau-Ruck!" lift & slight sag before swinging onto the roof!
                    double ht = _treePhaseTime / 0.95;
                    if (ht > 0.25)
                    {
                        double p = (ht - 0.25) / 0.75;
                        heaveY = -(Math.Sin(p * Math.PI) * 11.0) - (p * 5.0);
                        heaveRot = 86.0 - (Math.Sin(p * Math.PI) * 5.0);
                    }
                }

                dc.PushTransform(new TranslateTransform(116, 402 + heaveY));
                dc.PushTransform(new RotateTransform(heaveRot));
                dc.PushTransform(new ScaleTransform(0.86, 0.86));
                dc.PushTransform(new TranslateTransform(-116, -406));
                dc.DrawDrawing(StaticTree);
                dc.Pop();
                dc.Pop();
                dc.Pop();
                dc.Pop();
            }
        }
        else if (_treeState == 5)
        {
            // Beat 5: Fresh sapling springs elastically out of the stump while tiny Golf 2 cruises the horizon!
            double t = Math.Clamp((_treePhaseTime - 0.95) / 2.25, 0, 1);
            if (t <= 0)
            {
                DrawStump(dc, 116, 408);
            }
            else
            {
                double spring = t >= 1.0 ? 1.0 : 1.0 - (Math.Pow(2, -7 * t) * Math.Cos(t * Math.PI * 2.5));
                double s = 0.14 + (0.86 * spring);
                dc.DrawEllipse(WinterTheme.IceShadow, null, new Point(116, 408), 54 * Math.Min(1.0, s), 7.5 * Math.Min(1.0, s));
                dc.PushTransform(new TranslateTransform(116, 408));
                dc.PushTransform(new ScaleTransform(s, s));
                dc.PushTransform(new TranslateTransform(-116, -408));
                dc.DrawDrawing(StaticTree);
                dc.Pop();
                dc.Pop();
                dc.Pop();
            }
        }
    }

    private void DrawGolf2CinemaLayer(DrawingContext dc)
    {
        const double carScale = 0.86;
        const double carTopY = 290; // Tires roll cleanly at y = 290 + 151.5*0.86 = 420.3 (foreground road lane!)

        // Compute realistic suspension physics (brake nose-dive, idling purr, roof-load squat bounce, FWD launch lift!)
        double pitchDeg = 0;
        double bodyDropY = 0;
        bool braking = false;
        bool hazardsActive = false;
        bool highBeamFlash = false;
        bool driverInside = true;

        if (_treeState == 2)
        {
            if (_treePhaseTime >= 1.35)
            {
                braking = _treePhaseTime <= 2.15;
                double bt = (_treePhaseTime - 1.35) / 1.05;
                pitchDeg = 3.5 * Math.Exp(-bt * 3.4) * Math.Sin(Math.Min(1.0, bt * 2.4) * Math.PI);
            }
        }
        else if (_treeState == 3)
        {
            hazardsActive = true;
            // Subtle engine idle vibration
            bodyDropY += Math.Sin(_time * 38.0) * 0.45;
            // Santa driver is OUTSIDE lifting the tree during 0.15..2.65 s!
            driverInside = _treePhaseTime < 0.15 || _treePhaseTime > 2.65;
            // Roof landing squat bounce (-6 px suspension drop with 2 damped bounces!)
            if (_golfSquat > 0)
            {
                double sq = 1.0 - _golfSquat;
                bodyDropY += 6.2 * Math.Exp(-sq * 3.2) * Math.Abs(Math.Cos(sq * Math.PI * 2.2));
            }
            if (_treePhaseTime >= 1.65) bodyDropY += 2.2; // Loaded roof stays slightly compressed!
        }
        else if (_treeState == 4)
        {
            bodyDropY += 2.2;
            highBeamFlash = _treePhaseTime is >= 0.05 and <= 0.65;
            if (_treePhaseTime >= 0.35)
            {
                double lt = Math.Min(1.0, (_treePhaseTime - 0.35) / 1.4);
                pitchDeg = -2.6 * Math.Sin(lt * Math.PI); // Nose lifts slightly on FWD acceleration!
            }
        }

        // Ground shadow under Golf 2
        dc.DrawEllipse(WinterTheme.IceShadow, null, new Point(_golfX + 98, 422), 82, 6.5);

        // Select paint variant (Trip 0: Tornado Red, Trip 1: Black GTI, Trip 2: Alpine White)
        var carBody = (_chopTrips % 3) switch
        {
            1 => WinterTheme.Golf2BlackGtiBodyDrawing,
            2 => WinterTheme.Golf2WhiteBodyDrawing,
            _ => WinterTheme.Golf2BodyDrawing,
        };

        dc.PushTransform(new TranslateTransform(_golfX, carTopY));
        dc.PushTransform(new ScaleTransform(carScale, carScale));

        // ── Suspended Body Group (pitches on braking/accel & squats on roof load!) ──
        dc.PushTransform(new TranslateTransform(0, bodyDropY));
        dc.PushTransform(new RotateTransform(pitchDeg, 114, 134));

        // Optional crisp High-Beam Flash cone on Beat 4 launch!
        if (highBeamFlash)
        {
            dc.DrawGeometry(WinterTheme.GolfHighBeamBrush, null, GolfHighBeamGeo);
        }

        // ── Roof-Loaded Team Sunflower Tree (Phase B swing-in → strapped on roof rack!) ──
        if (_treeState == 4 || (_treeState == 3 && _treePhaseTime >= 0.95))
        {
            double swingT = _treeState == 3 ? Math.Clamp((_treePhaseTime - 0.95) / 0.70, 0.0, 1.0) : 1.0;
            // Smooth center-of-mass arc from the fallen snow spot right onto the roof rack!
            double ease = 1.0 - Math.Pow(1.0 - swingT, 3.0);
            double arcX = (1.0 - ease) * 34.0;
            double arcY = ((1.0 - ease) * 56.0) - (Math.Sin(swingT * Math.PI) * 34.0);
            double arcRot = (1.0 - ease) * 18.0;

            dc.PushTransform(new TranslateTransform(arcX, arcY));
            dc.PushTransform(new RotateTransform(arcRot, 92, 68));
            dc.DrawDrawing(WinterTheme.Golf2RoofTreeDrawing);

            // Fluttering red warning flag pops onto overhanging rear treetop at 2.35 s!
            if (_treeState == 4 || _treePhaseTime >= 2.35)
            {
                double flutter = Math.Sin(_time * (_treeState == 4 ? 18.0 : 6.0)) * 2.4;
                var flag = new StreamGeometry();
                using (var ctx = flag.Open())
                {
                    ctx.BeginFigure(new Point(20, 70), true, true);
                    ctx.LineTo(new Point(6, 65 + flutter), true, false);
                    ctx.LineTo(new Point(9, 71 + (flutter * 0.5)), true, false);
                    ctx.LineTo(new Point(5, 78 - flutter), true, false);
                    ctx.LineTo(new Point(21, 74), true, false);
                }
                dc.DrawGeometry(WinterTheme.WarningFlagRed, null, flag);
            }

            dc.Pop();
            dc.Pop();
        }

        // Main 1:1 VW Golf 2 Hatchback Body
        dc.DrawDrawing(carBody);

        // Santa-hat driver sitting inside the cabin when driving!
        if (driverInside)
        {
            dc.DrawDrawing(WinterTheme.Golf2DriverInCabDrawing);
        }

        // Two golden ratchet straps snapping tight one by one (left at 1.90 s, right at 2.18 s)!
        if (_treeState == 4 || (_treeState == 3 && _treePhaseTime >= 1.90))
        {
            double s1 = _treeState == 3 ? Math.Min(1.0, (_treePhaseTime - 1.90) / 0.18) : 1.0;
            dc.DrawRoundedRectangle(WinterTheme.SunflowerGold, WinterTheme.StrapBorderPen, new Rect(65, 54, 2.8, 29 * s1), 1, 1);
        }
        if (_treeState == 4 || (_treeState == 3 && _treePhaseTime >= 2.18))
        {
            double s2 = _treeState == 3 ? Math.Min(1.0, (_treePhaseTime - 2.18) / 0.18) : 1.0;
            dc.DrawRoundedRectangle(WinterTheme.SunflowerGold, WinterTheme.StrapBorderPen, new Rect(112, 53, 2.8, 30 * s2), 1, 1);
        }

        // Glowing RED brake light flare during sharp snow brake!
        if (braking)
        {
            dc.DrawRectangle(WinterTheme.BrakeLensBright, null, new Rect(22, 110.5, 7.5, 5.5));
            dc.DrawEllipse(WinterTheme.GolfBrakeHalo, null, new Point(23, 113), 22, 22);
        }

        // Rhythmic AMBER hazard blinkers front & rear while parked/loading!
        if (hazardsActive && ((int)(_time * 4.4) % 2) == 0)
        {
            dc.DrawRectangle(WinterTheme.HazardLensBright, null, new Rect(22, 104.5, 7.5, 6));
            dc.DrawEllipse(WinterTheme.GolfHazardHalo, null, new Point(24, 107.5), 20, 20);
            dc.DrawRoundedRectangle(WinterTheme.HazardLensBright, null, new Rect(200, 123.5, 7, 3.2), 1, 1);
            dc.DrawEllipse(WinterTheme.GolfHazardHalo, null, new Point(204, 125), 18, 18);
        }

        dc.Pop();
        dc.Pop();

        // Multi-slot Golf 2 alloy wheels (planted firmly on the foreground snow lane while the body squats!)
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

        // ── Standing Santa-Hat Driver outside the car during the "Hau-Ruck!" loading beat! ──
        if (_treeState == 3 && !driverInside)
        {
            double dx = _golfX + 94;
            double bob = 0;
            double lean = 0;

            if (_treePhaseTime < 0.95)
            {
                // Stepping over & heaving "1–2 Hau-Ruck!"
                double p = (_treePhaseTime - 0.15) / 0.80;
                dx = _golfX + 94 + (Math.Clamp(p * 2.2, 0, 1) * 32);
                bob = Math.Abs(Math.Sin(p * Math.PI * 3.0)) * -3.5;
                lean = Math.Sin(p * Math.PI * 2.0) * -10.0;
            }
            else if (_treePhaseTime < 1.75)
            {
                // Heaving upward onto the roof rack!
                double p = (_treePhaseTime - 0.95) / 0.80;
                dx = _golfX + 126 - (p * 18);
                bob = -Math.Sin(p * Math.PI) * 5.0;
                lean = -12.0 * Math.Sin(p * Math.PI);
            }
            else
            {
                // Checking straps & jogging back to the driver door!
                double p = Math.Clamp((_treePhaseTime - 1.75) / 0.90, 0, 1);
                dx = _golfX + 108 - (p * 18);
                bob = Math.Abs(Math.Sin(p * Math.PI * 3.0)) * -2.5;
            }

            dc.PushTransform(new TranslateTransform(dx, 422 + bob));
            dc.PushTransform(new RotateTransform(lean));
            dc.DrawDrawing(WinterTheme.Golf2DriverStandingDrawing);
            dc.Pop();
            dc.Pop();
        }
    }

    private void DrawSidebarToolsUpgraded(DrawingContext dc)
    {
        double mittenLift = _hoverMitten ? -3.0 : 0.0;
        double shovelLift = _hoverShovel ? -3.0 : 0.0;

        var mittenRect = new Rect(14, 418 + mittenLift, 22, 28);
        var shovelRect = new Rect(44, 412 + shovelLift, 30, 34);

        if (_hoverMitten || _rolling.Active)
            dc.DrawRoundedRectangle(WinterTheme.PillBg, WinterTheme.ToolActivePen, new Rect(10, 414 + mittenLift, 30, 35), 8, 8);
        if (_hoverShovel)
            dc.DrawRoundedRectangle(WinterTheme.PillBg, WinterTheme.ToolActivePen, new Rect(41, 409 + shovelLift, 36, 40), 8, 8);

        dc.DrawImage(WinterTheme.MittenSprite, mittenRect);
        dc.DrawImage(WinterTheme.ShovelSprite, shovelRect);

        if (_hoverShovel)
            DrawMiniBadge(dc, 62, 395, "Räum-LKW rufen");
        else if (_hoverMitten || _hintOpacity > 0.05)
        {
            dc.PushOpacity(_hoverMitten ? 1.0 : _hintOpacity);
            DrawMiniBadge(dc, 122, 395, "Im Schnee ziehen → Schneemann");
            dc.Pop();
        }
    }

    private void DrawSnowmanAt(DrawingContext dc, Snowman sm, double cx, double groundY, double s, bool cheering)
    {
        double p = sm.BirthProgress;
        double popScale = p >= 1.0 ? 1.0 : 1.0 + (Math.Sin(p * Math.PI * 1.5) * 0.16 * (1.0 - p));
        double totalScale = s * popScale;

        dc.DrawEllipse(WinterTheme.IceShadow, null, new Point(cx, groundY + 3.5), 25 * s, 5.4 * s);

        dc.PushTransform(new TranslateTransform(cx, groundY));
        dc.PushTransform(new ScaleTransform(totalScale, totalScale));

        // Extra cheerful wave when Golf 2 drives past or when a Run finishes!
        double wave = p < 1.0
            ? Math.Sin(p * Math.PI * 4) * 14.0
            : cheering
                ? Math.Sin((_time * 9.5) + (sm.SlotIndex * 1.4)) * 13.0
                : Math.Sin((_time * 1.4) + sm.SlotIndex) * 2.5;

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

        DrawShadedSnowball(dc, 0, -20, 22.5);
        DrawShadedSnowball(dc, 0, -51, 16.5);
        DrawShadedSnowball(dc, 0, -75, 12.6);

        for (int b = 0; b < 3; b++)
        {
            double by = -56 + (b * 7.5);
            dc.DrawEllipse(WinterTheme.Coal, null, new Point(0, by), 2.0, 2.0);
            dc.DrawEllipse(WinterTheme.PureWhite, null, new Point(-0.6, by - 0.6), 0.55, 0.55);
        }

        Brush scarfMain = sm.StyleIndex switch { 0 => WinterTheme.SunflowerAmber, 1 => WinterTheme.CyanKnit, _ => WinterTheme.PineScarf };
        Brush scarfStripe = sm.StyleIndex switch { 0 => WinterTheme.SunflowerGold, 1 => WinterTheme.CyanKnitLight, _ => WinterTheme.SunflowerGold };
        dc.DrawRoundedRectangle(scarfMain, null, new Rect(-13.5, -65.5, 27, 6.2), 3.1, 3.1);
        dc.DrawRoundedRectangle(scarfMain, null, new Rect(6.5, -62, 6.8, 19), 2.5, 2.5);
        dc.DrawRoundedRectangle(scarfStripe, null, new Rect(7.2, -56, 5.4, 2.2), 0.8, 0.8);
        dc.DrawRoundedRectangle(scarfStripe, null, new Rect(7.2, -50.5, 5.4, 2.2), 0.8, 0.8);

        dc.DrawEllipse(WinterTheme.CheekPink, null, new Point(-6.8, -72.5), 2.7, 1.5);
        dc.DrawEllipse(WinterTheme.CheekPink, null, new Point(6.8, -72.5), 2.7, 1.5);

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

        var nose = new StreamGeometry();
        using (var ctx = nose.Open())
        {
            ctx.BeginFigure(new Point(0, -76.0), true, true);
            ctx.LineTo(new Point(11.5, -73.8), true, false);
            ctx.LineTo(new Point(0, -72.0), true, false);
        }
        dc.DrawGeometry(WinterTheme.CarrotOrange, null, nose);

        dc.DrawEllipse(WinterTheme.Coal, null, new Point(-4.2, -69.5), 0.95, 0.95);
        dc.DrawEllipse(WinterTheme.Coal, null, new Point(-1.6, -68.2), 0.95, 0.95);
        dc.DrawEllipse(WinterTheme.Coal, null, new Point(1.6, -68.2), 0.95, 0.95);
        dc.DrawEllipse(WinterTheme.Coal, null, new Point(4.2, -69.5), 0.95, 0.95);

        if (sm.StyleIndex == 0)
        {
            dc.DrawRoundedRectangle(WinterTheme.Coal, null, new Rect(-15.5, -87.5, 31, 3.8), 1.9, 1.9);
            dc.DrawRoundedRectangle(WinterTheme.HatBody, null, new Rect(-10.2, -103, 20.4, 16.5), 2.2, 2.2);
            dc.DrawRectangle(WinterTheme.SunflowerAmber, null, new Rect(-10.2, -90.5, 20.4, 3.2));
            dc.DrawEllipse(WinterTheme.PureWhite, null, new Point(0, -103), 8.2, 2.2);
            DrawSunflower(dc, -9.8, -90.0, 0.65, -14);
        }
        else
        {
            Brush knitMain = sm.StyleIndex == 1 ? WinterTheme.CyanKnit : WinterTheme.BerryKnit;
            Brush knitLight = sm.StyleIndex == 1 ? WinterTheme.CyanKnitLight : WinterTheme.BerryKnitLight;
            dc.DrawEllipse(knitMain, null, new Point(0, -88), 11.2, 10.5);
            dc.DrawRoundedRectangle(knitLight, null, new Rect(-12.2, -89.2, 24.4, 5.2), 2.6, 2.6);
            dc.DrawRoundedRectangle(knitMain, null, new Rect(-11.2, -88.2, 22.4, 3.2), 1.6, 1.6);
            dc.DrawEllipse(WinterTheme.PureWhite, null, new Point(0, -99.5), 4.6, 4.4);
        }

        dc.Pop();
        dc.Pop();
    }

    private void DrawPartialSnowmanStackAt(DrawingContext dc, double cx, double groundY, double s)
    {
        double squash = 1.0 + (Math.Sin(_stackBounce * Math.PI) * 0.12);
        double stretch = 1.0 / squash;

        dc.DrawEllipse(WinterTheme.IceShadow, null, new Point(cx, groundY + 3.5), 23 * s, 5.0 * s);
        dc.PushTransform(new TranslateTransform(cx, groundY));
        dc.PushTransform(new ScaleTransform(s * squash, s * stretch));

        DrawShadedSnowball(dc, 0, -20, 22.0);
        if (_stackBalls >= 2)
            DrawShadedSnowball(dc, 0, -51, 16.0);

        double nextY = _stackBalls == 1 ? -51 : -75;
        double nextR = _stackBalls == 1 ? 15.5 : 11.5;
        dc.DrawEllipse(null, WinterTheme.GhostBallPen, new Point(0, nextY), nextR, nextR);
        dc.Pop();
        dc.Pop();

        DrawMiniBadge(dc, cx, groundY - (96 * s), $"{_stackBalls} / 3");
    }

    private void DrawParticlesUpgraded(DrawingContext dc)
    {
        for (int i = 0; i < _particles.Count; i++)
        {
            var pt = _particles[i];
            double alpha = Math.Clamp(pt.Life / pt.MaxLife, 0, 1);
            dc.PushOpacity(alpha);
            switch (pt.Kind)
            {
                case 1: // Golden Team Sunflower celebration sparkle
                    dc.DrawEllipse(WinterTheme.SunflowerGold, null, new Point(pt.X, pt.Y), pt.Radius, pt.Radius);
                    dc.DrawEllipse(WinterTheme.PureWhite, null, new Point(pt.X, pt.Y), pt.Radius * 0.45, pt.Radius * 0.45);
                    break;
                case 2: // Passive snow-brush crumb (subtle blue rim so it reads crisply over the pure white sheet!)
                    dc.DrawEllipse(WinterTheme.SnowCrumbFill, WinterTheme.SnowCrumbEdgePen, new Point(pt.X, pt.Y), pt.Radius, pt.Radius);
                    break;
                case 3: // Flying wood chip from axe chop
                    dc.DrawRoundedRectangle(WinterTheme.WoodChipBrush, null,
                        new Rect(pt.X - pt.Radius, pt.Y - (pt.Radius * 0.55), pt.Radius * 2.1, pt.Radius * 1.1), 0.9, 0.9);
                    break;
                case 4: // Soft cold Golf 2 exhaust cloud
                    dc.PushOpacity(0.55);
                    dc.DrawEllipse(WinterTheme.ExhaustBrush, null, new Point(pt.X, pt.Y), pt.Radius, pt.Radius);
                    dc.Pop();
                    break;
                default: // Pure white snow spray
                    dc.DrawEllipse(WinterTheme.PureWhite, null, new Point(pt.X, pt.Y), pt.Radius, pt.Radius);
                    break;
            }
            dc.Pop();
        }
    }
}
