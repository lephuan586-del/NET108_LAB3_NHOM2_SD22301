using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace NET108_LAB3_NHOM2_SD22301.Utils
{
    /// <summary>
    /// Tiện ích xử lý ảnh upload và thông tin người dùng đăng nhập
    /// </summary>
    public static class FileUtil
    {
        private static readonly string[] AllowedExt = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long MaxSize = 2 * 1024 * 1024; // 2MB

        /// <summary>
        /// Kiểm tra magic bytes khớp với định dạng khai báo qua đuôi file.
        /// Trả về true nếu hợp lệ.
        /// </summary>
        private static bool IsValidImageContent(IFormFile file, string ext)
        {
            try
            {
                using var stream = file.OpenReadStream();
                Span<byte> header = stackalloc byte[12];
                int read = 0;
                while (read < header.Length)
                {
                    int n = stream.Read(header[read..]);
                    if (n <= 0) break;
                    read += n;
                }
                if (read < 4) return false;
                var h = header[..read];
                return ext switch
                {
                    ".png" => h.Length >= 8 && h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47,
                    ".jpg" or ".jpeg" => h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF,
                    ".webp" => h.Length >= 12 && h[0] == 0x52 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x46
                               && h[8] == 0x57 && h[9] == 0x45 && h[10] == 0x42 && h[11] == 0x50, // "RIFF....WEBP"
                    _ => false
                };
            }
            catch { return false; }
        }

        /// <summary>
        /// Lưu ảnh upload vào wwwroot/images/<folder>, trả về đường dẫn tương đối (vd: images/drinks/xxx.png).
        /// Trả về null nếu file không hợp lệ (đuôi không whitelist, quá 2MB, hoặc nội dung không phải ảnh thật).
        /// </summary>
        public static string? SaveImage(IFormFile? file, string folder, IWebHostEnvironment env)
        {
            if (file == null || file.Length == 0) return null;
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExt.Contains(ext) || file.Length > MaxSize) return null;
            if (!IsValidImageContent(file, ext)) return null;

            string dir = Path.Combine(env.WebRootPath, "images", folder);
            Directory.CreateDirectory(dir);
            // Luôn tạo tên file mới bằng GUID, không dùng tên người dùng gửi
            string name = Guid.NewGuid().ToString("N") + ext;
            string fullPath = Path.Combine(dir, name);
            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                file.CopyTo(stream);
            }
            return $"images/{folder}/{name}";
        }

        /// <summary>
        /// Xóa file ảnh theo đường dẫn tương đối
        /// </summary>
        public static void DeleteImage(string? path, IWebHostEnvironment env)
        {
            if (string.IsNullOrEmpty(path)) return;
            string full = Path.Combine(env.WebRootPath, path.Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(full)) System.IO.File.Delete(full);
        }
    }

    /// <summary>
    /// Tiện ích lấy thông tin Claims của người dùng đang đăng nhập
    /// </summary>
    public static class AuthUtil
    {
        public static int UserId(ClaimsPrincipal user) =>
            int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out int id) ? id : 0;

        public static bool IsManager(ClaimsPrincipal user) => user.IsInRole("Manager");
        public static bool IsEmployee(ClaimsPrincipal user) => user.IsInRole("Employee");

        /// <summary>
        /// Kiểm tra mật khẩu: hash BCrypt (bắt đầu "$2") hoặc plain text cũ.
        /// Trả về true nếu đúng.
        /// </summary>
        public static bool VerifyPassword(string password, string stored)
        {
            if (stored.StartsWith("$2"))
            {
                try { return BCrypt.Net.BCrypt.Verify(password, stored); }
                catch { return false; }
            }
            return password == stored;
        }

        /// <summary>
        /// Hash mật khẩu bằng BCrypt
        /// </summary>
        public static string HashPassword(string password) => BCrypt.Net.BCrypt.HashPassword(password);
    }

    public static class PaginationUtil
    {
        public static (int Page, int PageSize, int TotalPages, int Offset) Normalize(int page, int pageSize, int total)
        {
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 100) pageSize = 100;
            int totalPages = total <= 0 ? 1 : (int)Math.Ceiling(total / (double)pageSize);
            if (page < 1) page = 1;
            if (page > totalPages) page = totalPages;
            long offsetLong = (long)(page - 1) * pageSize;
            int offset = offsetLong > int.MaxValue ? int.MaxValue : (int)offsetLong;
            return (page, pageSize, totalPages, offset);
        }
    }
}
