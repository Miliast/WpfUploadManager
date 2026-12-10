using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Conduit;

/// <summary>
/// The "Test data" card: Gen Y as a text note, Gen X as one framed Import | Export control.
/// The look is in TestDataRow.xaml; this file holds the two click events and the motion:
/// <list type="bullet">
/// <item>the grey hover field – it fades in at full size under the half the pointer enters and glides to the other
/// half with its two edges animated separately (the leading edge leaves first, the other catches up);</item>
/// <item>the arrows that answer – the arrow of that half nods once, the matching arrow in the tile nods with it,
/// the tile's other arrow steps back;</item>
/// <item>the aurora – one slow breath of colour over the frame after a click (opacity only).</item>
/// </list>
/// With Windows animations turned off, the field simply appears and nothing else moves.
/// </summary>
internal sealed partial class TestDataRow : UserControl
{
    // ── Tuning ─────────────────────────────────────────────────────────────
    private const double FieldInset = 3;      // gap between the hover field and the edges of its half
    private const double FieldInMs = 170;     // hover field: fade in …
    private const double FieldOutMs = 260;    // … and out
    private const double LeadMs = 210;        // glide: the edge facing the new half
    private const double TrailMs = 380;       // glide: the edge that catches up – the gap between the two is the stretch
    private const double NodMs = 560;         // one nod of an arrow, there and back
    private const double NodDepth = 1.6;      // how far the arrow in a button travels (in its 14 px box)
    private const double TileNodDepth = 2.0;  // the same for the arrow in the tile (18 px box)
    private const double StepBackTo = 0.3;    // opacity of the tile arrow that is not meant
    private const double StepBackMs = 220;
    private const double AuroraInMs = 380;    // aurora after a click: rise …
    private const double AuroraOutMs = 900;   // … and fall
    private const double AuroraDrift = 0.2;   // how far its colours drift (fraction of the frame's width)

    private enum Side { None, Import, Export }

    // How far each edge of the hover field has travelled from the Import half (0) to the Export half (1).
    // The pixel position is worked out from the live layout in PlaceField.
    private static readonly DependencyProperty LeftTravelProperty = DependencyProperty.Register(
        "LeftTravel", typeof(double), typeof(TestDataRow), new PropertyMetadata(0d, (d, _) => ((TestDataRow)d).PlaceField()));

    private static readonly DependencyProperty RightTravelProperty = DependencyProperty.Register(
        "RightTravel", typeof(double), typeof(TestDataRow), new PropertyMetadata(0d, (d, _) => ((TestDataRow)d).PlaceField()));

    private static readonly IEasingFunction Soft = Frozen(new SineEase { EasingMode = EasingMode.EaseInOut });
    private static readonly IEasingFunction Glide = Frozen(new CubicEase { EasingMode = EasingMode.EaseInOut });

    private Side _hover;

    public TestDataRow()
    {
        InitializeComponent();
        Loaded += (_, _) => PlaceField();
        IsVisibleChanged += (_, _) => SetHover(Side.None); // hidden while hovered (the run starts): don't keep the field
    }

    /// <summary>The Import half was clicked: get the test data from Gen X.</summary>
    public event EventHandler? ImportClick;

    /// <summary>The Export half was clicked: send the test data to Gen X.</summary>
    public event EventHandler? ExportClick;

    private static bool Animated => SystemParameters.ClientAreaAnimation;

    // ── Clicks ─────────────────────────────────────────────────────────────

    private void OnImportClick(object sender, RoutedEventArgs e)
    {
        Acknowledge(Side.Import);
        ImportClick?.Invoke(this, EventArgs.Empty);
    }

    private void OnExportClick(object sender, RoutedEventArgs e)
    {
        Acknowledge(Side.Export);
        ExportClick?.Invoke(this, EventArgs.Empty);
    }

    private void Acknowledge(Side side)
    {
        Nod(side);
        PlayAurora(side);
    }

    // ── Hover: which half is the pointer over? ─────────────────────────────

    // Tracked on the Grid around both halves (by position), so the 1 px seam belongs to a half as well.
    private void OnHalvesMouseMove(object sender, MouseEventArgs e) =>
        SetHover(e.GetPosition(Halves).X < Halves.ActualWidth / 2 ? Side.Import : Side.Export);

    private void OnHalvesMouseLeave(object sender, MouseEventArgs e) => SetHover(Side.None);

    private void SetHover(Side side)
    {
        if (side == _hover)
            return;

        _hover = side;
        MoveField(side);
        StepBack(TileDown, side == Side.Export);
        StepBack(TileUp, side == Side.Import);
        Nod(side);
    }

    // ── Motion 1: the hover field ──────────────────────────────────────────

