using System.Windows;
using System.Windows.Media;

namespace Conduit;

/// <summary>
/// Separate partial file for all Winter Mode visual upgrades (since the Snowplow Buggy upgrade):
///   1. Municipal-orange vector Snowplow Dump Truck + spinning 6-spoke wheels + red flashing beacon halo
///   2. Upgraded 1:1 VW Golf 2 Cinema assets (Santa-hat driver, roof-strapped Team Sunflower tree with red warning flag,
///      amber hazard &amp; red brake glow halos, high-beam cone, distant horizon cameo silhouette &amp; GTI/White paint variants)
///   3. Passive snow-brush crumb strokes, snow tire tracks &amp; axe hit-stop impact spark brushes
/// All resources are pre-built once and frozen (zero per-frame GPU/heap allocations).
/// </summary>
internal static partial class WinterTheme
{
    // ── Upgrade 1: Municipal Orange Snowplow Truck (Vector DrawingGroup, facing left in local 0..220 x 0..108) ──

    internal static readonly RadialGradientBrush RedBeaconHalo = Freeze(new RadialGradientBrush(
        new GradientStopCollection
        {
            new(Color.FromArgb(0xEC, 0xFF, 0x5E, 0x3A), 0.0),
            new(Color.FromArgb(0x66, 0xFF, 0x3B, 0x30), 0.45),
            new(Color.FromArgb(0x00, 0xFF, 0x3B, 0x30), 1.0),
        }));

    internal static readonly Pen RedBeaconRayPen = Freeze(new Pen(
        Freeze(new SolidColorBrush(Color.FromArgb(0xD8, 0xFF, 0x7B, 0x54))), 1.6)
    {
        StartLineCap = PenLineCap.Round,
        EndLineCap = PenLineCap.Round,
    });

    internal static readonly DrawingGroup OrangeSnowplowBodyDrawing = BuildOrangeSnowplowBodyDrawing();
    internal static readonly DrawingGroup OrangeSnowplowWheelDrawing = BuildOrangeSnowplowWheelDrawing();

    // ── Upgrade 2: VW Golf 2 Cinema & Tree-Chop Assets ──

    internal static readonly RadialGradientBrush GolfHazardHalo = Freeze(new RadialGradientBrush(
        new GradientStopCollection
        {
            new(Color.FromArgb(0xF5, 0xFD, 0xE0, 0x47), 0.0),
            new(Color.FromArgb(0x88, 0xF9, 0x73, 0x16), 0.44),
            new(Color.FromArgb(0x00, 0xF9, 0x73, 0x16), 1.0),
        }));

    internal static readonly RadialGradientBrush GolfBrakeHalo = Freeze(new RadialGradientBrush(
        new GradientStopCollection
        {
            new(Color.FromArgb(0xF2, 0xFF, 0x6B, 0x6B), 0.0),
            new(Color.FromArgb(0x78, 0xEF, 0x44, 0x44), 0.48),
            new(Color.FromArgb(0x00, 0xEF, 0x44, 0x44), 1.0),
        }));

    internal static readonly LinearGradientBrush GolfHighBeamBrush = Freeze(new LinearGradientBrush(
        new GradientStopCollection
        {
            new(Color.FromArgb(0xEE, 0xFF, 0xFF, 0xFF), 0.0),
            new(Color.FromArgb(0x78, 0xFE, 0xF0, 0x8A), 0.46),
            new(Color.FromArgb(0x00, 0xFE, 0xF0, 0x8A), 1.0),
        },
        new Point(0, 0.5), new Point(1, 0.5)));

    internal static readonly LinearGradientBrush GolfHorizonBeamBrush = Freeze(new LinearGradientBrush(
        new GradientStopCollection
        {
            new(Color.FromArgb(0xB0, 0xFE, 0xF0, 0x8A), 0.0),
            new(Color.FromArgb(0x00, 0xFE, 0xF0, 0x8A), 1.0),
        },
        new Point(1, 0.5), new Point(0, 0.5)));

