using System;
using System.Globalization;

namespace GardenArcade.Core
{
    /// <summary>
    /// Mobil standartlarında sayıları K, M, B, T ve aa/ab formatında biçimlendiren yardımcı sınıf.
    /// En fazla 1 ondalık kullanır, yukarı yuvarlamaz (aşağı kırpar: 1.999K -> 1.9K) ve InvariantCulture kullanır.
    /// </summary>
    public static class NumberFormatter
    {
        private static readonly string[] Suffixes = { "", "K", "M", "B", "T", "aa", "ab", "ac", "ad", "ae", "af" };

        public static string FormatCash(double value)
        {
            if (value < 0) return "-$" + FormatShort(-value);
            return "$" + FormatShort(value);
        }

        public static string FormatNumber(double value)
        {
            return FormatShort(value);
        }

        public static string FormatShort(double value)
        {
            if (value < 0) return "-" + FormatShort(-value);
            if (value < 1000.0)
            {
                return Math.Floor(value).ToString("0", CultureInfo.InvariantCulture);
            }

            int suffixIndex = 0;
            double num = value;

            while (num >= 1000.0 && suffixIndex < Suffixes.Length - 1)
            {
                num /= 1000.0;
                suffixIndex++;
            }

            // Aşağı kırpma (Truncate to 1 decimal place: 1.999 -> 1.9)
            double truncated = Math.Floor(num * 10.0) / 10.0;

            // Eğer tam sayıysa (örneğin 1.0 -> 1) veya 100'den büyükse (100.5 yerine 100) küsuratsız yaz
            if (truncated >= 100.0 || Math.Abs(truncated - Math.Floor(truncated)) < 0.001)
            {
                return Math.Floor(truncated).ToString("0", CultureInfo.InvariantCulture) + Suffixes[suffixIndex];
            }

            return truncated.ToString("0.#", CultureInfo.InvariantCulture) + Suffixes[suffixIndex];
        }
    }
}
