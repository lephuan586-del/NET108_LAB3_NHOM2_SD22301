using System.Data;
using NET108_LAB3_NHOM2_SD22301.Utils;

namespace NET108_LAB3_NHOM2_SD22301.DAL
{
    /// <summary>
    /// Lớp truy xuất dữ liệu cho bảng work_schedules (Phân công ca làm việc)
    /// </summary>
    public class WorkScheduleDAL
    {
        public int Id { get; set; }
        public DateTime WorkDate { get; set; } // Cột DATE
        public int ShiftId { get; set; }
        public int UserId { get; set; }
        public string? ShiftName { get; set; } // khi join shifts
        public string? UserName { get; set; } // khi join users

        /// <summary>
        /// Chuyển đổi dữ liệu từ DataRow sang đối tượng WorkScheduleDAL
        /// </summary>
        private static WorkScheduleDAL MapRow(DataRow row)
        {
            return new WorkScheduleDAL
            {
                Id = Convert.ToInt32(row["id"]),
                WorkDate = Convert.ToDateTime(row["work_date"]),
                ShiftId = Convert.ToInt32(row["shift_id"]),
                UserId = Convert.ToInt32(row["user_id"])
            };
        }

        /// <summary>
        /// Lấy toàn bộ danh sách phân công ca làm việc
        /// </summary>
        public static List<WorkScheduleDAL> GetAll()
        {
            string sql = "SELECT id, work_date, shift_id, user_id FROM work_schedules";
            DataTable dt = DBUtil.queryDataTable(sql, null);
            List<WorkScheduleDAL> list = new List<WorkScheduleDAL>();
            foreach (DataRow row in dt.Rows)
            {
                list.Add(MapRow(row));
            }
            return list;
        }

        /// <summary>
        /// Lấy thông tin phân công ca làm việc theo Id
        /// </summary>
        public static WorkScheduleDAL? GetById(int id)
        {
            string sql = "SELECT id, work_date, shift_id, user_id FROM work_schedules WHERE id = @1";
            List<object> parameters = new List<object> { id };
            DataTable dt = DBUtil.queryDataTable(sql, parameters);
            if (dt.Rows.Count > 0)
            {
                return MapRow(dt.Rows[0]);
            }
            return null;
        }

        /// <summary>
        /// Lấy danh sách phân công theo ngày làm việc (UC26)
        /// </summary>
        public static List<WorkScheduleDAL> GetByDate(DateTime date)
        {
            string sql = "SELECT id, work_date, shift_id, user_id FROM work_schedules WHERE work_date = @1";
            List<object> parameters = new List<object> { date };
            DataTable dt = DBUtil.queryDataTable(sql, parameters);
            List<WorkScheduleDAL> list = new List<WorkScheduleDAL>();
            foreach (DataRow row in dt.Rows)
            {
                list.Add(MapRow(row));
            }
            return list;
        }

        /// <summary>
        /// Thêm mới phân công ca làm việc vào CSDL và trả về Id vừa tạo
        /// </summary>
        public int Insert()
        {
            string sql = "INSERT INTO work_schedules (work_date, shift_id, user_id) VALUES (@1, @2, @3); SELECT SCOPE_IDENTITY();";
            List<object> parameters = new List<object>
            {
                WorkDate,
                ShiftId,
                UserId
            };
            object? result = DBUtil.executeScalar(sql, parameters);
            this.Id = result != null ? Convert.ToInt32(result) : 0;
            return this.Id;
        }

        /// <summary>
        /// Cập nhật thông tin phân công ca làm việc theo Id
        /// </summary>
        public bool Update()
        {
            string sql = "UPDATE work_schedules SET work_date = @1, shift_id = @2, user_id = @3 WHERE id = @4";
            List<object> parameters = new List<object>
            {
                WorkDate,
                ShiftId,
                UserId,
                Id
            };
            int rowsAffected = DBUtil.executeNonQuery(sql, parameters);
            return rowsAffected > 0;
        }

        /// <summary>
        /// Xóa phân công ca làm việc theo Id
        /// </summary>
        public static bool Delete(int id)
        {
            string sql = "DELETE FROM work_schedules WHERE id = @1";
            List<object> parameters = new List<object> { id };
            int rowsAffected = DBUtil.executeNonQuery(sql, parameters);
            return rowsAffected > 0;
        }

        /// <summary>
        /// Kiểm tra trùng phân công cùng ngày + ca + nhân viên
        /// </summary>
        public static bool Exists(DateTime date, int shiftId, int userId, int excludeId = 0)
        {
            object? r = DBUtil.executeScalar("SELECT COUNT(*) FROM work_schedules WHERE work_date = @1 AND shift_id = @2 AND user_id = @3 AND id <> @4",
                new List<object> { date, shiftId, userId, excludeId });
            return Convert.ToInt32(r) > 0;
        }

        /// <summary>
        /// Tìm phân công theo ngày/nhân viên, kèm tên ca và tên nhân viên
        /// </summary>
        public static List<WorkScheduleDAL> Search(DateTime? date, int? userId)
        {
            string sql = @"SELECT w.id, w.work_date, w.shift_id, w.user_id, s.name AS shift_name, u.full_name AS user_name
                FROM work_schedules w
                JOIN shifts s ON s.id = w.shift_id
                JOIN users u ON u.id = w.user_id
                WHERE (@1 IS NULL OR w.work_date = @1) AND (@2 IS NULL OR w.user_id = @2)
                ORDER BY w.work_date, w.shift_id, u.full_name";
            DataTable dt = DBUtil.queryDataTable(sql, new List<object> { (object?)date ?? DBNull.Value, (object?)userId ?? DBNull.Value });
            List<WorkScheduleDAL> list = new List<WorkScheduleDAL>();
            foreach (DataRow row in dt.Rows)
            {
                list.Add(new WorkScheduleDAL
                {
                    Id = Convert.ToInt32(row["id"]),
                    WorkDate = Convert.ToDateTime(row["work_date"]),
                    ShiftId = Convert.ToInt32(row["shift_id"]),
                    UserId = Convert.ToInt32(row["user_id"]),
                    ShiftName = row["shift_name"].ToString(),
                    UserName = row["user_name"].ToString()
                });
            }
            return list;
        }
    }
}
