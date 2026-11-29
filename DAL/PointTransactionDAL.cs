using System.Data;
using NET108_LAB3_NHOM2_SD22301.Utils;

namespace NET108_LAB3_NHOM2_SD22301.DAL
{
    /// <summary>
    /// Lớp truy xuất dữ liệu cho bảng point_transactions (Lịch sử điểm hội viên)
    /// </summary>
    public class PointTransactionDAL
    {
        public int Id { get; set; }
        public int MemberId { get; set; }
        public int? BillId { get; set; } // NULL khi điều chỉnh thủ công
        public int Points { get; set; } // Dương = cộng, âm = trừ
        public string? Type { get; set; } // EARN / REDEEM / REVERSE / ADJUST
        public DateTime CreatedAt { get; set; }
        public string? Note { get; set; } // Bắt buộc có khi Type == "ADJUST"

        /// <summary>
        /// Chuyển đổi dữ liệu từ DataRow sang đối tượng PointTransactionDAL
        /// </summary>
        private static PointTransactionDAL MapRow(DataRow row)
        {
            return new PointTransactionDAL
            {
                Id = Convert.ToInt32(row["id"]),
                MemberId = Convert.ToInt32(row["member_id"]),
                BillId = row["bill_id"] == DBNull.Value ? null : Convert.ToInt32(row["bill_id"]),
                Points = Convert.ToInt32(row["points"]),
                Type = row["type"] == DBNull.Value ? null : row["type"].ToString(),
                CreatedAt = Convert.ToDateTime(row["created_at"]),
                Note = row["note"] == DBNull.Value ? null : row["note"].ToString()
            };
        }

        /// <summary>
        /// Lấy toàn bộ danh sách lịch sử điểm
        /// </summary>
        public static List<PointTransactionDAL> GetAll()
        {
            string sql = "SELECT id, member_id, bill_id, points, type, created_at, note FROM point_transactions";
            DataTable dt = DBUtil.queryDataTable(sql, null);
            List<PointTransactionDAL> list = new List<PointTransactionDAL>();
            foreach (DataRow row in dt.Rows)
            {
                list.Add(MapRow(row));
            }
            return list;
        }

        /// <summary>
        /// Lấy thông tin lịch sử điểm theo Id
        /// </summary>
        public static PointTransactionDAL? GetById(int id)
        {
            string sql = "SELECT id, member_id, bill_id, points, type, created_at, note FROM point_transactions WHERE id = @1";
            List<object> parameters = new List<object> { id };
            DataTable dt = DBUtil.queryDataTable(sql, parameters);
            if (dt.Rows.Count > 0)
            {
                return MapRow(dt.Rows[0]);
            }
            return null;
        }

        /// <summary>
        /// Lấy lịch sử điểm của một hội viên, mới nhất trước (UC17)
        /// </summary>
        public static List<PointTransactionDAL> GetByMemberId(int memberId)
        {
            string sql = "SELECT id, member_id, bill_id, points, type, created_at, note FROM point_transactions WHERE member_id = @1 ORDER BY created_at DESC";
            List<object> parameters = new List<object> { memberId };
            DataTable dt = DBUtil.queryDataTable(sql, parameters);
            List<PointTransactionDAL> list = new List<PointTransactionDAL>();
            foreach (DataRow row in dt.Rows)
            {
                list.Add(MapRow(row));
            }
            return list;
        }

        /// <summary>
        /// Thêm mới lịch sử điểm vào CSDL và trả về Id vừa tạo
        /// </summary>
        public int Insert()
        {
            string sql = "INSERT INTO point_transactions (member_id, bill_id, points, type, created_at, note) VALUES (@1, @2, @3, @4, @5, @6); SELECT SCOPE_IDENTITY();";
            List<object> parameters = new List<object>
            {
                MemberId,
                BillId ?? (object)DBNull.Value,
                Points,
                Type ?? (object)DBNull.Value,
                CreatedAt,
                Note ?? (object)DBNull.Value
            };
            object? result = DBUtil.executeScalar(sql, parameters);
            this.Id = result != null ? Convert.ToInt32(result) : 0;
            return this.Id;
        }

        /// <summary>
        /// Cập nhật thông tin lịch sử điểm theo Id
        /// </summary>
        public bool Update()
        {
            string sql = "UPDATE point_transactions SET member_id = @1, bill_id = @2, points = @3, type = @4, created_at = @5, note = @6 WHERE id = @7";
            List<object> parameters = new List<object>
            {
                MemberId,
                BillId ?? (object)DBNull.Value,
                Points,
                Type ?? (object)DBNull.Value,
                CreatedAt,
                Note ?? (object)DBNull.Value,
                Id
            };
            int rowsAffected = DBUtil.executeNonQuery(sql, parameters);
            return rowsAffected > 0;
        }

        /// <summary>
        /// Xóa lịch sử điểm theo Id
        /// </summary>
        public static bool Delete(int id)
        {
            string sql = "DELETE FROM point_transactions WHERE id = @1";
            List<object> parameters = new List<object> { id };
            int rowsAffected = DBUtil.executeNonQuery(sql, parameters);
            return rowsAffected > 0;
        }
    }
}
