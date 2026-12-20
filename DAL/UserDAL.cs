using System.Data;
using Microsoft.Data.SqlClient;
using NET108_LAB3_NHOM2_SD22301.Utils;

namespace NET108_LAB3_NHOM2_SD22301.DAL
{
    /// <summary>
    /// Lớp truy xuất dữ liệu cho bảng users (Người dùng/Nhân viên)
    /// </summary>
    public class UserDAL
    {
        public int Id { get; set; }
        public string? Email { get; set; }
        public string? Password { get; set; }
        public string? FullName { get; set; }
        public string? Phone { get; set; }
        public bool Role { get; set; } // 0 = Nhân viên, 1 = Quản lý
        public bool Active { get; set; }
        public string? ResetCode { get; set; }
        public DateTime? ResetExpiredAt { get; set; }

        /// <summary>
        /// Chuyển đổi dữ liệu từ DataRow sang đối tượng UserDAL
        /// </summary>
        private static UserDAL MapRow(DataRow row)
        {
            return new UserDAL
            {
                Id = Convert.ToInt32(row["id"]),
                Email = row["email"] == DBNull.Value ? null : row["email"].ToString(),
                Password = row["password"] == DBNull.Value ? null : row["password"].ToString(),
                FullName = row["full_name"] == DBNull.Value ? null : row["full_name"].ToString(),
                Phone = row["phone"] == DBNull.Value ? null : row["phone"].ToString(),
                Role = Convert.ToBoolean(row["role"]),
                Active = Convert.ToBoolean(row["active"]),
                ResetCode = row["reset_code"] == DBNull.Value ? null : row["reset_code"].ToString(),
                ResetExpiredAt = row["reset_expired_at"] == DBNull.Value ? null : Convert.ToDateTime(row["reset_expired_at"])
            };
        }

        /// <summary>
        /// Lấy toàn bộ danh sách người dùng
        /// </summary>
        public static List<UserDAL> GetAll()
        {
            string sql = "SELECT id, email, password, full_name, phone, role, active, reset_code, reset_expired_at FROM users";
            DataTable dt = DBUtil.queryDataTable(sql, null);
            List<UserDAL> list = new List<UserDAL>();
            foreach (DataRow row in dt.Rows)
            {
                list.Add(MapRow(row));
            }
            return list;
        }

        /// <summary>
        /// Lấy thông tin người dùng theo Id
        /// </summary>
        public static UserDAL? GetById(int id)
        {
            string sql = "SELECT id, email, password, full_name, phone, role, active, reset_code, reset_expired_at FROM users WHERE id = @1";
            List<object> parameters = new List<object> { id };
            DataTable dt = DBUtil.queryDataTable(sql, parameters);
            if (dt.Rows.Count > 0)
            {
                return MapRow(dt.Rows[0]);
            }
            return null;
        }

        /// <summary>
        /// Thêm mới người dùng vào CSDL và trả về Id vừa tạo
        /// </summary>
        public int Insert()
        {
            string sql = "INSERT INTO users (email, password, full_name, phone, role, active, reset_code, reset_expired_at) VALUES (@1, @2, @3, @4, @5, @6, @7, @8); SELECT SCOPE_IDENTITY();";
            List<object> parameters = new List<object>
            {
                Email ?? (object)DBNull.Value,
                Password ?? (object)DBNull.Value,
                FullName ?? (object)DBNull.Value,
                Phone ?? (object)DBNull.Value,
                Role,
                Active,
                ResetCode ?? (object)DBNull.Value,
                ResetExpiredAt ?? (object)DBNull.Value
            };
            object? result = DBUtil.executeScalar(sql, parameters);
            this.Id = result != null ? Convert.ToInt32(result) : 0;
            return this.Id;
        }

