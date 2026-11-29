using System.Data;
using NET108_LAB3_NHOM2_SD22301.Utils;

namespace NET108_LAB3_NHOM2_SD22301.DAL
{
    /// <summary>
    /// Lớp truy xuất dữ liệu cho bảng point_rules (Quy tắc tích điểm, chỉ có 1 dòng hiện hành)
    /// </summary>
    public class PointRuleDAL
    {
        public int Id { get; set; }
        public int SpendPerPoint { get; set; } // Chi bao nhiêu đồng được 1 điểm
        public int PointValue { get; set; } // 1 điểm quy đổi bao nhiêu đồng
        public int MinRedeemPts { get; set; } // Số điểm tối thiểu được dùng
        public int MaxRedeemPct { get; set; } // % tối đa số tiền trả bằng điểm (1-100)
        public DateTime UpdatedAt { get; set; }

        /// <summary>
        /// Chuyển đổi dữ liệu từ DataRow sang đối tượng PointRuleDAL
        /// </summary>
        private static PointRuleDAL MapRow(DataRow row)
        {
            return new PointRuleDAL
            {
                Id = Convert.ToInt32(row["id"]),
                SpendPerPoint = Convert.ToInt32(row["spend_per_point"]),
                PointValue = Convert.ToInt32(row["point_value"]),
                MinRedeemPts = Convert.ToInt32(row["min_redeem_pts"]),
                MaxRedeemPct = Convert.ToInt32(row["max_redeem_pct"]),
                UpdatedAt = Convert.ToDateTime(row["updated_at"])
            };
        }

        /// <summary>
        /// Lấy toàn bộ danh sách quy tắc tích điểm
        /// </summary>
        public static List<PointRuleDAL> GetAll()
        {
            string sql = "SELECT id, spend_per_point, point_value, min_redeem_pts, max_redeem_pct, updated_at FROM point_rules";
            DataTable dt = DBUtil.queryDataTable(sql, null);
            List<PointRuleDAL> list = new List<PointRuleDAL>();
            foreach (DataRow row in dt.Rows)
            {
                list.Add(MapRow(row));
            }
            return list;
        }

        /// <summary>
        /// Lấy thông tin quy tắc tích điểm theo Id
        /// </summary>
        public static PointRuleDAL? GetById(int id)
        {
            string sql = "SELECT id, spend_per_point, point_value, min_redeem_pts, max_redeem_pct, updated_at FROM point_rules WHERE id = @1";
            List<object> parameters = new List<object> { id };
            DataTable dt = DBUtil.queryDataTable(sql, parameters);
            if (dt.Rows.Count > 0)
            {
                return MapRow(dt.Rows[0]);
            }
            return null;
        }

        /// <summary>
        /// Lấy dòng quy tắc hiện hành (id nhỏ nhất)
        /// </summary>
        public static PointRuleDAL? GetCurrent()
        {
            string sql = "SELECT TOP 1 id, spend_per_point, point_value, min_redeem_pts, max_redeem_pct, updated_at FROM point_rules ORDER BY id";
            DataTable dt = DBUtil.queryDataTable(sql, null);
            if (dt.Rows.Count > 0)
            {
                return MapRow(dt.Rows[0]);
            }
            return null;
        }

        /// <summary>
        /// Thêm mới quy tắc tích điểm vào CSDL và trả về Id vừa tạo
        /// </summary>
        public int Insert()
        {
            string sql = "INSERT INTO point_rules (spend_per_point, point_value, min_redeem_pts, max_redeem_pct, updated_at) VALUES (@1, @2, @3, @4, @5); SELECT SCOPE_IDENTITY();";
            List<object> parameters = new List<object>
            {
                SpendPerPoint,
                PointValue,
                MinRedeemPts,
                MaxRedeemPct,
                UpdatedAt
            };
            object? result = DBUtil.executeScalar(sql, parameters);
            this.Id = result != null ? Convert.ToInt32(result) : 0;
            return this.Id;
        }

        /// <summary>
        /// Cập nhật thông tin quy tắc tích điểm theo Id
        /// </summary>
        public bool Update()
        {
            this.UpdatedAt = DateTime.Now;
            string sql = "UPDATE point_rules SET spend_per_point = @1, point_value = @2, min_redeem_pts = @3, max_redeem_pct = @4, updated_at = @5 WHERE id = @6";
            List<object> parameters = new List<object>
            {
                SpendPerPoint,
                PointValue,
                MinRedeemPts,
                MaxRedeemPct,
                UpdatedAt,
                Id
            };
            int rowsAffected = DBUtil.executeNonQuery(sql, parameters);
            return rowsAffected > 0;
        }

        /// <summary>
        /// Xóa quy tắc tích điểm theo Id
        /// </summary>
        public static bool Delete(int id)
        {
            string sql = "DELETE FROM point_rules WHERE id = @1";
            List<object> parameters = new List<object> { id };
            int rowsAffected = DBUtil.executeNonQuery(sql, parameters);
            return rowsAffected > 0;
        }
    }
}
