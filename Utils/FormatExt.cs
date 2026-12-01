using System.Globalization;

namespace NET108_LAB3_NHOM2_SD22301.Utils
{
    /// <summary>Định dạng tiền tệ & ngày giờ kiểu Việt cho giao diện admin</summary>
    public static class FormatExt
    {
        private static readonly CultureInfo Vi = new CultureInfo("vi-VN");

        /// <summary>1234567 -> "1.234.567 ₫"</summary>
        public static string ToVnd(this int v) => v.ToString("N0", Vi) + " ₫";
        public static string ToVnd(this long v) => v.ToString("N0", Vi) + " ₫";
        public static string ToVnd(this decimal v) => v.ToString("N0", Vi) + " ₫";
        public static string ToVnd(this int? v) => v.HasValue ? v.Value.ToVnd() : "—";

        /// <summary>DateTime -> "dd/MM/yyyy HH:mm"</summary>
        public static string ToVnDateTime(this DateTime d) => d.ToString("dd/MM/yyyy HH:mm", Vi);
        public static string ToVnDate(this DateTime d) => d.ToString("dd/MM/yyyy", Vi);
        public static string ToVnTime(this DateTime d) => d.ToString("HH:mm", Vi);
    }
}