        /// <summary>
        /// Cập nhật thông tin người dùng theo Id
        /// </summary>
        public bool Update()
        {
            string sql = "UPDATE users SET email = @1, password = @2, full_name = @3, phone = @4, role = @5, active = @6, reset_code = @7, reset_expired_at = @8 WHERE id = @9";
            List<object> parameters = new List<object>
            {
                Email ?? (object)DBNull.Value,
                Password ?? (object)DBNull.Value,
                FullName ?? (object)DBNull.Value,
                Phone ?? (object)DBNull.Value,
                Role,
                Active,
                ResetCode ?? (object)DBNull.Value,
                ResetExpiredAt ?? (object)DBNull.Value,
                Id
            };
            int rowsAffected = DBUtil.executeNonQuery(sql, parameters);
            return rowsAffected > 0;
        }

        /// <summary>
        /// Xóa người dùng theo Id
        /// </summary>
        public static bool Delete(int id)
        {
            string sql = "DELETE FROM users WHERE id = @1";
            List<object> parameters = new List<object> { id };
            int rowsAffected = DBUtil.executeNonQuery(sql, parameters);
            return rowsAffected > 0;
        }

        /// <summary>
        /// Xóa người dùng và toàn bộ lịch làm việc trong cùng một transaction
        /// </summary>
        public static bool DeleteWithSchedules(int id)
        {
            using var conn = new SqlConnection(DBUtil.connString);
            conn.Open();
            using var tx = conn.BeginTransaction();
            try
            {
                using (var cmd = new SqlCommand("DELETE FROM work_schedules WHERE user_id = @1", conn, tx))
                {
                    DBUtil.AddParameters(cmd, new List<object> { id });
                    cmd.ExecuteNonQuery();
                }

                using (var cmd = new SqlCommand("DELETE FROM users WHERE id = @1", conn, tx))
                {
                    DBUtil.AddParameters(cmd, new List<object> { id });
                    if (cmd.ExecuteNonQuery() == 0)
                    {
                        tx.Rollback();
                        return false;
                    }
                }

                tx.Commit();
                return true;
            }
            catch
            {
                try { tx.Rollback(); } catch { }
                throw;
            }
        }

        /// <summary>
        /// Đếm số hóa đơn do nhân viên tạo (tính mọi trạng thái)
        /// </summary>
        public static int CountBills(int userId)
        {
            object? r = DBUtil.executeScalar("SELECT COUNT(*) FROM bills WHERE user_id = @1", new List<object> { userId });
            return r == null ? 0 : Convert.ToInt32(r);
        }

        /// <summary>
        /// Kiểm tra nhân viên đã tạo hóa đơn hoặc từng điều chỉnh hóa đơn
        /// </summary>
        public static bool HasBills(int userId)
        {
            return CountBills(userId) > 0 || CountBillAdjustments(userId) > 0;
        }

        private static int CountBillAdjustments(int userId)
        {
            object? r = DBUtil.executeScalar("SELECT COUNT(*) FROM bill_adjustments WHERE adjusted_by = @1", new List<object> { userId });
            return r == null ? 0 : Convert.ToInt32(r);
        }

        /// <summary>
        /// Lấy tập user_id đã gắn với hóa đơn (tạo hóa đơn hoặc điều chỉnh hóa đơn)
        /// </summary>
        public static HashSet<int> GetBillRelatedUserIds()
        {
            string sql = @"SELECT user_id FROM bills
                           UNION
                           SELECT adjusted_by FROM bill_adjustments WHERE adjusted_by IS NOT NULL";
            DataTable dt = DBUtil.queryDataTable(sql, null);
            HashSet<int> ids = new HashSet<int>();
            foreach (DataRow row in dt.Rows)
            {
                ids.Add(Convert.ToInt32(row["user_id"]));
            }
            return ids;
        }

        /// <summary>
        /// Instance wrapper để inject qua DI
        /// </summary>
        public UserDAL? FindByEmail(string email) => GetByEmail(email);

        /// <summary>
        /// Lấy người dùng theo email (tên đăng nhập)
        /// </summary>
        public static UserDAL? GetByEmail(string email)
        {
            string sql = "SELECT id, email, password, full_name, phone, role, active, reset_code, reset_expired_at FROM users WHERE email = @1";
            DataTable dt = DBUtil.queryDataTable(sql, new List<object> { email });
            return dt.Rows.Count > 0 ? MapRow(dt.Rows[0]) : null;
        }

