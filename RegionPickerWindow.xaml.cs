using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DrawingRect = System.Drawing.Rectangle;

namespace LaorsktOverlay;

public partial class RegionPickerWindow : Window
{
    private Point? _startPoint;
    public DrawingRect SelectedRegion { get; private set; }

    public RegionPickerWindow()
    {
        InitializeComponent();
        Left = SystemParameters.VirtualScreenLeft;
        Top = SystemParameters.VirtualScreenTop;
        Width = SystemParameters.VirtualScreenWidth;
        Height = SystemParameters.VirtualScreenHeight;
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            DialogResult = false;
            Close();
        }
    }

    private void OnMouseDown(object sender, MouseButtonEventArgs e)
    {
        _startPoint = e.GetPosition(OverlayCanvas);
        Canvas.SetLeft(SelectionRect, _startPoint.Value.X);
        Canvas.SetTop(SelectionRect, _startPoint.Value.Y);
        SelectionRect.Width = 0;
        SelectionRect.Height = 0;
        SelectionRect.Visibility = Visibility.Visible;
        OverlayCanvas.CaptureMouse();
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (_startPoint == null) return;
        var cur = e.GetPosition(OverlayCanvas);
        double x = Math.Min(_startPoint.Value.X, cur.X);
        double y = Math.Min(_startPoint.Value.Y, cur.Y);
        double w = Math.Abs(cur.X - _startPoint.Value.X);
        double h = Math.Abs(cur.Y - _startPoint.Value.Y);
        Canvas.SetLeft(SelectionRect, x);
        Canvas.SetTop(SelectionRect, y);
        SelectionRect.Width = w;
        SelectionRect.Height = h;
    }

    private void OnMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (_startPoint == null) return;
        OverlayCanvas.ReleaseMouseCapture();

        var cur = e.GetPosition(OverlayCanvas);
        double lx = Math.Min(_startPoint.Value.X, cur.X);
        double ly = Math.Min(_startPoint.Value.Y, cur.Y);
        double w = Math.Abs(cur.X - _startPoint.Value.X);
        double h = Math.Abs(cur.Y - _startPoint.Value.Y);
        _startPoint = null;

        if (w < 80 || h < 40)
        {
            DialogResult = false;
            Close();
            return;
        }

        // DPI 스케일을 반영해 실제 픽셀 좌표로 변환
        var src = PresentationSource.FromVisual(this);
        double dpiX = src?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
        double dpiY = src?.CompositionTarget?.TransformToDevice.M22 ?? 1.0;

        int sx = (int)Math.Round((Left + lx) * dpiX);
        int sy = (int)Math.Round((Top + ly) * dpiY);
        int sw = (int)Math.Round(w * dpiX);
        int sh = (int)Math.Round(h * dpiY);

        SelectedRegion = new DrawingRect(sx, sy, sw, sh);
        DialogResult = true;
        Close();
    }
}
