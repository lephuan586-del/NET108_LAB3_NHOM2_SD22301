using System.Data;
using NET108_LAB3_NHOM2_SD22301.Utils;

namespace NET108_LAB3_NHOM2_SD22301.DAL
{
    /// <summary>
    /// Lớp truy xuất dữ liệu cho bảng bill_details (Chi tiết hóa đơn)
    /// </summary>
    public class BillDetailDAL
    {
        public int Id { get; set; }
        public int BillId { get; set; }
        public int DrinkId { get; set; }
        public int Quantity { get; set; }
        public int Price { get; set; }
        public string? Note { get; set; }
        public int? SugarLevel { get; set; } // Chỉ nhận 0, 30, 50, 70, 100
        public string? IceLevel { get; set; } // Chỉ nhận NONE / LESS / NORMAL / MORE

        /// <summary>
        /// Chuyển đổi dữ liệu từ DataRow sang đối tượng BillDetailDAL
        /// </summary>
        private static BillDetailDAL MapRow(DataRow row)
        {
            return new BillDetailDAL
            {
                Id = Convert.ToInt32(row["id"]),
                BillId = Convert.ToInt32(row["bill_id"]),
                DrinkId = Convert.ToInt32(row["drink_id"]),
                Quantity = Convert.ToInt32(row["quantity"]),
                Price = Convert.ToInt32(row["price"]),
                Note = row["note"] == DBNull.Value ? null : row["note"].ToString(),
                SugarLevel = row["sugar_level"] == DBNull.Value ? null : Convert.ToInt32(row["sugar_level"]),
                IceLevel = row["ice_level"] == DBNull.Value ? null : row["ice_level"].ToString()
            };
        }

        /// <summary>
        /// Lấy toàn bộ danh sách chi tiết hóa đơn
        /// </summary>
        public static List<BillDetailDAL> GetAll()
        {
            string sql = "SELECT id, bill_id, drink_id, quantity, price, note, sugar_level, ice_level FROM bill_details";
            DataTable dt = DBUtil.queryDataTable(sql, null);
            List<BillDetailDAL> list = new List<BillDetailDAL>();
            foreach (DataRow row in dt.Rows)
            {
                list.Add(MapRow(row));
            }
            return list;
        }

        /// <summary>
        /// Lấy thông tin chi tiết hóa đơn theo Id
        /// </summary>
        public static BillDetailDAL? GetById(int id)
        {
            string sql = "SELECT id, bill_id, drink_id, quantity, price, note, sugar_level, ice_level FROM bill_details WHERE id = @1";
            List<object> parameters = new List<object> { id };
            DataTable dt = DBUtil.queryDataTable(sql, parameters);
            if (dt.Rows.Count > 0)
            {
                return MapRow(dt.Rows[0]);
            }
            return null;
        }

        /// <summary>
        /// Thêm mới chi tiết hóa đơn vào CSDL và trả về Id vừa tạo
        /// </summary>
        public int Insert()
        {
            string sql = "INSERT INTO bill_details (bill_id, drink_id, quantity, price, note, sugar_level, ice_level) VALUES (@1, @2, @3, @4, @5, @6, @7); SELECT SCOPE_IDENTITY();";
            List<object> parameters = new List<object>
            {
                BillId,
                DrinkId,
                Quantity,
                Price,
                Note ?? (object)DBNull.Value,
                SugarLevel ?? (object)DBNull.Value,
                IceLevel ?? (object)DBNull.Value
            };
            object? result = DBUtil.executeScalar(sql, parameters);
            this.Id = result != null ? Convert.ToInt32(result) : 0;
            return this.Id;
        }

        /// <summary>
        /// Cập nhật thông tin chi tiết hóa đơn theo Id
        /// </summary>
        public bool Update()
        {
            string sql = "UPDATE bill_details SET bill_id = @1, drink_id = @2, quantity = @3, price = @4, note = @5, sugar_level = @6, ice_level = @7 WHERE id = @8";
            List<object> parameters = new List<object>
            {
                BillId,
                DrinkId,
                Quantity,
                Price,
                Note ?? (object)DBNull.Value,
                SugarLevel ?? (object)DBNull.Value,
                IceLevel ?? (object)DBNull.Value,
                Id
            };
            int rowsAffected = DBUtil.executeNonQuery(sql, parameters);
            return rowsAffected > 0;
        }

        /// <summary>
        /// Xóa chi tiết hóa đơn theo Id
        /// </summary>
        public static bool Delete(int id)
        {
            string sql = "DELETE FROM bill_details WHERE id = @1";
            List<object> parameters = new List<object> { id };
            int rowsAffected = DBUtil.executeNonQuery(sql, parameters);
            return rowsAffected > 0;
        }

        /// <summary>
        /// Lấy chi tiết của 1 phiếu, kèm tên đồ uống
        /// </summary>
        public static List<BillDetailDAL> GetByBillId(int billId)
        {
            string sql = "SELECT id, bill_id, drink_id, quantity, price, note, sugar_level, ice_level FROM bill_details WHERE bill_id = @1";
            DataTable dt = DBUtil.queryDataTable(sql, new List<object> { billId });
            List<BillDetailDAL> list = new List<BillDetailDAL>();
            foreach (DataRow row in dt.Rows) list.Add(MapRow(row));
            return list;
        }

        /// <summary>
        /// Xóa toàn bộ chi tiết của phiếu (dùng khi sửa phiếu)
        /// </summary>
        public static bool DeleteByBillId(int billId)
        {
            return DBUtil.executeNonQuery("DELETE FROM bill_details WHERE bill_id = @1", new List<object> { billId }) >= 0;
        }

        /// <summary>
        /// Lấy chi tiết phiếu kèm tên đồ uống (cho màn hình xem/sửa)
        /// </summary>
        public static List<BillDetailInfo> GetInfoByBillId(int billId)
        {
            string sql = "SELECT d.drink_id, dr.name AS drink_name, d.quantity, d.price, d.note, d.sugar_level, d.ice_level FROM bill_details d JOIN drinks dr ON dr.id = d.drink_id WHERE d.bill_id = @1";
            DataTable dt = DBUtil.queryDataTable(sql, new List<object> { billId });
            List<BillDetailInfo> list = new List<BillDetailInfo>();
            foreach (DataRow row in dt.Rows)
            {
                list.Add(new BillDetailInfo
                {
                    DrinkId = Convert.ToInt32(row["drink_id"]),
                    DrinkName = row["drink_name"].ToString(),
                    Quantity = Convert.ToInt32(row["quantity"]),
                    Price = Convert.ToInt32(row["price"]),
                    Note = row["note"] == DBNull.Value ? null : row["note"].ToString(),
                    SugarLevel = row["sugar_level"] == DBNull.Value ? null : Convert.ToInt32(row["sugar_level"]),
                    IceLevel = row["ice_level"] == DBNull.Value ? null : row["ice_level"].ToString()
                });
            }
            return list;
        }
    }

    /// <summary>
    /// Chi tiết phiếu kèm tên đồ uống (hiển thị)
    /// </summary>
    public class BillDetailInfo
    {
        public int DrinkId { get; set; }
        public string? DrinkName { get; set; }
        public int Quantity { get; set; }
        public int Price { get; set; }
        public string? Note { get; set; }
        public int? SugarLevel { get; set; }
        public string? IceLevel { get; set; }
        public int LineTotal => Quantity * Price;
    }
}
