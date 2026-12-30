using System.Net.Http;
using System.Text.Json;

namespace LaorsktOverlay;

/// <summary>
/// 선택적으로 간식창고 웹 API에서 최신 마력핵 최저가를 받아옵니다.
/// 실패 시 로컬 기본값/설정값을 그대로 사용합니다.
/// </summary>
public static class LivePriceService
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(5) };

    public static async Task<(bool Ok, double Accessory, double Relic)> FetchCorePricesAsync()
    {
        try
        {
            using var res = await Http.GetAsync("https://laorskt.pages.dev/api/magic-prices");
            if (!res.IsSuccessStatusCode) return (false, 0, 0);

            var json = await res.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            double acc = root.TryGetProperty("accessory", out var a) &&
                         a.TryGetProperty("core", out var ac) &&
                         ac.TryGetProperty("minPrice", out var ap)
                ? ap.GetDouble()
                : 0;

            double rel = root.TryGetProperty("relic", out var r) &&
                         r.TryGetProperty("core", out var rc) &&
                         rc.TryGetProperty("minPrice", out var rp)
                ? rp.GetDouble()
                : 0;

            return (acc > 0 || rel > 0, acc, rel);
        }
        catch
        {
            return (false, 0, 0);
        }
    }
}
