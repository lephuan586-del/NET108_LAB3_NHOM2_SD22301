using System.Data;
using NET108_LAB3_NHOM2_SD22301.Utils;

namespace NET108_LAB3_NHOM2_SD22301.DAL
{
    /// <summary>
    /// Lớp truy xuất dữ liệu cho bảng shifts (Ca làm việc)
    /// </summary>
    public class ShiftDAL
    {
        public int Id { get; set; }
        public string? Name { get; set; } // Tên ca (unique)
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; } // Phải lớn hơn StartTime
        public bool Active { get; set; }

        /// <summary>
        /// Chuyển đổi dữ liệu từ DataRow sang đối tượng ShiftDAL
        /// </summary>
        private static ShiftDAL MapRow(DataRow row)
        {
            return new ShiftDAL
            {
                Id = Convert.ToInt32(row["id"]),
                Name = row["name"] == DBNull.Value ? null : row["name"].ToString(),
                StartTime = (TimeSpan)row["start_time"],
                EndTime = (TimeSpan)row["end_time"],
                Active = Convert.ToBoolean(row["active"])
            };
        }

        /// <summary>
        /// Lấy toàn bộ danh sách ca làm việc
        /// </summary>
        public static List<ShiftDAL> GetAll()
        {
            string sql = "SELECT id, name, start_time, end_time, active FROM shifts";
            DataTable dt = DBUtil.queryDataTable(sql, null);
            List<ShiftDAL> list = new List<ShiftDAL>();
            foreach (DataRow row in dt.Rows)
            {
                list.Add(MapRow(row));
            }
            return list;
        }

        /// <summary>
        /// Lấy thông tin ca làm việc theo Id
        /// </summary>
        public static ShiftDAL? GetById(int id)
        {
            string sql = "SELECT id, name, start_time, end_time, active FROM shifts WHERE id = @1";
            List<object> parameters = new List<object> { id };
            DataTable dt = DBUtil.queryDataTable(sql, parameters);
            if (dt.Rows.Count > 0)
            {
                return MapRow(dt.Rows[0]);
            }
            return null;
        }

        /// <summary>
        /// Thêm mới ca làm việc vào CSDL và trả về Id vừa tạo
        /// </summary>
        public int Insert()
        {
            string sql = "INSERT INTO shifts (name, start_time, end_time, active) VALUES (@1, @2, @3, @4); SELECT SCOPE_IDENTITY();";
            List<object> parameters = new List<object>
            {
                Name ?? (object)DBNull.Value,
                StartTime,
                EndTime,
                Active
            };
            object? result = DBUtil.executeScalar(sql, parameters);
            this.Id = result != null ? Convert.ToInt32(result) : 0;
            return this.Id;
        }

        /// <summary>
        /// Cập nhật thông tin ca làm việc theo Id
        /// </summary>
        public bool Update()
        {
            string sql = "UPDATE shifts SET name = @1, start_time = @2, end_time = @3, active = @4 WHERE id = @5";
            List<object> parameters = new List<object>
            {
                Name ?? (object)DBNull.Value,
                StartTime,
                EndTime,
                Active,
                Id
            };
            int rowsAffected = DBUtil.executeNonQuery(sql, parameters);
            return rowsAffected > 0;
        }

        /// <summary>
        /// Xóa ca làm việc theo Id
        /// </summary>
        public static bool Delete(int id)
        {
            string sql = "DELETE FROM shifts WHERE id = @1";
            List<object> parameters = new List<object> { id };
            int rowsAffected = DBUtil.executeNonQuery(sql, parameters);
            return rowsAffected > 0;
        }

        /// <summary>
        /// Kiểm tra tên ca đã tồn tại (excludeId: bỏ qua ca đang sửa)
        /// </summary>
        public static bool ExistsName(string name, int excludeId = 0)
        {
            object? r = DBUtil.executeScalar("SELECT COUNT(*) FROM shifts WHERE name = @1 AND id <> @2", new List<object> { name, excludeId });
            return Convert.ToInt32(r) > 0;
        }

        /// <summary>
        /// Đếm số phân công đang dùng ca này
        /// </summary>
        public static int CountSchedules(int shiftId)
        {
            object? r = DBUtil.executeScalar("SELECT COUNT(*) FROM work_schedules WHERE shift_id = @1", new List<object> { shiftId });
            return Convert.ToInt32(r);
        }

        /// <summary>
        /// Bật/tắt ca (instance)
        /// </summary>
        public bool ToggleActive()
        {
            Active = !Active;
            return Update();
        }
    }
}
