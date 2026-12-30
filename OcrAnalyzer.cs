using System.Drawing;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text.RegularExpressions;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

namespace LaorsktOverlay;

public sealed record MagicUiAnalysis(
    bool IsValidMagicUi,
    int MatchedOptions,
    int MatchedGrades,
    IReadOnlyList<SlotInput> Slots
);

/// <summary>
/// Windows 내장 한국어 OCR(Windows.Media.Ocr) + 인게임 등급 색상(RGB) 판독기.
/// </summary>
public static class OcrAnalyzer
{
    private static OcrEngine? _engine;

    private static OcrEngine? GetEngine()
    {
        if (_engine != null) return _engine;
        _engine = OcrEngine.TryCreateFromLanguage(new Language("ko-KR"))
                  ?? OcrEngine.TryCreateFromUserProfileLanguages();
        return _engine;
    }

    public static async Task<MagicUiAnalysis> AnalyzeSixCellsWithGuardAsync(Bitmap regionBitmap)
    {
        var results = new List<SlotInput>(3);
        int matchedOpts = 0;
        int matchedGrds = 0;

        for (int row = 0; row < 3; row++)
        {
            using var optBmp = ScreenCaptureService.CropCell(regionBitmap, row, 0);
            using var grdBmp = ScreenCaptureService.CropCell(regionBitmap, row, 1);

            string optText = await RecognizeTextAsync(optBmp);
            string grdText = await RecognizeTextAsync(grdBmp);

            var (optKey, optHit) = MatchOptionKey(optText, optBmp);
            var (grdKey, grdHit) = MatchGradeKey(grdText, grdBmp);
            if (optHit) matchedOpts++;
            if (grdHit) matchedGrds++;

            results.Add(new SlotInput(optKey, grdKey, optText, grdText));
        }

        // 마력주입 UI 검증 가드: 옵션 2줄 이상 + 등급 2줄 이상 실제 인식될 때만 유효로 판정
        bool isValid = matchedOpts >= 2 && matchedGrds >= 2;
        return new MagicUiAnalysis(isValid, matchedOpts, matchedGrds, results);
    }

    private static async Task<string> RecognizeTextAsync(Bitmap bmp)
    {
        var engine = GetEngine();
        if (engine == null) return string.Empty;

        // 가독성 향상을 위해 2배 확대
        using var scaled = new Bitmap(bmp.Width * 2, bmp.Height * 2);
        using (var g = Graphics.FromImage(scaled))
        {
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.DrawImage(bmp, 0, 0, scaled.Width, scaled.Height);
        }

        byte[] png = ScreenCaptureService.ToPngBytes(scaled);
        using var stream = new InMemoryRandomAccessStream();
        await stream.WriteAsync(png.AsBuffer());
        stream.Seek(0);

        var decoder = await BitmapDecoder.CreateAsync(stream);
        using var softwareBitmap = await decoder.GetSoftwareBitmapAsync(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Premultiplied);

        var result = await engine.RecognizeAsync(softwareBitmap);
        return Regex.Replace(result.Text ?? string.Empty, @"\s+", " ").Trim();
    }

    private static (string Key, bool Matched) MatchOptionKey(string text, Bitmap cellBmp)
    {
        string s = Regex.Replace(text, @"\s+", "");
        if (s.Contains("위력")) return ("skill_power", true);
        if (s.Contains("피해")) return ("skill_dmg", true);
        if (s.Contains("공격")) return ("base_atk", true);
        if (s.Contains("힘") || s.Contains("민첩") || s.Contains("지능")) return ("main_stat", true);
        if (s.Contains("물리")) return ("pdef", true);
        if (s.Contains("마법")) return ("mdef", true);
        if (s.Contains("마나")) return ("max_mp", true);
        if (HasTopGradeTealBackground(cellBmp)) return ("skill_power", true);
        return ("max_mp", false);
    }

    private static (string Key, bool Matched) MatchGradeKey(string text, Bitmap cellBmp)
    {
        string s = Regex.Replace(text, @"\s+", "");
        if (s.Contains("최상")) return ("t1", true);
        if (s.Contains("최하")) return ("t5", true);
        if (s.Contains("상급") || s.Contains("상")) return ("t2", true);
        if (s.Contains("중급") || s.Contains("중")) return ("t3", true);
        if (s.Contains("하급") || s.Contains("하")) return ("t4", true);
        if (HasTopGradeTealBackground(cellBmp)) return ("t1", true);

        // OCR이 흐릿할 때 텍스트 주색상 RGB로 보조 판별 (가드 카운트는 false로 유지)
        return (DetectGradeByTextColor(cellBmp), false);
    }

    private static bool HasTopGradeTealBackground(Bitmap bmp)
    {
        int tealPixels = 0;
        int total = 0;
        int stepX = Math.Max(1, bmp.Width / 24);
        int stepY = Math.Max(1, bmp.Height / 12);

        for (int y = 0; y < bmp.Height; y += stepY)
        {
            for (int x = 0; x < bmp.Width; x += stepX)
            {
                var c = bmp.GetPixel(x, y);
                total++;
                // 인게임 최상 칸 특유의 연두/청록 발광 배경 (G,B 높고 R 낮음)
                if (c.G >= 85 && c.B >= 70 && c.R <= 55 && c.G > c.R + 40)
                {
                    tealPixels++;
                }
            }
        }
        return total > 0 && (double)tealPixels / total >= 0.18;
    }

    private static string DetectGradeByTextColor(Bitmap bmp)
    {
        int orange = 0, purple = 0, blue = 0, green = 0, white = 0;
        int stepX = Math.Max(1, bmp.Width / 30);
        int stepY = Math.Max(1, bmp.Height / 14);

        for (int y = 0; y < bmp.Height; y += stepY)
        {
            for (int x = 0; x < bmp.Width; x += stepX)
            {
                var c = bmp.GetPixel(x, y);
                if (c.R < 90 && c.G < 90 && c.B < 90) continue; // 어두운 배경 제외

                if (c.R >= 210 && c.G >= 120 && c.G <= 185 && c.B <= 80) orange++;       // 최상 #fe9600
                else if (c.R >= 165 && c.B >= 200 && c.G <= 120) purple++;               // 상 #ce43fc
                else if (c.B >= 200 && c.G >= 145 && c.R <= 90) blue++;                  // 중 #00b5ff
                else if (c.G >= 195 && c.R >= 110 && c.B <= 80) green++;                 // 하 #91fe02
                else if (c.R >= 200 && c.G >= 200 && c.B >= 200) white++;                // 최하 #ffffff
            }
        }

        int max = new[] { orange, purple, blue, green, white }.Max();
        if (max == 0) return "t5";
        if (max == orange) return "t1";
        if (max == purple) return "t2";
        if (max == blue) return "t3";
        if (max == green) return "t4";
        return "t5";
    }
}
