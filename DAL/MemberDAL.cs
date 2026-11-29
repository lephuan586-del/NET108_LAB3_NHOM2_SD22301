using System.Data;
using NET108_LAB3_NHOM2_SD22301.Utils;

namespace NET108_LAB3_NHOM2_SD22301.DAL
{
    /// <summary>
    /// Lớp truy xuất dữ liệu cho bảng members (Hội viên)
    /// </summary>
    public class MemberDAL
    {
        public int Id { get; set; }
        public string? Code { get; set; } // Mã hội viên hiển thị (unique)
        public string? FullName { get; set; }
        public string? Phone { get; set; } // Dùng để tra cứu nhanh (unique)
        public string? Email { get; set; }
        public DateTime? Birthday { get; set; }
        public int Points { get; set; }
        public int TotalSpent { get; set; } // Tổng chi tiêu tích lũy (đồng)
        public DateTime JoinedAt { get; set; }
        public DateTime ConsentAt { get; set; }
        public bool Active { get; set; }

        /// <summary>
        /// Chuyển đổi dữ liệu từ DataRow sang đối tượng MemberDAL
        /// </summary>
        private static MemberDAL MapRow(DataRow row)
        {
            return new MemberDAL
            {
                Id = Convert.ToInt32(row["id"]),
                Code = row["code"] == DBNull.Value ? null : row["code"].ToString(),
                FullName = row["full_name"] == DBNull.Value ? null : row["full_name"].ToString(),
                Phone = row["phone"] == DBNull.Value ? null : row["phone"].ToString(),
                Email = row["email"] == DBNull.Value ? null : row["email"].ToString(),
                Birthday = row["birthday"] == DBNull.Value ? null : Convert.ToDateTime(row["birthday"]),
                Points = Convert.ToInt32(row["points"]),
                TotalSpent = Convert.ToInt32(row["total_spent"]),
                JoinedAt = Convert.ToDateTime(row["joined_at"]),
                ConsentAt = Convert.ToDateTime(row["consent_at"]),
                Active = Convert.ToBoolean(row["active"])
            };
        }

        /// <summary>
        /// Lấy toàn bộ danh sách hội viên
        /// </summary>
        public static List<MemberDAL> GetAll()
        {
            string sql = "SELECT id, code, full_name, phone, email, birthday, points, total_spent, joined_at, consent_at, active FROM members";
            DataTable dt = DBUtil.queryDataTable(sql, null);
            List<MemberDAL> list = new List<MemberDAL>();
            foreach (DataRow row in dt.Rows)
            {
                list.Add(MapRow(row));
            }
            return list;
        }

        /// <summary>
        /// Lấy thông tin hội viên theo Id
        /// </summary>
        public static MemberDAL? GetById(int id)
        {
            string sql = "SELECT id, code, full_name, phone, email, birthday, points, total_spent, joined_at, consent_at, active FROM members WHERE id = @1";
            List<object> parameters = new List<object> { id };
            DataTable dt = DBUtil.queryDataTable(sql, parameters);
            if (dt.Rows.Count > 0)
            {
                return MapRow(dt.Rows[0]);
            }
            return null;
        }

        /// <summary>
        /// Lấy thông tin hội viên theo số điện thoại (UC14)
        /// </summary>
        public static MemberDAL? GetByPhone(string phone)
        {
            string sql = "SELECT id, code, full_name, phone, email, birthday, points, total_spent, joined_at, consent_at, active FROM members WHERE phone = @1";
            List<object> parameters = new List<object> { phone };
            DataTable dt = DBUtil.queryDataTable(sql, parameters);
            if (dt.Rows.Count > 0)
            {
                return MapRow(dt.Rows[0]);
            }
            return null;
        }

        /// <summary>
        /// Lấy thông tin hội viên theo mã hội viên (UC14)
        /// </summary>
        public static MemberDAL? GetByCode(string code)
        {
            string sql = "SELECT id, code, full_name, phone, email, birthday, points, total_spent, joined_at, consent_at, active FROM members WHERE code = @1";
            List<object> parameters = new List<object> { code };
            DataTable dt = DBUtil.queryDataTable(sql, parameters);
            if (dt.Rows.Count > 0)
            {
                return MapRow(dt.Rows[0]);
            }
            return null;
        }

        /// <summary>
        /// Thêm mới hội viên vào CSDL và trả về Id vừa tạo
        /// </summary>
        public int Insert()
        {
            string sql = "INSERT INTO members (code, full_name, phone, email, birthday, points, total_spent, joined_at, consent_at, active) VALUES (@1, @2, @3, @4, @5, @6, @7, @8, @9, @10); SELECT SCOPE_IDENTITY();";
            List<object> parameters = new List<object>
            {
                Code ?? (object)DBNull.Value,
                FullName ?? (object)DBNull.Value,
                Phone ?? (object)DBNull.Value,
                Email ?? (object)DBNull.Value,
                Birthday ?? (object)DBNull.Value,
                Points,
                TotalSpent,
                JoinedAt,
                ConsentAt,
                Active
            };
            object? result = DBUtil.executeScalar(sql, parameters);
            this.Id = result != null ? Convert.ToInt32(result) : 0;
            return this.Id;
        }

        /// <summary>
        /// Cập nhật thông tin hội viên theo Id
        /// </summary>
        public bool Update()
        {
            string sql = "UPDATE members SET code = @1, full_name = @2, phone = @3, email = @4, birthday = @5, points = @6, total_spent = @7, joined_at = @8, consent_at = @9, active = @10 WHERE id = @11";
            List<object> parameters = new List<object>
            {
                Code ?? (object)DBNull.Value,
                FullName ?? (object)DBNull.Value,
                Phone ?? (object)DBNull.Value,
                Email ?? (object)DBNull.Value,
                Birthday ?? (object)DBNull.Value,
                Points,
                TotalSpent,
                JoinedAt,
                ConsentAt,
                Active,
                Id
            };
            int rowsAffected = DBUtil.executeNonQuery(sql, parameters);
            return rowsAffected > 0;
        }

        /// <summary>
        /// Xóa hội viên theo Id
        /// </summary>
        public static bool Delete(int id)
        {
            string sql = "DELETE FROM members WHERE id = @1";
            List<object> parameters = new List<object> { id };
            int rowsAffected = DBUtil.executeNonQuery(sql, parameters);
            return rowsAffected > 0;
        }
    }
}
