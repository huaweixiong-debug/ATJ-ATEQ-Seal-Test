using ATEQ.LeakTest.Web.Models;

namespace ATEQ.LeakTest.Web.Infrastructure;

public static class QrCodeMatcher
{
    public static bool LengthMatches(ProductProfile product, string? qrCode)
    {
        if (string.IsNullOrWhiteSpace(qrCode))
            return false;

        var normalized = qrCode.Trim();
        return product.QrTotalLength <= 0 || normalized.Length == product.QrTotalLength;
    }

    public static bool Matches(ProductProfile product, string? qrCode)
    {
        if (string.IsNullOrWhiteSpace(qrCode) || string.IsNullOrWhiteSpace(product.QrKeyword))
            return false;

        var normalized = qrCode.Trim().ToUpperInvariant();
        var keyword = product.QrKeyword.Trim().ToUpperInvariant();
        if (!LengthMatches(product, normalized))
            return false;

        var start = Math.Max(1, product.QrMatchStart);
        if (start > normalized.Length)
            return false;

        var available = normalized.Length - (start - 1);
        var length = product.QrMatchLength > 0
            ? product.QrMatchLength
            : available;
        if (length <= 0 || length > available)
            return false;

        var segment = normalized.Substring(start - 1, length);
        return segment.Contains(keyword, StringComparison.OrdinalIgnoreCase);
    }
}