    private void MoveField(Side side)
    {
        if (side == Side.None)
        {
            Fade(Field, 0, FieldOutMs);
            Fade(Seam, 1, FieldOutMs);
            return;
        }

        double target = side == Side.Export ? 1 : 0;

        // Still on screen (also while it fades out): glide over. Otherwise it appears in place, at full size.
        if (Animated && Field.Opacity > 0.05)
        {
            var movingRight = side == Side.Export;
            BeginAnimation(LeftTravelProperty, Travel(target, movingRight ? TrailMs : LeadMs));
            BeginAnimation(RightTravelProperty, Travel(target, movingRight ? LeadMs : TrailMs));
        }
        else
        {
            BeginAnimation(LeftTravelProperty, null);
            BeginAnimation(RightTravelProperty, null);
            SetValue(LeftTravelProperty, target);
            SetValue(RightTravelProperty, target);
            PlaceField();
        }

        Fade(Field, 1, FieldInMs);
        Fade(Seam, 0, FieldInMs);
    }

    // Starts from wherever the edge is right now, so turning around mid-flight stays smooth.
    private static DoubleAnimation Travel(double to, double ms) => new()
    {
        To = to,
        Duration = TimeSpan.FromMilliseconds(ms),
        EasingFunction = Glide,
    };

    private void PlaceField()
    {
        if (!IsLoaded)
            return;

        var importLeft = ImportButton.TranslatePoint(new Point(0, 0), FieldLayer).X + FieldInset;
        var exportLeft = ExportButton.TranslatePoint(new Point(0, 0), FieldLayer).X + FieldInset;
        var importRight = importLeft + ImportButton.ActualWidth - 2 * FieldInset;
        var exportRight = exportLeft + ExportButton.ActualWidth - 2 * FieldInset;

        var left = importLeft + (exportLeft - importLeft) * (double)GetValue(LeftTravelProperty);
        var right = importRight + (exportRight - importRight) * (double)GetValue(RightTravelProperty);

        Canvas.SetLeft(Field, left);
        Field.Width = Math.Max(0, right - left);
    }

    // ── Motion 2: the arrows answer ────────────────────────────────────────

    // The arrow of this half dips (Import) or lifts (Export) once and comes back; the tile's arrow does the same.
    private void Nod(Side side)
    {
        if (side == Side.None || !Animated)
            return;

        if (side == Side.Import)
        {
            Nod(ImportArrowShift, NodDepth);
            Nod(TileDownShift, TileNodDepth);
        }
        else
        {
            Nod(ExportArrowShift, -NodDepth);
            Nod(TileUpShift, -TileNodDepth);
        }
    }

    private static void Nod(TranslateTransform shift, double depth)
    {
        var nod = new DoubleAnimationUsingKeyFrames
        {
            Duration = TimeSpan.FromMilliseconds(NodMs),
            FillBehavior = FillBehavior.Stop, // ends on 0, which is also the resting value
        };
        nod.KeyFrames.Add(new EasingDoubleKeyFrame(depth, KeyTime.FromPercent(0.42), Soft));
        nod.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromPercent(1), Soft));
        shift.BeginAnimation(TranslateTransform.YProperty, nod);
    }

    // The tile arrow that is not meant fades to 30 %; with no half hovered both are back at full strength.
    private static void StepBack(UIElement arrow, bool back) => Fade(arrow, back ? StepBackTo : 1, StepBackMs);

    // ── Motion 3: the aurora after a click ─────────────────────────────────

    // Line and wash cover the whole frame from their first frame; only their opacity rises and falls.
    // The colours drift towards the tile for Import (data comes in) and away from it for Export.
    private void PlayAurora(Side side)
    {
        if (!Animated)
            return;

        var total = TimeSpan.FromMilliseconds(AuroraInMs + AuroraOutMs);

        var breathe = new DoubleAnimationUsingKeyFrames { Duration = total };
        breathe.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(AuroraInMs)), Soft));
        breathe.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(total), Soft));
        AuroraLine.BeginAnimation(OpacityProperty, breathe);
        Wash.BeginAnimation(OpacityProperty, breathe);

        var direction = side == Side.Export ? 1 : -1;
        var drift = new DoubleAnimation
        {
            From = -direction * AuroraDrift,
            To = direction * AuroraDrift,
            Duration = total,
            EasingFunction = Soft,
        };
        LineShift.BeginAnimation(TranslateTransform.XProperty, drift);
        WashShift.BeginAnimation(TranslateTransform.XProperty, drift);
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    private static void Fade(UIElement element, double to, double ms)
    {
        if (!Animated)
        {
            element.BeginAnimation(OpacityProperty, null);
            element.Opacity = to;
            return;
        }

        element.BeginAnimation(OpacityProperty, new DoubleAnimation
        {
            To = to,
            Duration = TimeSpan.FromMilliseconds(ms),
            EasingFunction = Soft,
        });
    }

    private static T Frozen<T>(T freezable) where T : Freezable
    {
        freezable.Freeze();
        return freezable;
    }
}