    internal static readonly SolidColorBrush HazardLensBright = Freeze(new SolidColorBrush(Color.FromRgb(0xFD, 0xE0, 0x47)));
    internal static readonly SolidColorBrush BrakeLensBright = Freeze(new SolidColorBrush(Color.FromRgb(0xFF, 0x3B, 0x3B)));
    internal static readonly SolidColorBrush WarningFlagRed = Freeze(new SolidColorBrush(Color.FromRgb(0xEF, 0x44, 0x44)));
    internal static readonly SolidColorBrush TireTrackBrush = Freeze(new SolidColorBrush(Color.FromArgb(0x88, 0xA8, 0xC2, 0xE0)));
    internal static readonly SolidColorBrush SnowCrumbFill = Freeze(new SolidColorBrush(Color.FromRgb(0xE8, 0xF3, 0xFF)));
    internal static readonly Pen SnowCrumbEdgePen = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromArgb(0xA8, 0x93, 0xC5, 0xFD))), 0.85));
    internal static readonly Pen ImpactSparkPen = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromRgb(0xFF, 0xFB, 0xEB))), 2.0)
    {
        StartLineCap = PenLineCap.Round,
        EndLineCap = PenLineCap.Round,
    });
    internal static readonly Pen StrapBorderPen = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromRgb(0x92, 0x40, 0x0E))), 0.65));

    // Additional paint variants for 2nd+ chops (1st chop is always iconic Tornado Red!)
    internal static readonly DrawingGroup Golf2BlackGtiBodyDrawing = BuildGolf2VariantBodyDrawing(
        bodyFill: Color.FromRgb(0x1E, 0x22, 0x2A),
        roofHighlight: Color.FromRgb(0x47, 0x55, 0x69),
        isGtiTrim: true);

    internal static readonly DrawingGroup Golf2WhiteBodyDrawing = BuildGolf2VariantBodyDrawing(
        bodyFill: Color.FromRgb(0xF1, 0xF5, 0xF9),
        roofHighlight: Color.FromRgb(0xFF, 0xFF, 0xFF),
        isGtiTrim: false);

    internal static readonly DrawingGroup Golf2DriverInCabDrawing = BuildGolf2DriverInCabDrawing();
    internal static readonly DrawingGroup Golf2DriverStandingDrawing = BuildGolf2DriverStandingDrawing();
    internal static readonly DrawingGroup Golf2RoofTreeDrawing = BuildGolf2RoofTreeDrawing();
    internal static readonly DrawingGroup Golf2HorizonDrawing = BuildGolf2HorizonDrawing();

    // ── Builders ──

    private static DrawingGroup BuildOrangeSnowplowBodyDrawing()
    {
        // Local coordinates matching Artboard 20g (0..480 x 0..200, wheels at (160,167) & (398,167), tire bottom at y=196).
        // Drawn facing LEFT; WinterOverlay scales & flips via ScaleTransform(-s, s) when driving RIGHT.
        var orangeBody = Freeze(new LinearGradientBrush(
            new GradientStopCollection
            {
                new(Color.FromRgb(0xFF, 0xA5, 0x18), 0.0),
                new(Color.FromRgb(0xFF, 0x8C, 0x06), 0.55),
                new(Color.FromRgb(0xEB, 0x73, 0x00), 1.0),
            },
            new Point(0, 0), new Point(0, 1)));

        var orangeShade = Freeze(new LinearGradientBrush(
            Color.FromRgb(0xEE, 0x74, 0x00), Color.FromRgb(0xCC, 0x58, 0x00), 90));

        var plowGrad = Freeze(new LinearGradientBrush(
            new GradientStopCollection
            {
                new(Color.FromRgb(0xFF, 0xA6, 0x1A), 0.0),
                new(Color.FromRgb(0xFF, 0x89, 0x04), 0.6),
                new(Color.FromRgb(0xDF, 0x67, 0x00), 1.0),
            },
            new Point(0, 0), new Point(1, 1)));

        var plowInner = Freeze(new SolidColorBrush(Color.FromRgb(0xDE, 0x62, 0x00)));
        var ribOrange = Freeze(new SolidColorBrush(Color.FromRgb(0xE6, 0x73, 0x00)));
        var chassis = Freeze(new SolidColorBrush(Color.FromRgb(0x19, 0x1F, 0x28)));
        var darkMetal = Freeze(new SolidColorBrush(Color.FromRgb(0x24, 0x2B, 0x36)));
        var archDark = Freeze(new SolidColorBrush(Color.FromRgb(0x2A, 0x32, 0x40)));
        var tankDark = Freeze(new SolidColorBrush(Color.FromRgb(0x32, 0x3B, 0x4A)));
        var glassDark = Freeze(new SolidColorBrush(Color.FromRgb(0x1E, 0x25, 0x30)));
        var glassSheen = Freeze(new SolidColorBrush(Color.FromArgb(0xB8, 0x34, 0x3F, 0x50)));
        var hazardDark = Freeze(new SolidColorBrush(Color.FromRgb(0x18, 0x1E, 0x27)));
        var markerYellow = Freeze(new SolidColorBrush(Color.FromRgb(0xF5, 0xCE, 0x3E)));
        var markerRed = Freeze(new SolidColorBrush(Color.FromRgb(0xEF, 0x3B, 0x3B)));
        var beaconRed = Freeze(new SolidColorBrush(Color.FromRgb(0xFF, 0x3B, 0x30)));
        var beaconCore = Freeze(new SolidColorBrush(Color.FromRgb(0xFF, 0xB0, 0x38)));

        var strutPen = Freeze(new Pen(darkMetal, 5.5) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
        var boltXPen = Freeze(new Pen(chassis, 1.8) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
        var hoodCreasePen = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromRgb(0xDF, 0x6C, 0x00))), 2.0) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
        var doorLinePen = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromRgb(0xE0, 0x6D, 0x00))), 1.6));
        var plowHighlightPen = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromArgb(0xA6, 0xFF, 0xC4, 0x5E))), 1.6) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });

        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            // Beacon pedestal + red dome on top of cab-protector canopy
            dc.DrawRoundedRectangle(darkMetal, null, new Rect(240, 45, 28, 6), 2, 2);
            dc.DrawGeometry(beaconRed, null, Parse("M 245,45 L 248.5,32 Q 254,30 259.5,32 L 263,45 Z"));
            dc.DrawGeometry(beaconCore, null, Parse("M 250,44 L 252,34.5 Q 254,33.8 256,34.5 L 258,44 Z"));

            // Dark rear support behind cab
            dc.DrawGeometry(archDark, null, Parse("M 266,116 L 282,116 Q 286,116 288,122 L 294,150 L 266,150 Z"));

            // Hydraulic A-frame plow mount + bumper block + pivot bolt
            dc.DrawGeometry(darkMetal, null, Parse("M 98,134 L 126,134 L 126,164 L 112,164 L 104,170 L 94,170 L 94,140 Z"));
            dc.DrawLine(strutPen, new Point(106, 112), new Point(90, 146));
            dc.DrawLine(strutPen, new Point(106, 112), new Point(122, 142));
            dc.DrawEllipse(chassis, null, new Point(106, 112), 9, 9);
            dc.DrawEllipse(orangeBody, null, new Point(106, 112), 5.2, 5.2);
            dc.DrawLine(boltXPen, new Point(103.8, 109.8), new Point(108.2, 114.2));
            dc.DrawLine(boltXPen, new Point(108.2, 109.8), new Point(103.8, 114.2));

            // Curved Municipal Orange Plow Blade + Seamless Steel Scraper Shoe
            dc.DrawGeometry(chassis, null, Parse("M 42,195 L 58,182 L 74,185 L 52,195 Z"));
            dc.DrawGeometry(plowGrad, null, Parse("M 62,102 L 82,102 Q 103,128 98,156 Q 93,177 73,188 L 56,186 Q 78,168 78,144 Q 78,122 62,102 Z"));
            dc.DrawGeometry(plowInner, null, Parse("M 62,102 L 72,102 Q 86,122 86,144 Q 86,166 66,186 L 56,186 Q 76,168 76,144 Q 76,122 62,102 Z"));
            dc.DrawGeometry(null, plowHighlightPen, Parse("M 77,105 Q 92,125 91,149"));

            // Dark Lower Chassis, Rear Mudflap & Utility Markers
            dc.DrawGeometry(chassis, null, Parse("M 122,150 L 442,150 L 432,168 L 364,168 L 350,176 L 196,176 L 186,164 L 122,164 Z"));
            dc.DrawGeometry(chassis, null, Parse("M 452,120 L 458,124 L 454,148 L 438,176 L 444,188 L 434,188 L 426,166 L 436,146 Z"));
            dc.DrawEllipse(tankDark, null, new Point(212, 158), 6, 6);
            dc.DrawEllipse(tankDark, null, new Point(212, 171), 6, 6);
            dc.DrawRoundedRectangle(tankDark, null, new Rect(228, 154, 46, 24), 4.5, 4.5);
            dc.DrawRoundedRectangle(markerYellow, null, new Rect(285, 152, 11, 19), 3, 3);
            dc.DrawRoundedRectangle(markerRed, null, new Rect(301, 152, 11, 10), 2.5, 2.5);
            dc.DrawEllipse(PureWhite, null, new Point(315, 166), 4.5, 4.5);

            // Front Hood & Cab Body
            dc.DrawGeometry(orangeBody, null, Parse(
                "M 122,150 L 124,126 Q 125,118 134,115 L 186,104 Q 198,102 204,94 L 212,76 Q 216,70 226,70 " +
                "L 264,70 Q 272,70 272,78 L 272,146 Q 272,150 266,150 L 198,150 Q 192,124 160,124 Q 128,124 122,150 Z"));
            dc.DrawGeometry(null, hoodCreasePen, Parse("M 126,126 L 168,119 Q 184,116 196,105"));
            dc.DrawLine(doorLinePen, new Point(205, 104), new Point(205, 148));
            dc.DrawGeometry(hazardDark, null, Parse("M 196,103 L 210,76 Q 213,73 217,73 L 221,75 L 211,103 Z"));
            dc.DrawRoundedRectangle(glassDark, null, new Rect(222, 80, 36, 26), 4, 4);
            dc.DrawGeometry(glassSheen, null, Parse("M 229,80 L 240,80 L 258,98 L 258,105 L 252,105 L 229,82 Z"));
            dc.DrawGeometry(glassSheen, null, Parse("M 245,80 L 252,80 L 258,86 L 258,93 Z"));
            dc.DrawGeometry(hazardDark, null, Parse(
                "M 214,144 L 219,133 L 224,133 L 219,144 Z M 223,144 L 228,133 L 233,133 L 228,144 Z " +
                "M 232,144 L 237,133 L 242,133 L 237,144 Z M 241,144 L 246,133 L 251,133 L 246,144 Z " +
                "M 250,144 L 255,133 L 260,133 L 255,144 Z M 259,144 L 264,133 L 266,133 L 266,144 Z"));

            // Dump Bed + Sweeping Cab-Protector Canopy
            dc.DrawGeometry(orangeBody, null, Parse(
                "M 230,50 L 298,50 Q 306,50 309,58 L 319,88 L 468,88 Q 473,88 472,95 L 452,146 Q 450,150 444,150 " +
                "L 435,150 Q 428,124 398,124 Q 368,124 360,150 L 300,150 Q 294,150 293,143 L 281,78 Q 277,65 262,62 L 230,58 Z"));
            dc.DrawGeometry(orangeShade, null, Parse(
                "M 230,58 L 262,62 Q 277,65 281,78 L 293,143 Q 294,150 300,150 L 309,150 L 295,76 Q 291,59 272,56 L 230,53 Z"));
            dc.DrawRoundedRectangle(ribOrange, null, new Rect(322, 96, 134, 11), 3.5, 3.5);
            dc.DrawRoundedRectangle(ribOrange, null, new Rect(322, 112, 68, 11), 3.5, 3.5);
            dc.DrawGeometry(hazardDark, null, Parse(
                "M 312,144 L 317,133 L 322,133 L 317,144 Z M 321,144 L 326,133 L 331,133 L 326,144 Z " +
                "M 330,144 L 335,133 L 340,133 L 335,144 Z M 339,144 L 344,133 L 349,133 L 344,144 Z " +
                "M 348,144 L 353,133 L 358,133 L 353,144 Z M 357,144 L 362,133 L 364,133 L 364,144 Z"));
            dc.DrawEllipse(PureWhite, null, new Point(448, 121), 3.6, 3.6);

            // Wheel Arch Flares (Front & Rear)
            dc.DrawGeometry(archDark, null, Parse("M 119,160 A 41,41 0 0 1 201,160 L 193,160 A 33,33 0 0 0 127,160 Z"));
            dc.DrawGeometry(archDark, null, Parse("M 357,160 A 41,41 0 0 1 439,160 L 431,160 A 33,33 0 0 0 365,160 Z"));
        }
        group.Freeze();
        return group;
    }

    private static DrawingGroup BuildOrangeSnowplowWheelDrawing()
    {
        var tire = Freeze(new SolidColorBrush(Color.FromRgb(0x20, 0x26, 0x30)));
        var treadPen = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromRgb(0x34, 0x3E, 0x4D))), 2.5)
        {
            DashStyle = new DashStyle([1.8, 1.7], 0),
        });
        var rimOuter = Freeze(new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)));
        var rimInner = Freeze(new SolidColorBrush(Color.FromRgb(0xCB, 0xD5, 0xE1)));
        var hubFill = Freeze(new SolidColorBrush(Color.FromRgb(0xF8, 0xFA, 0xFC)));
        var hubPen = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromRgb(0x94, 0xA3, 0xB8))), 1.0));

        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            dc.DrawEllipse(tire, null, new Point(0, 0), 29, 29);
            dc.DrawEllipse(null, treadPen, new Point(0, 0), 27, 27);
            dc.DrawEllipse(rimOuter, null, new Point(0, 0), 19, 19);
            dc.DrawEllipse(rimInner, null, new Point(0, 0), 17.5, 17.5);

            // 6 star-shaped heavy-duty cutouts
            dc.DrawGeometry(tire, null, Parse("M 0,-15 L 2.8,-6.5 L -2.8,-6.5 Z"));
            dc.DrawGeometry(tire, null, Parse("M 0,15 L 2.8,6.5 L -2.8,6.5 Z"));
            dc.DrawGeometry(tire, null, Parse("M 13,-7.5 L 7.2,-1 L 4.4,-5.8 Z"));
            dc.DrawGeometry(tire, null, Parse("M -13,7.5 L -7.2,1 L -4.4,5.8 Z"));
            dc.DrawGeometry(tire, null, Parse("M 13,7.5 L 4.4,5.8 L 7.2,1 Z"));
            dc.DrawGeometry(tire, null, Parse("M -13,-7.5 L -4.4,-5.8 L -7.2,-1 Z"));

            dc.DrawEllipse(hubFill, hubPen, new Point(0, 0), 6.5, 6.5);
            dc.DrawEllipse(rimInner, null, new Point(0, 0), 2.2, 2.2);
        }
        group.Freeze();
        return group;
    }

    private static DrawingGroup BuildGolf2VariantBodyDrawing(Color bodyFill, Color roofHighlight, bool isGtiTrim)
    {
        var outline = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromRgb(0x09, 0x09, 0x0B))), 1.35) { LineJoin = PenLineJoin.Round });
        var thinOutline = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromRgb(0x09, 0x09, 0x0B))), 0.95) { LineJoin = PenLineJoin.Round });
        var creasePen = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromArgb(0xB8, 0x09, 0x09, 0x0B))), 0.85));
        var mullionPen = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromRgb(0x09, 0x09, 0x0B))), 1.8));
        var roofSpecPen = Freeze(new Pen(Freeze(new SolidColorBrush(roofHighlight)), 1.0));
        var bumperLinePen = Freeze(new Pen(Freeze(new SolidColorBrush(isGtiTrim ? Color.FromRgb(0xEF, 0x44, 0x44) : Color.FromRgb(0x52, 0x52, 0x5B))), isGtiTrim ? 1.2 : 0.8));

        var bodyBrush = Freeze(new SolidColorBrush(bodyFill));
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
            dc.DrawGeometry(GolfHeadlightBeam, null, Parse("M 205,110 L 256,98 L 256,148 L 205,123 Z"));
            dc.DrawRoundedRectangle(darkMetal, null, new Rect(50, 79, 76, 2.4), 1, 1);
            dc.DrawRectangle(chassis, null, new Rect(19, 137, 12, 3.2));
            dc.DrawGeometry(chassis, null, Parse("M 36,138 L 194,138 L 188,142 L 42,141 Z"));
            dc.DrawGeometry(chassis, null, Parse("M 190,138 L 201,139 L 198,142 L 190,140 Z"));

            dc.DrawGeometry(bodyBrush, outline, Parse(
                "M 24,134 L 22,106 C 24,103 28,100 32,97 L 48,84 C 52,81.5 58,81 70,81 L 122,81 " +
                "C 130,81 134,82 138,85 L 157,101 C 174,103 192,105.5 204,109 L 206,122 L 206,132 " +
                "C 204,136 197,139 189,139 L 185,137 C 185,117 155,117 155,137 L 71,137 " +
                "C 71,117 41,117 41,137 L 30,137 Z"));

            dc.DrawGeometry(null, roofSpecPen, Parse("M 52,82.8 C 72,82.2 108,82.2 132,83.2"));

            dc.DrawGeometry(glass, thinOutline, Parse("M 135,84.5 L 156,101.2 L 149,101.8 L 132,87 Z"));
            dc.DrawGeometry(glass, outline, Parse(
                "M 46,102.5 C 44,102.5 43.5,100.5 45,98.5 L 55,86.5 C 57,84.8 60,84.5 64,84.5 " +
                "L 88,84.5 C 90,84.5 91,85.8 91,88 L 91,100.5 C 91,102 89.8,102.8 88,102.8 Z"));
            dc.DrawGeometry(glass, outline, Parse(
                "M 96,86.5 C 96,85 97.5,84.5 99.5,84.5 L 126,84.8 C 129,84.8 131.5,85.8 134,88 " +
                "L 147.5,100.5 C 149,101.8 148.2,103 146,103 L 98,102.8 C 96.6,102.8 96,101.8 96,100 Z"));
            dc.DrawLine(mullionPen, new Point(127, 84.8), new Point(127, 103));

            dc.DrawRoundedRectangle(darkMetal, thinOutline, new Rect(97, 106.5, 11, 2.8), 1.2, 1.2);
            dc.DrawRoundedRectangle(silver, null, new Rect(99, 107.3, 6.5, 1.2), 0.5, 0.5);
            dc.DrawLine(isGtiTrim ? bumperLinePen : creasePen, new Point(29, 112.5), new Point(203, 112.5));
            dc.DrawLine(creasePen, new Point(93.5, 103.5), new Point(94.5, 136.5));
            dc.DrawLine(creasePen, new Point(150, 103.5), new Point(152, 136.5));
            dc.DrawLine(creasePen, new Point(72, 130), new Point(154, 130));
            dc.DrawGeometry(null, creasePen, Parse("M 38,135 C 38,113 74,113 74,135"));
            dc.DrawGeometry(null, creasePen, Parse("M 152,135 C 152,113 188,113 188,135"));

            dc.DrawRectangle(tailOrange, thinOutline, new Rect(22, 104.5, 7.5, 6));
            dc.DrawRectangle(tailRed, thinOutline, new Rect(22, 110.5, 7.5, 5.5));
            dc.DrawGeometry(chassis, null, Parse("M 202,109.5 L 205.5,110 L 207,122 L 203.5,122 Z"));
            dc.DrawGeometry(PureWhite, null, Parse("M 203.5,111 L 206,111.5 L 206.5,118.5 L 204,118.5 Z"));

            dc.DrawGeometry(bumper, thinOutline, Parse("M 16,121.5 L 36,121.5 L 34,129.5 L 18,129.5 C 15.5,129.5 15,123 16,121.5 Z"));
            dc.DrawLine(bumperLinePen, new Point(17, 125.5), new Point(34, 125.5));
            dc.DrawGeometry(bumper, thinOutline, Parse("M 190,121.5 L 210,121.5 C 212,121.5 212.5,129.5 210,129.5 L 192,129.5 Z"));
            dc.DrawLine(bumperLinePen, new Point(192, 125.5), new Point(210, 125.5));
        }
        group.Freeze();
        return group;
    }

    private static DrawingGroup BuildGolf2DriverInCabDrawing()
    {
        // Subtle silhouette of the Santa-hat driver sitting at the steering wheel inside Golf 2's front window.
        var silhouette = Freeze(new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B)));
        var wheelPen = Freeze(new Pen(Coal, 1.7) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
        var brimPen = Freeze(new Pen(PureWhite, 1.6) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
        var mullionPen = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromRgb(0x09, 0x09, 0x0B))), 1.8));

        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            dc.DrawGeometry(silhouette, null, Parse("M 103,102.5 C 104,97 109,95.5 114,96 L 120,102.5 Z"));
            dc.DrawLine(wheelPen, new Point(126, 95.5), new Point(122, 102));
            dc.DrawEllipse(silhouette, null, new Point(111.5, 92.5), 3.4, 3.4);
            dc.DrawGeometry(WarningFlagRed, null, Parse("M 107.5,90.5 Q 110.5,84.5 115.5,89.8 Z"));
            dc.DrawLine(brimPen, new Point(107.2, 90.2), new Point(115.6, 90.2));
            dc.DrawEllipse(PureWhite, null, new Point(107, 86.5), 1.4, 1.4);
            // Redraw the iconic Dreiecksfenster bar cleanly on top of the interior!
            dc.DrawLine(mullionPen, new Point(127, 84.8), new Point(127, 103));
        }
        group.Freeze();
        return group;
    }

    private static DrawingGroup BuildGolf2DriverStandingDrawing()
    {
        // Compact charming Santa-hat driver silhouette (local origin at feet (0, 0), height ~30 px) for the "Hau-Ruck!" loading beat!
        var coat = Freeze(new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B)));
        var scarf = SunflowerGold;
        var legPen = Freeze(new Pen(Coal, 3.2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
        var armPen = Freeze(new Pen(coat, 2.8) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
        var brimPen = Freeze(new Pen(PureWhite, 2.0) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });

        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            dc.DrawLine(legPen, new Point(-3.2, -9), new Point(-4.2, -1));
            dc.DrawLine(legPen, new Point(3.2, -9), new Point(4.2, -1));
            dc.DrawRoundedRectangle(coat, null, new Rect(-6.5, -21, 13, 13.5), 4, 4);
            dc.DrawRoundedRectangle(scarf, null, new Rect(-5.5, -21.5, 11, 2.8), 1.2, 1.2);
            dc.DrawLine(armPen, new Point(-4, -18), new Point(-11, -13));
            dc.DrawLine(armPen, new Point(4, -18), new Point(11, -24));
            dc.DrawEllipse(coat, null, new Point(0, -25.5), 4.6, 4.6);
            dc.DrawGeometry(WarningFlagRed, null, Parse("M -5,-27.5 Q -1,-35.5 5.2,-28 Z"));
            dc.DrawLine(brimPen, new Point(-5.2, -28), new Point(5.2, -28));
            dc.DrawEllipse(PureWhite, null, new Point(-5.6, -32.2), 1.8, 1.8);
        }
        group.Freeze();
        return group;
    }

    private static DrawingGroup BuildGolf2RoofTreeDrawing()
    {
        // Horizontal Team Sunflower Christmas Tree aligned cleanly to Golf 2's roof rack (local Golf coords:
        // treetop overhanging left at x=18, trunk pointing forward/right at x=162, resting on y=79).
        var outline = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromRgb(0x09, 0x29, 0x20))), 0.95) { LineJoin = PenLineJoin.Round });
        var trunkPen = Freeze(new Pen(BarkDark, 0.9));
        var snowCapPen = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromArgb(0xE8, 0xF8, 0xFA, 0xFC))), 2.2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
        var sunflowerRim = Freeze(new Pen(SunflowerAmber, 0.7));

        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            // Trunk pointing forward (right)
            dc.DrawRoundedRectangle(SunflowerCore, trunkPen, new Rect(148, 65, 15, 8.5), 2, 2);
            // Lush horizontal pine layers
            dc.DrawGeometry(PineMidBrush, outline, Parse(
                "M 20,70 L 58,52 L 54,60 L 94,48 L 88,58 L 130,49 L 124,60 L 152,55 L 152,79 " +
                "L 122,79 L 128,82 L 88,80 L 93,84 L 54,80 L 58,83 Z"));
            dc.DrawGeometry(PineLightBrush, null, Parse(
                "M 26,69 L 62,56 L 59,62 L 98,53 L 94,61 L 134,54 L 130,63 L 150,60 L 150,76 L 126,76 L 94,77 L 58,76 Z"));
            dc.DrawGeometry(null, snowCapPen, Parse("M 38,63 Q 50,57 60,57 Q 76,53 94,52 Q 112,51 132,53 Q 142,54 148,57"));

            // Team Sunflower ornaments + warm glowing fairy dots
            (double x, double y, double r)[] blooms = [(66, 67, 4.2), (104, 65, 4.5), (136, 68, 3.8)];
            foreach (var (bx, by, br) in blooms)
            {
                dc.DrawEllipse(SunflowerGold, sunflowerRim, new Point(bx, by), br, br);
                dc.DrawEllipse(SunflowerCore, null, new Point(bx, by), br * 0.43, br * 0.43);
            }
            dc.DrawEllipse(BulbGoldCore, null, new Point(48, 70), 1.6, 1.6);
            dc.DrawEllipse(BulbGoldCore, null, new Point(84, 62), 1.6, 1.6);
            dc.DrawEllipse(BulbGoldCore, null, new Point(120, 62), 1.6, 1.6);
        }
        group.Freeze();
        return group;
    }

    private static DrawingGroup BuildGolf2HorizonDrawing()
    {
        // Tiny mirrored Golf 2 silhouette cruising right-to-left along the distant background snow ridge (~34 px wide).
        var darkBody = Freeze(new SolidColorBrush(Color.FromRgb(0x7F, 0x1D, 0x1D)));
        var miniTree = Freeze(new SolidColorBrush(Color.FromRgb(0x1B, 0x7A, 0x5D)));
        var wheel = Freeze(new SolidColorBrush(Color.FromRgb(0x09, 0x09, 0x0B)));
        var tailDot = BrakeLensBright;

        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            dc.DrawGeometry(GolfHorizonBeamBrush, null, Parse("M -2,5 L -34,-2 L -34,13 L -2,8 Z"));
            dc.DrawGeometry(miniTree, null, Parse("M 4,1 L 12,-5 L 18,-4 L 26,-6 L 31,0 L 4,1 Z"));
            dc.DrawEllipse(SunflowerGold, null, new Point(14, -2), 1.2, 1.2);
            dc.DrawGeometry(darkBody, null, Parse("M 0,9 L 1,5 L 9,3 L 14,0 L 26,0 L 31,4 L 32,9 Z"));
            dc.DrawEllipse(wheel, null, new Point(7, 9.5), 2.6, 2.6);
            dc.DrawEllipse(wheel, null, new Point(25, 9.5), 2.6, 2.6);
            dc.DrawEllipse(GolfBrakeHalo, null, new Point(32, 5.5), 8.5, 8.5);
            dc.DrawEllipse(tailDot, null, new Point(32, 5.5), 1.7, 1.7);
        }
        group.Freeze();
        return group;
    }
}
