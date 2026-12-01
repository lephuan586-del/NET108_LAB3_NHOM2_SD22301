using System.Globalization;
using System.Text;

namespace NET108_LAB3_NHOM2_SD22301.Utils
{
    /// <summary>
    /// Helper hiển thị ảnh đồ uống an toàn: URL online hoặc file local, không bao giờ trả path hỏng.
    /// </summary>
    public static class ImageHelper
    {
        /// <summary>
        /// Trả về URL dùng được hoặc null.
        /// - Rỗng -> null
        /// - http(s):// -> dùng nguyên (từ chối scheme khác)
        /// - còn lại -> đường dẫn tương đối trong wwwroot, chỉ trả về nếu file tồn tại
        /// </summary>
        public static string? Resolve(string? image, IWebHostEnvironment env)
        {
            if (string.IsNullOrWhiteSpace(image)) return null;
            image = image.Trim();
            if (image.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                image.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                return image;
            var rel = image.TrimStart('/');
            var full = Path.Combine(env.WebRootPath, rel.Replace('/', Path.DirectorySeparatorChar));
            return File.Exists(full) ? "/" + rel : null;
        }

        /// <summary>Slug từ tên món (không dấu, gạch ngang) - khớp tên file seed.</summary>
        public static string Slug(string name)
        {
            var sb = new StringBuilder(name.Length);
            foreach (var ch in name.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
                if (ch == 'đ') { sb.Append('d'); continue; }
                sb.Append(ch is >= 'a' and <= 'z' or >= '0' and <= '9' ? ch : '-');
            }
            var s = sb.ToString();
            while (s.Contains("--")) s = s.Replace("--", "-");
            return s.Trim('-');
        }

        /// <summary>
        /// Đường dẫn bản sao cục bộ seed (wwwroot/images/drinks/seed/&lt;slug&gt;.&lt;ext&gt;) nếu tồn tại.
        /// </summary>
        public static string? SeedPath(string? name, IWebHostEnvironment env)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            var slug = Slug(name);
            if (slug.Length == 0) return null;
            foreach (var ext in new[] { ".jpg", ".jpeg", ".png", ".webp" })
            {
                var rel = $"images/drinks/seed/{slug}{ext}";
                var full = Path.Combine(env.WebRootPath, rel.Replace('/', Path.DirectorySeparatorChar));
                if (File.Exists(full)) return "/" + rel;
            }
            return null;
        }
    }
}
