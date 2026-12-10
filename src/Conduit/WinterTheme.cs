using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Conduit;

/// <summary>
/// Class 1 of 2 for the seasonal "Team Sunflower" winter mode.
/// Swaps only the dynamic shell tokens (<c>Shell*</c> in <c>App.xaml</c>) and the native Windows 11 frame border
/// between the default grey shell and the deep winter-night shell – the white working sheet stays untouched.
/// Also caches all frozen brushes, pens, radial glow gradients and crisp pixel-art sprites used by <see cref="WinterOverlay"/>.
/// </summary>
internal static partial class WinterTheme
{
    public static bool IsEnabled { get; private set; }

    public static event EventHandler? Changed;

    public static bool Toggle(Window? window = null)
    {
        SetEnabled(!IsEnabled, window);
        return IsEnabled;
    }

    public static void SetEnabled(bool enabled, Window? window = null)
    {
        if (IsEnabled == enabled) return;
        IsEnabled = enabled;

        if (Application.Current?.Resources is { } res)
        {
            if (enabled)
            {
                res["ShellBackground"] = NightSkyBrush;
                res["ShellInk"] = Freeze(new SolidColorBrush(Color.FromRgb(0xF8, 0xFA, 0xFC)));
                res["ShellMuted"] = Freeze(new SolidColorBrush(Color.FromRgb(0x94, 0xA3, 0xB8)));
                res["ShellSubtle"] = Freeze(new SolidColorBrush(Color.FromRgb(0xCB, 0xD5, 0xE1)));
                res["ShellLine"] = Freeze(new SolidColorBrush(Color.FromArgb(0x24, 0xFF, 0xFF, 0xFF)));
                res["ShellChip"] = Freeze(new SolidColorBrush(Color.FromArgb(0x1E, 0xFF, 0xFF, 0xFF)));
                res["ShellChipHover"] = Freeze(new SolidColorBrush(Color.FromArgb(0x32, 0xFF, 0xFF, 0xFF)));
                res["ShellBtnHover"] = Freeze(new SolidColorBrush(Color.FromArgb(0x22, 0xFF, 0xFF, 0xFF)));
                res["ShellBtnPressed"] = Freeze(new SolidColorBrush(Color.FromArgb(0x38, 0xFF, 0xFF, 0xFF)));
            }
            else
            {
                res["ShellBackground"] = Freeze(new SolidColorBrush(Color.FromRgb(0xE6, 0xE7, 0xEB)));
                res["ShellInk"] = Freeze(new SolidColorBrush(Color.FromRgb(0x0B, 0x0D, 0x12)));
                res["ShellMuted"] = Freeze(new SolidColorBrush(Color.FromRgb(0x5B, 0x62, 0x70)));
                res["ShellSubtle"] = Freeze(new SolidColorBrush(Color.FromRgb(0x8A, 0x90, 0x9C)));
                res["ShellLine"] = Freeze(new SolidColorBrush(Color.FromRgb(0xE6, 0xE8, 0xEC)));
                res["ShellChip"] = Freeze(new SolidColorBrush(Color.FromRgb(0xF2, 0xF3, 0xF5)));
                res["ShellChipHover"] = Freeze(new SolidColorBrush(Color.FromRgb(0xE7, 0xE9, 0xED)));
                res["ShellBtnHover"] = Freeze(new SolidColorBrush(Color.FromArgb(0x14, 0x0B, 0x0D, 0x12)));
                res["ShellBtnPressed"] = Freeze(new SolidColorBrush(Color.FromArgb(0x24, 0x0B, 0x0D, 0x12)));
            }
        }

        if (window is not null) ApplyWindowFrame(window, enabled);
        Changed?.Invoke(null, EventArgs.Empty);
    }

