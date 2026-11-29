using System.Data;
using NET108_LAB3_NHOM2_SD22301.Utils;

namespace NET108_LAB3_NHOM2_SD22301.DAL
{
    /// <summary>
    /// Lớp truy xuất dữ liệu cho bảng promotions (Khuyến mãi)
    /// </summary>
    public class PromotionDAL
    {
        public int Id { get; set; }
        public string? Code { get; set; } // Mã khuyến mãi (unique)
        public string? Name { get; set; }
        public string? DiscountType { get; set; } // PERCENT (theo %) / AMOUNT (theo số tiền)
        public int DiscountValue { get; set; }
        public int MinOrder { get; set; } // Giá trị phiếu tối thiểu (đồng)
        public int? MaxDiscount { get; set; } // Giảm tối đa (đồng), dùng cho loại %
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public bool Active { get; set; }

        /// <summary>
        /// Chuyển đổi dữ liệu từ DataRow sang đối tượng PromotionDAL
        /// </summary>
        private static PromotionDAL MapRow(DataRow row)
        {
            return new PromotionDAL
            {
                Id = Convert.ToInt32(row["id"]),
                Code = row["code"] == DBNull.Value ? null : row["code"].ToString(),
                Name = row["name"] == DBNull.Value ? null : row["name"].ToString(),
                DiscountType = row["discount_type"] == DBNull.Value ? null : row["discount_type"].ToString(),
                DiscountValue = Convert.ToInt32(row["discount_value"]),
                MinOrder = Convert.ToInt32(row["min_order"]),
                MaxDiscount = row["max_discount"] == DBNull.Value ? null : Convert.ToInt32(row["max_discount"]),
                StartDate = Convert.ToDateTime(row["start_date"]),
                EndDate = Convert.ToDateTime(row["end_date"]),
                Active = Convert.ToBoolean(row["active"])
            };
        }

        /// <summary>
        /// Lấy toàn bộ danh sách khuyến mãi
        /// </summary>
        public static List<PromotionDAL> GetAll()
        {
            string sql = "SELECT id, code, name, discount_type, discount_value, min_order, max_discount, start_date, end_date, active FROM promotions";
            DataTable dt = DBUtil.queryDataTable(sql, null);
            List<PromotionDAL> list = new List<PromotionDAL>();
            foreach (DataRow row in dt.Rows)
            {
                list.Add(MapRow(row));
            }
            return list;
        }

        /// <summary>
        /// Lấy thông tin khuyến mãi theo Id
        /// </summary>
        public static PromotionDAL? GetById(int id)
        {
            string sql = "SELECT id, code, name, discount_type, discount_value, min_order, max_discount, start_date, end_date, active FROM promotions WHERE id = @1";
            List<object> parameters = new List<object> { id };
            DataTable dt = DBUtil.queryDataTable(sql, parameters);
            if (dt.Rows.Count > 0)
            {
                return MapRow(dt.Rows[0]);
            }
            return null;
        }

        /// <summary>
        /// Lấy các khuyến mãi đang áp dụng tại thời điểm hiện tại (UC05)
        /// </summary>
        public static List<PromotionDAL> GetActiveNow()
        {
            string sql = "SELECT id, code, name, discount_type, discount_value, min_order, max_discount, start_date, end_date, active FROM promotions WHERE active = 1 AND start_date <= GETDATE() AND end_date >= GETDATE()";
            DataTable dt = DBUtil.queryDataTable(sql, null);
            List<PromotionDAL> list = new List<PromotionDAL>();
            foreach (DataRow row in dt.Rows)
            {
                list.Add(MapRow(row));
            }
            return list;
        }

        /// <summary>
        /// Thêm mới khuyến mãi vào CSDL và trả về Id vừa tạo
        /// </summary>
        public int Insert()
        {
            string sql = "INSERT INTO promotions (code, name, discount_type, discount_value, min_order, max_discount, start_date, end_date, active) VALUES (@1, @2, @3, @4, @5, @6, @7, @8, @9); SELECT SCOPE_IDENTITY();";
            List<object> parameters = new List<object>
            {
                Code ?? (object)DBNull.Value,
                Name ?? (object)DBNull.Value,
                DiscountType ?? (object)DBNull.Value,
                DiscountValue,
                MinOrder,
                MaxDiscount ?? (object)DBNull.Value,
                StartDate,
                EndDate,
                Active
            };
            object? result = DBUtil.executeScalar(sql, parameters);
            this.Id = result != null ? Convert.ToInt32(result) : 0;
            return this.Id;
        }

        /// <summary>
        /// Cập nhật thông tin khuyến mãi theo Id
        /// </summary>
        public bool Update()
        {
            string sql = "UPDATE promotions SET code = @1, name = @2, discount_type = @3, discount_value = @4, min_order = @5, max_discount = @6, start_date = @7, end_date = @8, active = @9 WHERE id = @10";
            List<object> parameters = new List<object>
            {
                Code ?? (object)DBNull.Value,
                Name ?? (object)DBNull.Value,
                DiscountType ?? (object)DBNull.Value,
                DiscountValue,
                MinOrder,
                MaxDiscount ?? (object)DBNull.Value,
                StartDate,
                EndDate,
                Active,
                Id
            };
            int rowsAffected = DBUtil.executeNonQuery(sql, parameters);
            return rowsAffected > 0;
        }

        /// <summary>
        /// Xóa khuyến mãi theo Id
        /// </summary>
        public static bool Delete(int id)
        {
            string sql = "DELETE FROM promotions WHERE id = @1";
            List<object> parameters = new List<object> { id };
            int rowsAffected = DBUtil.executeNonQuery(sql, parameters);
            return rowsAffected > 0;
        }
    }
}
