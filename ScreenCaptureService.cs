using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace LaorsktOverlay;

/// <summary>
/// 게임 메모리/프로세스를 건드리지 않고 지정된 화면 사각형 영역만 1회 캡처합니다.
/// </summary>
public static class ScreenCaptureService
{
    public static Bitmap CaptureRegion(int x, int y, int width, int height)
    {
        var bmp = new Bitmap(Math.Max(1, width), Math.Max(1, height), PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.CopyFromScreen(x, y, 0, 0, bmp.Size, CopyPixelOperation.SourceCopy);
        return bmp;
    }

    public static Bitmap CropCell(Bitmap source, int row, int col, int totalRows = 3, int totalCols = 2)
    {
        int cellW = source.Width / totalCols;
        int cellH = source.Height / totalRows;
        int sx = col * cellW;
        int sy = row * cellH;
        // 테두리 노이즈 방지를 위한 소폭 내부 패딩
        int padX = Math.Min(6, cellW / 12);
        int padY = Math.Min(4, cellH / 12);
        var rect = new Rectangle(
            sx + padX,
            sy + padY,
            Math.Max(8, cellW - padX * 2),
            Math.Max(8, cellH - padY * 2));
        return source.Clone(rect, PixelFormat.Format32bppArgb);
    }

    public static byte[] ToPngBytes(Bitmap bmp)
    {
        using var ms = new MemoryStream();
        bmp.Save(ms, ImageFormat.Png);
        return ms.ToArray();
    }
}