    public static void ApplyWindowFrame(Window window, bool winter)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;
        // COLORREF = 0x00BBGGRR
        int caption = winter ? 0x001E1009 : 0x00EBE7E6;
        int border = winter ? 0x00321B10 : 0x00DAD6D5;
        _ = DwmSetWindowAttribute(hwnd, 35, ref caption, sizeof(int));
        _ = DwmSetWindowAttribute(hwnd, 34, ref border, sizeof(int));
    }

    // ── Cached frozen brushes, gradients & pens (zero per-frame allocations) ──

    internal static readonly LinearGradientBrush NightSkyBrush = Freeze(new LinearGradientBrush(
        new GradientStopCollection
        {
            new(Color.FromRgb(0x09, 0x10, 0x1E), 0.0),
            new(Color.FromRgb(0x10, 0x1B, 0x32), 0.50),
            new(Color.FromRgb(0x16, 0x26, 0x44), 1.0),
        },
        new Point(0, 0), new Point(0, 1)));

    internal static readonly RadialGradientBrush SoftFlakeBrush = Freeze(new RadialGradientBrush(
        new GradientStopCollection
        {
            new(Color.FromArgb(0xEE, 0xFF, 0xFF, 0xFF), 0.0),
            new(Color.FromArgb(0x70, 0xE0, 0xF2, 0xFE), 0.55),
            new(Color.FromArgb(0x00, 0xE0, 0xF2, 0xFE), 1.0),
        }));

    internal static readonly RadialGradientBrush BulbHaloWarm = Freeze(new RadialGradientBrush(
        new GradientStopCollection
        {
            new(Color.FromArgb(0xEE, 0xFF, 0xFD, 0xF5), 0.0),
            new(Color.FromArgb(0x88, 0xFD, 0xE6, 0x8A), 0.26),
            new(Color.FromArgb(0x22, 0xF5, 0x9E, 0x0B), 0.62),
            new(Color.FromArgb(0x00, 0xF5, 0x9E, 0x0B), 1.0),
        }));

    internal static readonly RadialGradientBrush BulbHaloGold = Freeze(new RadialGradientBrush(
        new GradientStopCollection
        {
            new(Color.FromArgb(0xF0, 0xFF, 0xFB, 0xEB), 0.0),
            new(Color.FromArgb(0x90, 0xFF, 0xC5, 0x31), 0.28),
            new(Color.FromArgb(0x24, 0xE4, 0x8D, 0x0B), 0.64),
            new(Color.FromArgb(0x00, 0xE4, 0x8D, 0x0B), 1.0),
        }));

    internal static readonly RadialGradientBrush BulbHaloPeach = Freeze(new RadialGradientBrush(
        new GradientStopCollection
        {
            new(Color.FromArgb(0xEA, 0xFF, 0xF7, 0xED), 0.0),
            new(Color.FromArgb(0x78, 0xFD, 0xBA, 0x74), 0.28),
            new(Color.FromArgb(0x1E, 0xEA, 0x58, 0x0C), 0.64),
            new(Color.FromArgb(0x00, 0xEA, 0x58, 0x0C), 1.0),
        }));

    internal static readonly RadialGradientBrush BeaconHalo = Freeze(new RadialGradientBrush(
        new GradientStopCollection
        {
            new(Color.FromArgb(0xF2, 0xFF, 0xFB, 0xEB), 0.0),
            new(Color.FromArgb(0x9E, 0xFF, 0xC5, 0x31), 0.34),
            new(Color.FromArgb(0x00, 0xF5, 0x9E, 0x0B), 1.0),
        }));

    internal static readonly RadialGradientBrush LanternGlow = Freeze(new RadialGradientBrush(
        new GradientStopCollection
        {
            new(Color.FromArgb(0xE0, 0xFF, 0xFB, 0xEB), 0.0),
            new(Color.FromArgb(0x70, 0xFF, 0xC5, 0x31), 0.22),
            new(Color.FromArgb(0x22, 0xE4, 0x8D, 0x0B), 0.56),
            new(Color.FromArgb(0x00, 0xE4, 0x8D, 0x0B), 1.0),
        }));

    internal static readonly RadialGradientBrush StarAura = Freeze(new RadialGradientBrush(
        new GradientStopCollection
        {
            new(Color.FromArgb(0xCC, 0xFF, 0xF7, 0xD6), 0.0),
            new(Color.FromArgb(0x5C, 0xFF, 0xC5, 0x31), 0.34),
            new(Color.FromArgb(0x18, 0xE4, 0x8D, 0x0B), 0.68),
            new(Color.FromArgb(0x00, 0xE4, 0x8D, 0x0B), 1.0),
        }));

    internal static readonly RadialGradientBrush Snowball3D = Freeze(new RadialGradientBrush(
        new GradientStopCollection
        {
            new(Color.FromRgb(0xFF, 0xFF, 0xFF), 0.0),
            new(Color.FromRgb(0xF2, 0xF8, 0xFE), 0.58),
            new(Color.FromRgb(0xCA, 0xDF, 0xF6), 0.86),
            new(Color.FromRgb(0xA6, 0xC3, 0xE7), 1.0),
        })
    {
        GradientOrigin = new Point(0.34, 0.28),
        Center = new Point(0.45, 0.44),
        RadiusX = 0.66,
        RadiusY = 0.66,
    });

    internal static readonly LinearGradientBrush SnowDrapeBrush = Freeze(new LinearGradientBrush(
        new GradientStopCollection
        {
            new(Color.FromRgb(0xFF, 0xFF, 0xFF), 0.0),
            new(Color.FromRgb(0xF0, 0xF7, 0xFE), 0.65),
            new(Color.FromRgb(0xBC, 0xD4, 0xEF), 1.0),
        },
        new Point(0, 0), new Point(0, 1)));

    internal static readonly LinearGradientBrush GroundFarBrush = Freeze(new LinearGradientBrush(
        Color.FromRgb(0x1D, 0x33, 0x58), Color.FromRgb(0x10, 0x1F, 0x3A), 90));

    internal static readonly LinearGradientBrush GroundMidBrush = Freeze(new LinearGradientBrush(
        Color.FromRgb(0xCE, 0xE0, 0xF6), Color.FromRgb(0x9A, 0xB6, 0xDC), 90));

    internal static readonly LinearGradientBrush GroundFrontBrush = Freeze(new LinearGradientBrush(
        new GradientStopCollection
        {
            new(Color.FromRgb(0xFF, 0xFF, 0xFF), 0.0),
            new(Color.FromRgb(0xEF, 0xF6, 0xFE), 0.52),
            new(Color.FromRgb(0xD3, 0xE4, 0xF8), 1.0),
        },
        new Point(0, 0), new Point(0, 1)));

    internal static readonly LinearGradientBrush PineShadowBrush = Freeze(new LinearGradientBrush(
        Color.FromRgb(0x0C, 0x34, 0x29), Color.FromRgb(0x05, 0x1A, 0x14), 90));

    internal static readonly LinearGradientBrush PineMidBrush = Freeze(new LinearGradientBrush(
        new GradientStopCollection
        {
            new(Color.FromRgb(0x1E, 0x64, 0x4E), 0.0),
            new(Color.FromRgb(0x12, 0x43, 0x35), 0.58),
            new(Color.FromRgb(0x0A, 0x28, 0x1F), 1.0),
        },
        new Point(0.25, 0), new Point(0.75, 1)));

    internal static readonly LinearGradientBrush PineLightBrush = Freeze(new LinearGradientBrush(
        new GradientStopCollection
        {
            new(Color.FromRgb(0x2F, 0x89, 0x6D), 0.0),
            new(Color.FromRgb(0x1A, 0x59, 0x47), 0.62),
            new(Color.FromRgb(0x0E, 0x38, 0x2C), 1.0),
        },
        new Point(0.3, 0), new Point(0.7, 1)));

    internal static readonly SolidColorBrush PureWhite = Freeze(new SolidColorBrush(Colors.White));
    internal static readonly SolidColorBrush IceShadow = Freeze(new SolidColorBrush(Color.FromArgb(0x75, 0x8A, 0xAA, 0xD2)));
    internal static readonly SolidColorBrush TrackSnow = Freeze(new SolidColorBrush(Color.FromArgb(0xAA, 0xBD, 0xD5, 0xF0)));
    internal static readonly SolidColorBrush SunflowerGold = Freeze(new SolidColorBrush(Color.FromRgb(0xFF, 0xC5, 0x31)));
    internal static readonly SolidColorBrush SunflowerAmber = Freeze(new SolidColorBrush(Color.FromRgb(0xE4, 0x8D, 0x0B)));
    internal static readonly SolidColorBrush SunflowerHighlight = Freeze(new SolidColorBrush(Color.FromArgb(0xBA, 0xFE, 0xF3, 0xC7)));
    internal static readonly SolidColorBrush SunflowerCore = Freeze(new SolidColorBrush(Color.FromRgb(0x5F, 0x3C, 0x17)));
    internal static readonly SolidColorBrush SunflowerCoreDark = Freeze(new SolidColorBrush(Color.FromRgb(0x3F, 0x24, 0x0D)));
    internal static readonly SolidColorBrush SepalGreen = Freeze(new SolidColorBrush(Color.FromRgb(0x28, 0x76, 0x5A)));
    internal static readonly SolidColorBrush BarkDark = Freeze(new SolidColorBrush(Color.FromRgb(0x3B, 0x21, 0x0D)));
    internal static readonly SolidColorBrush BarkLight = Freeze(new SolidColorBrush(Color.FromRgb(0x63, 0x3F, 0x1A)));
    internal static readonly SolidColorBrush Coal = Freeze(new SolidColorBrush(Color.FromRgb(0x0F, 0x17, 0x2A)));
    internal static readonly SolidColorBrush CheekPink = Freeze(new SolidColorBrush(Color.FromArgb(0x78, 0xFB, 0x71, 0x85)));
    internal static readonly SolidColorBrush CarrotOrange = Freeze(new SolidColorBrush(Color.FromRgb(0xF9, 0x73, 0x16)));
    internal static readonly SolidColorBrush HatBody = Freeze(new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B)));
    internal static readonly SolidColorBrush CyanKnit = Freeze(new SolidColorBrush(Color.FromRgb(0x06, 0xB6, 0xD4)));
    internal static readonly SolidColorBrush CyanKnitLight = Freeze(new SolidColorBrush(Color.FromRgb(0x67, 0xE8, 0xF9)));
    internal static readonly SolidColorBrush BerryKnit = Freeze(new SolidColorBrush(Color.FromRgb(0xE1, 0x1D, 0x48)));
    internal static readonly SolidColorBrush BerryKnitLight = Freeze(new SolidColorBrush(Color.FromRgb(0xFB, 0x71, 0x85)));
    internal static readonly SolidColorBrush PineScarf = Freeze(new SolidColorBrush(Color.FromRgb(0x15, 0x6B, 0x50)));
    internal static readonly SolidColorBrush SocketBrush = Freeze(new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55)));
    internal static readonly SolidColorBrush BulbWarmCore = Freeze(new SolidColorBrush(Color.FromRgb(0xFE, 0xF3, 0xC7)));
    internal static readonly SolidColorBrush BulbGoldCore = Freeze(new SolidColorBrush(Color.FromRgb(0xFD, 0xE0, 0x47)));
    internal static readonly SolidColorBrush BulbPeachCore = Freeze(new SolidColorBrush(Color.FromRgb(0xFE, 0xD7, 0xAA)));
    internal static readonly SolidColorBrush UnderShadow = Freeze(new SolidColorBrush(Color.FromArgb(0x88, 0x04, 0x14, 0x0F)));
    internal static readonly SolidColorBrush PillBg = Freeze(new SolidColorBrush(Color.FromArgb(0xB8, 0x0F, 0x17, 0x2A)));

    internal static readonly Pen WireDarkPen = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromArgb(0xCC, 0x0B, 0x13, 0x24))), 2.1) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
    internal static readonly Pen WireHighlightPen = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromArgb(0x6B, 0x94, 0xA3, 0xB8))), 0.95) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
    internal static readonly Pen GarlandPen = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromArgb(0x78, 0xFD, 0xE6, 0x8A))), 1.0) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
    internal static readonly Pen SnowEdgePen = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromRgb(0xC5, 0xDA, 0xF3))), 1.0) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
    internal static readonly Pen TwigPen = Freeze(new Pen(SunflowerCore, 2.2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
    internal static readonly Pen IronPen = Freeze(new Pen(SocketBrush, 3.1) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
    internal static readonly Pen IronThinPen = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69))), 1.4) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
    internal static readonly Pen ToolActivePen = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromArgb(0xCC, 0xFF, 0xC5, 0x31))), 1.4));
    internal static readonly Pen TrailPen = Freeze(new Pen(TrackSnow, 5.5) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
    internal static readonly Pen BlinkPen = Freeze(new Pen(Coal, 1.5) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
    internal static readonly Pen RollRingPen = Freeze(new Pen(SunflowerGold, 1.8) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
    internal static readonly Pen GhostBallPen = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromArgb(0x99, 0x7D, 0xD3, 0xFC))), 1.3) { DashStyle = new DashStyle([3, 3], 0) });

    // ── Hidden Gimmicks (Santa Sleigh + 1:1 VW Golf 2 + Forged Axe) ──

    internal static readonly RadialGradientBrush RudolphHalo = Freeze(new RadialGradientBrush(
        new GradientStopCollection
        {
            new(Color.FromArgb(0xFF, 0xFF, 0x4D, 0x4F), 0.0),
            new(Color.FromArgb(0x99, 0xEF, 0x44, 0x44), 0.42),
            new(Color.FromArgb(0x00, 0xEF, 0x44, 0x44), 1.0),
        }));

    internal static readonly LinearGradientBrush GolfHeadlightBeam = Freeze(new LinearGradientBrush(
        new GradientStopCollection
        {
            new(Color.FromArgb(0xBA, 0xFF, 0xFB, 0xEB), 0.0),
            new(Color.FromArgb(0x48, 0xFD, 0xE6, 0x8A), 0.48),
            new(Color.FromArgb(0x00, 0xFD, 0xE6, 0x8A), 1.0),
        },
        new Point(0, 0.5), new Point(1, 0.5)));

    internal static readonly SolidColorBrush WoodChipBrush = Freeze(new SolidColorBrush(Color.FromRgb(0xD9, 0x77, 0x06)));
    internal static readonly SolidColorBrush StumpInnerBrush = Freeze(new SolidColorBrush(Color.FromArgb(0xB8, 0xFD, 0xE6, 0x8A)));
    internal static readonly SolidColorBrush SproutGreen = Freeze(new SolidColorBrush(Color.FromRgb(0x2A, 0x8E, 0x6E)));
    internal static readonly SolidColorBrush ExhaustBrush = Freeze(new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)));

    internal static readonly BitmapSource SantaSleighSprite = BuildPixelSprite(
    [
        "...............................................................Y.Y....",
        "............RRRR..................................Y.Y.........kBBBB...",
        ".....YYY...WRRRR..................Y.Y............kBBBB.......kBBBBBBR.",
        "....BBGB...WWWWWW................kBBBB..........kBBBBBB......Wbbbbbb..",
        "...GGGGBB...ppW.................kBBBBBB.........Wbbbbbb.......dd..dd..",
        "...GGGGBB...pWWW..W.............Wbbbbbb..........dd..dd...............",
        "..RRRRRRR..RRRRRRR..............dd..dd................................",
        ".rRRRRRRRRRRRRRRRRR.YY................................................",
        ".rYYYYYYYYYYYYYYYYYYRRYYYYYYYYYYYYYYYYYYYYYYYYYYYYYYYYYYYYYYYYYYYY....",
        ".rRRRRRRRRRRRRRRRRRRRR................................................",
        ".rRRRRRRRRRRRRRRRRRR..................................................",
        "......................W...............................................",
        ".....O..........O....YY...............................................",
        "YYYYYYYYYYYYYYYYYYYYYY................................................",
    ],
    new Dictionary<char, Color>
    {
        ['R'] = Color.FromRgb(0xDC, 0x26, 0x26),
        ['r'] = Color.FromRgb(0x99, 0x1B, 0x1B),
        ['W'] = Color.FromRgb(0xFF, 0xFF, 0xFF),
        ['p'] = Color.FromRgb(0xFD, 0xBA, 0x74),
        ['Y'] = Color.FromRgb(0xFF, 0xC5, 0x31),
        ['O'] = Color.FromRgb(0xE4, 0x8D, 0x0B),
        ['G'] = Color.FromRgb(0x16, 0xA3, 0x4A),
        ['B'] = Color.FromRgb(0xB4, 0x53, 0x09),
        ['b'] = Color.FromRgb(0x92, 0x40, 0x0E),
        ['d'] = Color.FromRgb(0x78, 0x35, 0x0F),
        ['k'] = Color.FromRgb(0xFDE68A >> 16, (0xFDE68A >> 8) & 0xFF, 0xFDE68A & 0xFF),
    });

    internal static readonly DrawingGroup Golf2BodyDrawing = BuildGolf2BodyDrawing();
    internal static readonly DrawingGroup Golf2WheelDrawing = BuildGolf2WheelDrawing();
    internal static readonly DrawingGroup AxeDrawing = BuildAxeDrawing();

    private static DrawingGroup BuildGolf2BodyDrawing()
    {
        // 1:1 authentic Tornado-Red VW Golf 2 (2-door hatchback silhouette, Dreiecksfenster bar,
        // orange-over-red taillight, thin black Mk2 bumpers & slim roof rack; local coords x:0..215, y:0..150).
        var outline = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromRgb(0x09, 0x09, 0x0B))), 1.35) { LineJoin = PenLineJoin.Round });
        var thinOutline = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromRgb(0x09, 0x09, 0x0B))), 0.95) { LineJoin = PenLineJoin.Round });
        var creasePen = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromArgb(0xB8, 0x09, 0x09, 0x0B))), 0.85));
        var mullionPen = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromRgb(0x09, 0x09, 0x0B))), 1.8));
        var roofSpecPen = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromArgb(0x90, 0xEF, 0x44, 0x44))), 1.0));
        var bumperLinePen = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromRgb(0x52, 0x52, 0x5B))), 0.8));

        var redBody = Freeze(new SolidColorBrush(Color.FromRgb(0xB8, 0x09, 0x09)));
        var glass = Freeze(new SolidColorBrush(Color.FromRgb(0xA5, 0xF3, 0xFC)));
        var bumper = Freeze(new SolidColorBrush(Color.FromRgb(0x27, 0x27, 0x2A)));
        var chassis = Freeze(new SolidColorBrush(Color.FromRgb(0x09, 0x09, 0x0B)));
        var tailOrange = Freeze(new SolidColorBrush(Color.FromRgb(0xF9, 0x73, 0x16)));
        var tailRed = Freeze(new SolidColorBrush(Color.FromRgb(0xEF, 0x44, 0x44)));
        var silver = Freeze(new SolidColorBrush(Color.FromRgb(0xD4, 0xD4, 0xD8)));
        var darkMetal = Freeze(new SolidColorBrush(Color.FromRgb(0x18, 0x18, 0x1B)));

        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            // Headlight beam shining right into the night
            dc.DrawGeometry(GolfHeadlightBeam, null, Parse("M 205,110 L 256,98 L 256,148 L 205,123 Z"));

            // Slim roof rack bar
            dc.DrawRoundedRectangle(darkMetal, null, new Rect(50, 79, 76, 2.4), 1, 1);

            // Exhaust tip, black underbody & front chin spoiler lip
            dc.DrawRectangle(chassis, null, new Rect(19, 137, 12, 3.2));
            dc.DrawGeometry(chassis, null, Parse("M 36,138 L 194,138 L 188,142 L 42,141 Z"));
            dc.DrawGeometry(chassis, null, Parse("M 190,138 L 201,139 L 198,142 L 190,140 Z"));

            // Iconic 2-door Golf 2 hatchback body
            dc.DrawGeometry(redBody, outline, Parse(
                "M 24,134 L 22,106 C 24,103 28,100 32,97 L 48,84 C 52,81.5 58,81 70,81 L 122,81 " +
                "C 130,81 134,82 138,85 L 157,101 C 174,103 192,105.5 204,109 L 206,122 L 206,132 " +
                "C 204,136 197,139 189,139 L 185,137 C 185,117 155,117 155,137 L 71,137 " +
                "C 71,117 41,117 41,137 L 30,137 Z"));

            dc.DrawGeometry(null, roofSpecPen, Parse("M 52,82.8 C 72,82.2 108,82.2 132,83.2"));

            // Windshield sliver + rear side window + front door window with Dreiecksfenster bar!
            dc.DrawGeometry(glass, thinOutline, Parse("M 135,84.5 L 156,101.2 L 149,101.8 L 132,87 Z"));
            dc.DrawGeometry(glass, outline, Parse(
                "M 46,102.5 C 44,102.5 43.5,100.5 45,98.5 L 55,86.5 C 57,84.8 60,84.5 64,84.5 " +
                "L 88,84.5 C 90,84.5 91,85.8 91,88 L 91,100.5 C 91,102 89.8,102.8 88,102.8 Z"));
            dc.DrawGeometry(glass, outline, Parse(
                "M 96,86.5 C 96,85 97.5,84.5 99.5,84.5 L 126,84.8 C 129,84.8 131.5,85.8 134,88 " +
                "L 147.5,100.5 C 149,101.8 148.2,103 146,103 L 98,102.8 C 96.6,102.8 96,101.8 96,100 Z"));
            dc.DrawLine(mullionPen, new Point(127, 84.8), new Point(127, 103));

            // Door handle + body creases + wheel arch lines
            dc.DrawRoundedRectangle(darkMetal, thinOutline, new Rect(97, 106.5, 11, 2.8), 1.2, 1.2);
            dc.DrawRoundedRectangle(silver, null, new Rect(99, 107.3, 6.5, 1.2), 0.5, 0.5);
            dc.DrawLine(creasePen, new Point(29, 112.5), new Point(203, 112.5));
            dc.DrawLine(creasePen, new Point(93.5, 103.5), new Point(94.5, 136.5));
            dc.DrawLine(creasePen, new Point(150, 103.5), new Point(152, 136.5));
            dc.DrawLine(creasePen, new Point(72, 130), new Point(154, 130));
            dc.DrawGeometry(null, creasePen, Parse("M 38,135 C 38,113 74,113 74,135"));
            dc.DrawGeometry(null, creasePen, Parse("M 152,135 C 152,113 188,113 188,135"));

            // Two-tone orange-over-red Golf 2 taillight + glowing front headlight lens
            dc.DrawRectangle(tailOrange, thinOutline, new Rect(22, 104.5, 7.5, 6));
            dc.DrawRectangle(tailRed, thinOutline, new Rect(22, 110.5, 7.5, 5.5));
            dc.DrawGeometry(chassis, null, Parse("M 202,109.5 L 205.5,110 L 207,122 L 203.5,122 Z"));
            dc.DrawGeometry(PureWhite, null, Parse("M 203.5,111 L 206,111.5 L 206.5,118.5 L 204,118.5 Z"));

            // Classic thin black Mk2 rear & front bumpers
            dc.DrawGeometry(bumper, thinOutline, Parse("M 16,121.5 L 36,121.5 L 34,129.5 L 18,129.5 C 15.5,129.5 15,123 16,121.5 Z"));
            dc.DrawLine(bumperLinePen, new Point(17, 125.5), new Point(34, 125.5));
            dc.DrawGeometry(bumper, thinOutline, Parse("M 190,121.5 L 210,121.5 C 212,121.5 212.5,129.5 210,129.5 L 192,129.5 Z"));
            dc.DrawLine(bumperLinePen, new Point(192, 125.5), new Point(210, 125.5));
        }
        group.Freeze();
        return group;
    }

    private static DrawingGroup BuildGolf2WheelDrawing()
    {
        var tire = Freeze(new SolidColorBrush(Color.FromRgb(0x18, 0x18, 0x1B)));
        var rimOuter = Freeze(new SolidColorBrush(Color.FromRgb(0xD4, 0xD4, 0xD8)));
        var rimInner = Freeze(new SolidColorBrush(Color.FromRgb(0xB8, 0xBC, 0xC4)));
        var darkPen = Freeze(new Pen(tire, 1.0));
        var innerPen = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromRgb(0x3F, 0x3F, 0x46))), 0.9));
        var slotPen = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromRgb(0x52, 0x52, 0x5B))), 2.0) { DashStyle = new DashStyle([0.85, 0.85], 0) });

        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            dc.DrawEllipse(tire, darkPen, new Point(0, 0), 15.5, 15.5);
            dc.DrawEllipse(rimOuter, darkPen, new Point(0, 0), 10.2, 10.2);
            dc.DrawEllipse(null, slotPen, new Point(0, 0), 8.2, 8.2);
            dc.DrawEllipse(rimInner, innerPen, new Point(0, 0), 6.4, 6.4);
            dc.DrawRoundedRectangle(rimOuter, innerPen, new Rect(-5.5, -1.3, 11, 2.6), 1, 1);
            dc.DrawEllipse(tire, null, new Point(-2.4, 0), 1.0, 1.0);
        }
        group.Freeze();
        return group;
    }

    private static DrawingGroup BuildAxeDrawing()
    {
        var outline = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromRgb(0x0B, 0x13, 0x24))), 1.5) { LineJoin = PenLineJoin.Round });
        var grip = Freeze(new SolidColorBrush(Color.FromRgb(0x92, 0x40, 0x0E)));
        var blade = Freeze(new SolidColorBrush(Color.FromRgb(0x94, 0xA3, 0xB8)));
        var edge = Freeze(new SolidColorBrush(Color.FromRgb(0xF1, 0xF5, 0xF9)));

        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            dc.DrawGeometry(WoodChipBrush, outline, Parse("M 12,10 L 48,13 C 51,13.5 52,16 49,17.5 L 12,14.5 Z"));
            dc.DrawGeometry(grip, null, Parse("M 38,12 L 49,13.2 L 48.5,17.2 L 38,16 Z"));
            dc.DrawGeometry(blade, outline, Parse("M 4,2 C 12,2 16,5 18,7 L 18,16 C 14,19 8,22 2,22 C 0,15 0,8 4,2 Z"));
            dc.DrawGeometry(edge, null, Parse("M 4,3 C 1,9 1,15 3,21 L 7,20 C 5,14 5,9 7,4 Z"));
        }
        group.Freeze();
        return group;
    }

    private static Geometry Parse(string path)
    {
        var g = Geometry.Parse(path);
        g.Freeze();
        return g;
    }

    // ── Crisp Pixel-Art Sprites (WriteableBitmap, rendered with NearestNeighbor) ──

    internal static readonly BitmapSource SnowplowBeaconOn = BuildPixelSprite(
    [
        "..........kkkk...................",
        ".........kYWWYk..................",
        ".........kYYYYk..................",
        "......kkkkkkkkkkkk...............",
        ".....kWWWWWWWWWWWWk..............",
        ".....kddddddddddddk..............",
        ".....kBIIWWIBBIIBBk..............",
        "...ggkBIIWWIBBIIBBkk.............",
        "...kskBIIIIIBBIIIIkk.............",
        "...kskBIIIIIBBIIIIk.........kkkk.",
        "...kkkkkkkkkkkkkkkkkkkkk...kWWWWk",
        "..kLLLLLLLLLLLLLLLLLLLLk...kIIWWk",
        "..kBBkkkkkBBBBBBBBBDBYYk..kBIIWWk",
        "..kBkkgggkkBBBBkkkBBBYOk..kBIIWWk",
        "..kBkgCCCgkBBBkkggkkBBBkKkkBIIWWk",
        "..kBkgCkgCkBBBkggCgkkBkkkkkBIIWWk",
        "..kBkgCCCgkBBBkggggkkBBk..kBIIWWk",
        "....kkgggkk....kgggk......kBIIWWk",
        ".....kkkkk......kkk.......kkkkkk.",
    ],
    new Dictionary<char, Color>
    {
        ['k'] = Color.FromRgb(0x0B, 0x13, 0x24),
        ['K'] = Color.FromRgb(0x33, 0x41, 0x55),
        ['Y'] = Color.FromRgb(0xFF, 0xC5, 0x31),
        ['O'] = Color.FromRgb(0xF5, 0x9E, 0x0B),
        ['W'] = Color.FromRgb(0xFF, 0xFF, 0xFF),
        ['d'] = Color.FromRgb(0xDB, 0xEA, 0xFE),
        ['I'] = Color.FromRgb(0x93, 0xC5, 0xFD),
        ['L'] = Color.FromRgb(0x60, 0xA5, 0xFA),
        ['B'] = Color.FromRgb(0x25, 0x63, 0xEB),
        ['D'] = Color.FromRgb(0x1E, 0x3A, 0x8A),
        ['g'] = Color.FromRgb(0x47, 0x55, 0x69),
        ['s'] = Color.FromRgb(0x64, 0x74, 0x8B),
        ['C'] = Color.FromRgb(0xCB, 0xD5, 0xE1),
    });

    internal static readonly BitmapSource SnowplowBeaconOff = BuildPixelSprite(
    [
        "..........kkkk...................",
        ".........kOOOOok.................",
        ".........koOOok..................",
        "......kkkkkkkkkkkk...............",
        ".....kWWWWWWWWWWWWk..............",
        ".....kddddddddddddk..............",
        ".....kBIIWWIBBIIBBk..............",
        "...ggkBIIWWIBBIIBBkk.............",
        "...kskBIIIIIBBIIIIkk.............",
        "...kskBIIIIIBBIIIIk.........kkkk.",
        "...kkkkkkkkkkkkkkkkkkkkk...kWWWWk",
        "..kLLLLLLLLLLLLLLLLLLLLk...kIIWWk",
        "..kBBkkkkkBBBBBBBBBDBYYk..kBIIWWk",
        "..kBkkgggkkBBBBkkkBBBYOk..kBIIWWk",
        "..kBkgCCCgkBBBkkggkkBBBkKkkBIIWWk",
        "..kBkgCkgCkBBBkggCgkkBkkkkkBIIWWk",
        "..kBkgCCCgkBBBkggggkkBBk..kBIIWWk",
        "....kkgggkk....kgggk......kBIIWWk",
        ".....kkkkk......kkk.......kkkkkk.",
    ],
    new Dictionary<char, Color>
    {
        ['k'] = Color.FromRgb(0x0B, 0x13, 0x24),
        ['K'] = Color.FromRgb(0x33, 0x41, 0x55),
        ['Y'] = Color.FromRgb(0xFE, 0xF0, 0x8A),
        ['O'] = Color.FromRgb(0xB4, 0x53, 0x09),
        ['o'] = Color.FromRgb(0x78, 0x35, 0x0F),
        ['W'] = Color.FromRgb(0xFF, 0xFF, 0xFF),
        ['d'] = Color.FromRgb(0xDB, 0xEA, 0xFE),
        ['I'] = Color.FromRgb(0x93, 0xC5, 0xFD),
        ['L'] = Color.FromRgb(0x60, 0xA5, 0xFA),
        ['B'] = Color.FromRgb(0x25, 0x63, 0xEB),
        ['D'] = Color.FromRgb(0x1E, 0x3A, 0x8A),
        ['g'] = Color.FromRgb(0x47, 0x55, 0x69),
        ['s'] = Color.FromRgb(0x64, 0x74, 0x8B),
        ['C'] = Color.FromRgb(0xCB, 0xD5, 0xE1),
    });

    internal static readonly BitmapSource MittenSprite = BuildPixelSprite(
    [
        "....kkkkk..",
        "...kLLLLLk.",
        "..kLLBBBBBk",
        "..kLLBBBBBk",
        "..kBBBWBBBk",
        "kkkBBWWWBBk",
        "kLLkBBWBBBk",
        "kLLkBBBBBBk",
        "kkkBBBBBBBk",
        "..kBBBBBBBk",
        "...kILILIk.",
        "...kILILIk.",
        "...kILILIk.",
        "...kkkkkkk.",
    ],
    new Dictionary<char, Color>
    {
        ['k'] = Color.FromRgb(0x0B, 0x13, 0x24),
        ['L'] = Color.FromRgb(0x60, 0xA5, 0xFA),
        ['B'] = Color.FromRgb(0x25, 0x63, 0xEB),
        ['I'] = Color.FromRgb(0xBA, 0xE6, 0xFD),
        ['W'] = Color.FromRgb(0xFF, 0xFF, 0xFF),
    });

    internal static readonly BitmapSource ShovelSprite = BuildPixelSprite(
    [
        "..........kkkk.",
        ".........kBIIBk",
        ".........kBBBBk",
        ".........kkkkkk",
        ".........kOk...",
        "........kOok...",
        "........kOk....",
        ".......kOok....",
        ".......kOk.....",
        "...kkkkkkkk....",
        "..kIIWWIIIBk...",
        "..kIIWIBIIBk...",
        "..kIIIBIIIBk...",
        "..kIIIBIIIBk...",
        "..kLLLBLLLBk...",
        ".kLLLLLLLLk....",
        ".kkkkkkkkk.....",
    ],
    new Dictionary<char, Color>
    {
        ['k'] = Color.FromRgb(0x0B, 0x13, 0x24),
        ['O'] = Color.FromRgb(0xF5, 0x9E, 0x0B),
        ['o'] = Color.FromRgb(0xD9, 0x77, 0x06),
        ['W'] = Color.FromRgb(0xE0, 0xF2, 0xFE),
        ['I'] = Color.FromRgb(0x93, 0xC5, 0xFD),
        ['L'] = Color.FromRgb(0x60, 0xA5, 0xFA),
        ['B'] = Color.FromRgb(0x25, 0x63, 0xEB),
    });

    private static BitmapSource BuildPixelSprite(string[] rows, Dictionary<char, Color> palette)
    {
        int height = rows.Length;
        int width = rows[0].Length;
        byte[] pixels = new byte[width * height * 4];
        for (int y = 0; y < height; y++)
        {
            string row = rows[y];
            for (int x = 0; x < Math.Min(width, row.Length); x++)
            {
                if (!palette.TryGetValue(row[x], out var c)) continue;
                int idx = ((y * width) + x) * 4;
                pixels[idx + 0] = c.B;
                pixels[idx + 1] = c.G;
                pixels[idx + 2] = c.R;
                pixels[idx + 3] = c.A;
            }
        }
        var bmp = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4);
        bmp.Freeze();
        return bmp;
    }

    internal static T Freeze<T>(T freezable) where T : Freezable
    {
        if (freezable.CanFreeze) freezable.Freeze();
        return freezable;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
