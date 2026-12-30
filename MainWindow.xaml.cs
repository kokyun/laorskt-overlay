using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace LaorsktOverlay;

public partial class MainWindow : Window
{
    private const int WmHotkey = 0x0312;
    private const int HotkeyScanId = 9001;
    private const int HotkeyPickId = 9002;
    private const int HotkeyHideId = 9003;

    private const uint VkF8 = 0x77;
    private const uint VkF9 = 0x78;
    private const uint VkEscape = 0x1B;

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private readonly OverlayConfig _cfg;
    private readonly OverlayWindow _overlay;
    private HwndSource? _hwndSource;
    private bool _isScanning;

    public MainWindow()
    {
        InitializeComponent();
        _cfg = ConfigStore.Load();
        _overlay = new OverlayWindow();

        ModeAcc.IsChecked = _cfg.Mode != "relic";
        ModeRelic.IsChecked = _cfg.Mode == "relic";
        UpdateLabels();

        Loaded += async (_, _) => await RefreshLivePricesAsync();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new WindowInteropHelper(this).Handle;
        _hwndSource = HwndSource.FromHwnd(hwnd);
        _hwndSource?.AddHook(WndProc);

        RegisterHotKey(hwnd, HotkeyScanId, 0, VkF8);
        RegisterHotKey(hwnd, HotkeyPickId, 0, VkF9);
        RegisterHotKey(hwnd, HotkeyHideId, 0, VkEscape);
    }

    protected override void OnClosed(EventArgs e)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        UnregisterHotKey(hwnd, HotkeyScanId);
        UnregisterHotKey(hwnd, HotkeyPickId);
        UnregisterHotKey(hwnd, HotkeyHideId);
        _hwndSource?.RemoveHook(WndProc);
        _overlay.Close();
        base.OnClosed(e);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey)
        {
            int id = wParam.ToInt32();
            if (id == HotkeyScanId)
            {
                _ = ScanOnceAsync();
                handled = true;
            }
            else if (id == HotkeyPickId)
            {
                PickRegion();
                handled = true;
            }
            else if (id == HotkeyHideId)
            {
                _overlay.Hide();
                handled = true;
            }
        }
        return IntPtr.Zero;
    }

    private void UpdateLabels()
    {
        RegionText.Text = _cfg.HasRegion
            ? $"영역: ({_cfg.RegionX}, {_cfg.RegionY}) · {_cfg.RegionWidth}×{_cfg.RegionHeight}px"
            : "영역: 미지정 (먼저 F9로 6칸 지정)";
        PriceText.Text = $"마력핵 시세: 장신구 {_cfg.AccessoryCorePrice:N0}G / 보구 {_cfg.RelicCorePrice:N0}G";
    }

    private async Task RefreshLivePricesAsync()
    {
        var (ok, acc, rel) = await LivePriceService.FetchCorePricesAsync();
        if (!ok) return;
        if (acc > 0) _cfg.AccessoryCorePrice = acc;
        if (rel > 0) _cfg.RelicCorePrice = rel;
        ConfigStore.Save(_cfg);
        UpdateLabels();
    }

    private void OnModeChanged(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        _cfg.Mode = ModeRelic.IsChecked == true ? "relic" : "accessory";
        ConfigStore.Save(_cfg);
    }

    private void OnPickRegionClick(object sender, RoutedEventArgs e) => PickRegion();

    private void OnScanClick(object sender, RoutedEventArgs e) => _ = ScanOnceAsync();

    private void PickRegion()
    {
        _overlay.Hide();
        var picker = new RegionPickerWindow();
        if (picker.ShowDialog() == true)
        {
            var r = picker.SelectedRegion;
            _cfg.RegionX = r.X;
            _cfg.RegionY = r.Y;
            _cfg.RegionWidth = r.Width;
            _cfg.RegionHeight = r.Height;
            ConfigStore.Save(_cfg);
            UpdateLabels();
            StatusText.Text = "영역 저장 완료! 이제 F8을 누르면 즉시 판독합니다.";
        }
    }

    private async Task ScanOnceAsync()
    {
        if (_isScanning) return;
        if (!_cfg.HasRegion)
        {
            StatusText.Text = "먼저 F9로 마력주입 6칸 영역을 지정해주세요.";
            return;
        }

        _isScanning = true;
        try
        {
            StatusText.Text = "캡처 및 판독 중...";
            using var bmp = ScreenCaptureService.CaptureRegion(_cfg.RegionX, _cfg.RegionY, _cfg.RegionWidth, _cfg.RegionHeight);
            var analysis = await OcrAnalyzer.AnalyzeSixCellsWithGuardAsync(bmp);
            if (!analysis.IsValidMagicUi)
            {
                _overlay.Hide();
                StatusText.Text = $"마력주입 화면이 아닙니다 · 표시 차단됨 (옵션 {analysis.MatchedOptions}/3, 등급 {analysis.MatchedGrades}/3)";
                return;
            }

            var slots = analysis.Slots;
            double corePrice = _cfg.Mode == "relic" ? _cfg.RelicCorePrice : _cfg.AccessoryCorePrice;
            var eval = MagicEvaluator.Evaluate(slots, corePrice);

            _overlay.ShowResult(slots, eval, _cfg.RegionX, _cfg.RegionY, _cfg.AutoHideSeconds);
            var top = eval.RerollTargets.FirstOrDefault();
            StatusText.Text = top != null
                ? $"[{eval.Tier}] {eval.VerdictLabel} · 가치 {MagicEvaluator.FormatGold(eval.ExpectedValueGold)} · 1순위: {top.Label} ({top.RecPct}%)"
                : $"[{eval.Tier}] {eval.VerdictLabel} · 가치 {MagicEvaluator.FormatGold(eval.ExpectedValueGold)}";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"판독 오류: {ex.Message}";
        }
        finally
        {
            _isScanning = false;
        }
    }
}
