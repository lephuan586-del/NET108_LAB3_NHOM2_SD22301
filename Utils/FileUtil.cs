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
        /// Lưu ảnh upload vào wwwroot/images/<folder>, trả về đường dẫn tương đối (vd: images/drinks/xxx.png)
        /// </summary>
        public static string? SaveImage(IFormFile? file, string folder, IWebHostEnvironment env)
        {
            if (file == null || file.Length == 0) return null;
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExt.Contains(ext) || file.Length > MaxSize) return null;

            string dir = Path.Combine(env.WebRootPath, "images", folder);
            Directory.CreateDirectory(dir);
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
