using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace LaorsktOverlay;

public partial class OverlayWindow : Window
{
    private const int GwlExStyle = -20;
    private const int WsExTransparent = 0x00000020;
    private const int WsExLayered = 0x00080000;
    private const int WsExToolWindow = 0x00000080;
    private const int WsExNoActivate = 0x08000000;

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    private readonly DispatcherTimer _hideTimer = new();

    public OverlayWindow()
    {
        InitializeComponent();
        _hideTimer.Tick += (_, _) =>
        {
            _hideTimer.Stop();
            Hide();
        };
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        // 게임 조작을 전혀 방해하지 않는 마우스 클릭 통과(Click-Through) 윈도우 설정
        var hwnd = new WindowInteropHelper(this).Handle;
        int exStyle = GetWindowLong(hwnd, GwlExStyle);
        SetWindowLong(hwnd, GwlExStyle, exStyle | WsExLayered | WsExTransparent | WsExToolWindow | WsExNoActivate);
    }

    public void ShowResult(IReadOnlyList<SlotInput> slots, EvaluationResult eval, int anchorPxX, int anchorPxY, int autoHideSec)
    {
        TierText.Text = eval.Tier;
        TierBadge.Background = eval.Tier switch
        {
            "SSS" => BrushFromHex("#D97706"),
            "SS" => BrushFromHex("#9333EA"),
            "S" => BrushFromHex("#2563EB"),
            "A" => BrushFromHex("#059669"),
            "B" => BrushFromHex("#475569"),
            _ => BrushFromHex("#334155")
        };

        VerdictText.Text = eval.VerdictLabel;
        VerdictText.Foreground = eval.Verdict switch
        {
            "bis" => BrushFromHex("#FDE68A"),
            "reroll" => BrushFromHex("#86EFAC"),
            "maybe" => BrushFromHex("#FCD34D"),
            _ => BrushFromHex("#CBD5E1")
        };
        CardBorder.BorderBrush = eval.Verdict switch
        {
            "bis" => BrushFromHex("#F59E0B"),
            "reroll" => BrushFromHex("#22C55E"),
            "maybe" => BrushFromHex("#EAB308"),
            _ => BrushFromHex("#64748B")
        };
        ValueText.Text = MagicEvaluator.FormatGold(eval.ExpectedValueGold);

        var top = eval.RerollTargets.FirstOrDefault();
        if (top != null)
        {
            RerollBox.Visibility = Visibility.Visible;
            RerollTopText.Text = $"1순위 리롤: {top.Label} ({top.Current}) · {top.RecPct}%";
        }
        else
        {
            RerollBox.Visibility = Visibility.Collapsed;
        }

        var rows = new List<object>();
        for (int i = 0; i < slots.Count; i++)
        {
            var o = MagicEvaluator.Options.FirstOrDefault(x => x.Key == slots[i].OptKey) ?? MagicEvaluator.Options[^1];
            var g = MagicEvaluator.Grades.FirstOrDefault(x => x.Key == slots[i].GrdKey) ?? MagicEvaluator.Grades[^1];
            var rec = eval.RerollTargets.FirstOrDefault(r => r.RowIndex == i);
            rows.Add(new
            {
                RowLabel = $"{i + 1}줄",
                OptLabel = o.Label,
                OptBrush = TierColorBrush(o.Tier),
                GrdLabel = g.Label,
                GrdBrush = TierColorBrush(g.Tier),
                RecText = rec != null ? $"↻ {rec.RecPct}%" : ""
            });
        }
        LinesList.ItemsSource = rows;

        // DPI 반영하여 캡처 영역 상단 근처에 배치
        var src = PresentationSource.FromVisual(this);
        double dpiX = src?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
        double dpiY = src?.CompositionTarget?.TransformToDevice.M22 ?? 1.0;
        Left = Math.Max(12, anchorPxX / dpiX);
        Top = Math.Max(12, anchorPxY / dpiY - 178);

        Show();
        _hideTimer.Stop();
        if (autoHideSec > 0)
        {
            _hideTimer.Interval = TimeSpan.FromSeconds(autoHideSec);
            _hideTimer.Start();
        }
    }

    private static SolidColorBrush TierColorBrush(int tier) => tier switch
    {
        1 => BrushFromHex("#FFBE66"),
        2 => BrushFromHex("#DFA0F5"),
        3 => BrushFromHex("#72CCF2"),
        4 => BrushFromHex("#A9E67A"),
        _ => BrushFromHex("#DCE3EC")
    };

    private static SolidColorBrush BrushFromHex(string hex)
        => new((Color)ColorConverter.ConvertFromString(hex));
}