        /// <summary>
        /// Tìm kiếm người dùng theo tên / email / phone
        /// </summary>
        public static List<UserDAL> Search(string? keyword)
        {
            string sql = "SELECT id, email, password, full_name, phone, role, active, reset_code, reset_expired_at FROM users WHERE (@1 IS NULL OR full_name LIKE '%' + @1 + '%' OR email LIKE '%' + @1 + '%' OR phone LIKE '%' + @1 + '%') ORDER BY id";
            DataTable dt = DBUtil.queryDataTable(sql, new List<object> { (object?)keyword ?? DBNull.Value });
            List<UserDAL> list = new List<UserDAL>();
            foreach (DataRow row in dt.Rows) list.Add(MapRow(row));
            return list;
        }

        /// <summary>
        /// Kiểm tra email đã tồn tại (excludeId: bỏ qua user đang sửa)
        /// </summary>
        public static bool ExistsEmail(string email, int excludeId = 0)
        {
            object? r = DBUtil.executeScalar("SELECT COUNT(*) FROM users WHERE email = @1 AND id <> @2", new List<object> { email, excludeId });
            return Convert.ToInt32(r) > 0;
        }

        /// <summary>
        /// Đếm số Quản lý đang hoạt động (excludeId: bỏ qua user đang xét)
        /// </summary>
        public static int CountActiveManagers(int excludeId = 0)
        {
            object? r = DBUtil.executeScalar("SELECT COUNT(*) FROM users WHERE role = 1 AND active = 1 AND id <> @1",
                new List<object> { excludeId });
            return r == null ? 0 : Convert.ToInt32(r);
        }

        /// <summary>
        /// Kiểm tra phone đã tồn tại (excludeId: bỏ qua user đang sửa)
        /// </summary>
        public static bool ExistsPhone(string phone, int excludeId = 0)
        {
            object? r = DBUtil.executeScalar("SELECT COUNT(*) FROM users WHERE phone = @1 AND id <> @2", new List<object> { phone, excludeId });
            return Convert.ToInt32(r) > 0;
        }

        /// <summary>
        /// Cập nhật thông tin cá nhân (họ tên, phone, email)
        /// </summary>
        public bool UpdateProfile(string fullName, string phone, string email)
        {
            int rows = DBUtil.executeNonQuery("UPDATE users SET full_name = @1, phone = @2, email = @3 WHERE id = @4",
                new List<object> { fullName, phone, email, Id });
            return rows > 0;
        }

        /// <summary>
        /// Lưu mã reset và thời hạn (+10 phút)
        /// </summary>
        public static bool SetResetCode(int id, string code)
        {
            int rows = DBUtil.executeNonQuery("UPDATE users SET reset_code = @1, reset_expired_at = @2 WHERE id = @3",
                new List<object> { code, DateTime.Now.AddMinutes(10), id });
            return rows > 0;
        }

        /// <summary>
        /// Đặt lại mật khẩu bằng hash mới, xóa mã reset
        /// </summary>
        public static bool ResetPassword(int id, string hashedPassword)
        {
            int rows = DBUtil.executeNonQuery("UPDATE users SET password = @1, reset_code = NULL, reset_expired_at = NULL WHERE id = @2",
                new List<object> { hashedPassword, id });
            return rows > 0;
        }

        /// <summary>
        /// Đổi mật khẩu
        /// </summary>
        public static bool ChangePassword(int id, string hashedPassword)
        {
            int rows = DBUtil.executeNonQuery("UPDATE users SET password = @1 WHERE id = @2",
                new List<object> { hashedPassword, id });
            return rows > 0;
        }

        /// <summary>
        /// Bật/tắt khóa tài khoản
        /// </summary>
        public bool ToggleActive()
        {
            Active = !Active;
            return Update();
        }
    }
}
