using System.Data;
using NET108_LAB3_NHOM2_SD22301.Utils;

namespace NET108_LAB3_NHOM2_SD22301.DAL
{
    /// <summary>
    /// Lớp truy xuất dữ liệu cho bảng bills (Hóa đơn)
    /// </summary>
    public class BillDAL
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int? CardId { get; set; } // Cho phép NULL
        public string? Code { get; set; }
        public DateTime CreatedAt { get; set; }
        /// <summary>
        /// Tổng tiền khách phải trả = Subtotal - DiscountAmount - PointsUsed * giá trị 1 điểm
        /// </summary>
        public int Total { get; set; }
        public string? Status { get; set; } // PENDING / PAID / CANCELLED
        public string? CancelReason { get; set; }
        public int Subtotal { get; set; } // Tiền trước giảm giá
        public int DiscountAmount { get; set; } // Tiền giảm từ khuyến mãi
        public int PointsUsed { get; set; } // Điểm hội viên đã dùng
        public int PointsEarned { get; set; } // Điểm được cộng khi chốt phiếu
        public string? PaymentMethod { get; set; } // CASH / TRANSFER / CARD, NULL khi chưa thanh toán
        public int? CashReceived { get; set; } // Tiền khách đưa (chỉ tiền mặt)
        public int? MemberId { get; set; } // NULL = khách vãng lai
        public int? PromotionId { get; set; } // Khuyến mãi áp dụng
        public string? StaffName { get; set; } // tên nhân viên lập phiếu (khi join users)
        public int? CardCode { get; set; } // mã thẻ (khi join cards)

        /// <summary>
        /// Chuyển đổi dữ liệu từ DataRow sang đối tượng BillDAL
        /// </summary>
        private static BillDAL MapRow(DataRow row)
        {
            return new BillDAL
            {
                Id = Convert.ToInt32(row["id"]),
                UserId = Convert.ToInt32(row["user_id"]),
                CardId = row["card_id"] == DBNull.Value ? null : Convert.ToInt32(row["card_id"]),
                Code = row["code"] == DBNull.Value ? null : row["code"].ToString(),
                CreatedAt = Convert.ToDateTime(row["created_at"]),
                Total = Convert.ToInt32(row["total"]),
                Status = row["status"] == DBNull.Value ? null : row["status"].ToString(),
                CancelReason = row["cancel_reason"] == DBNull.Value ? null : row["cancel_reason"].ToString(),
                Subtotal = Convert.ToInt32(row["subtotal"]),
                DiscountAmount = Convert.ToInt32(row["discount_amount"]),
                PointsUsed = Convert.ToInt32(row["points_used"]),
                PointsEarned = Convert.ToInt32(row["points_earned"]),
                PaymentMethod = row["payment_method"] == DBNull.Value ? null : row["payment_method"].ToString(),
                CashReceived = row["cash_received"] == DBNull.Value ? null : Convert.ToInt32(row["cash_received"]),
                MemberId = row["member_id"] == DBNull.Value ? null : Convert.ToInt32(row["member_id"]),
                PromotionId = row["promotion_id"] == DBNull.Value ? null : Convert.ToInt32(row["promotion_id"])
            };
        }

        /// <summary>
        /// Lấy toàn bộ danh sách hóa đơn
        /// </summary>
        public static List<BillDAL> GetAll()
        {
            string sql = "SELECT id, user_id, card_id, code, created_at, total, status, cancel_reason, subtotal, discount_amount, points_used, points_earned, payment_method, cash_received, member_id, promotion_id FROM bills";
            DataTable dt = DBUtil.queryDataTable(sql, null);
            List<BillDAL> list = new List<BillDAL>();
            foreach (DataRow row in dt.Rows)
            {
                list.Add(MapRow(row));
            }
            return list;
        }

        /// <summary>
        /// Lấy thông tin hóa đơn theo Id
        /// </summary>
        public static BillDAL? GetById(int id)
        {
            string sql = "SELECT id, user_id, card_id, code, created_at, total, status, cancel_reason, subtotal, discount_amount, points_used, points_earned, payment_method, cash_received, member_id, promotion_id FROM bills WHERE id = @1";
            List<object> parameters = new List<object> { id };
            DataTable dt = DBUtil.queryDataTable(sql, parameters);
            if (dt.Rows.Count > 0)
            {
                return MapRow(dt.Rows[0]);
            }
            return null;
        }

        /// <summary>
        /// Thêm mới hóa đơn vào CSDL và trả về Id vừa tạo
        /// </summary>
        public int Insert()
        {
            string sql = "INSERT INTO bills (user_id, card_id, code, created_at, total, status, cancel_reason, subtotal, discount_amount, points_used, points_earned, payment_method, cash_received, member_id, promotion_id) VALUES (@1, @2, @3, @4, @5, @6, @7, @8, @9, @10, @11, @12, @13, @14, @15); SELECT SCOPE_IDENTITY();";
            List<object> parameters = new List<object>
            {
                UserId,
                CardId ?? (object)DBNull.Value,
                Code ?? (object)DBNull.Value,
                CreatedAt,
                Total,
                Status ?? (object)DBNull.Value,
                CancelReason ?? (object)DBNull.Value,
                Subtotal,
                DiscountAmount,
                PointsUsed,
                PointsEarned,
                PaymentMethod ?? (object)DBNull.Value,
                CashReceived ?? (object)DBNull.Value,
                MemberId ?? (object)DBNull.Value,
                PromotionId ?? (object)DBNull.Value
            };
            object? result = DBUtil.executeScalar(sql, parameters);
            this.Id = result != null ? Convert.ToInt32(result) : 0;
            return this.Id;
        }

        /// <summary>
        /// Cập nhật thông tin hóa đơn theo Id
        /// </summary>
        public bool Update()
        {
            string sql = "UPDATE bills SET user_id = @1, card_id = @2, code = @3, created_at = @4, total = @5, status = @6, cancel_reason = @7, subtotal = @8, discount_amount = @9, points_used = @10, points_earned = @11, payment_method = @12, cash_received = @13, member_id = @14, promotion_id = @15 WHERE id = @16";
            List<object> parameters = new List<object>
            {
                UserId,
                CardId ?? (object)DBNull.Value,
                Code ?? (object)DBNull.Value,
                CreatedAt,
                Total,
                Status ?? (object)DBNull.Value,
                CancelReason ?? (object)DBNull.Value,
                Subtotal,
                DiscountAmount,
                PointsUsed,
                PointsEarned,
                PaymentMethod ?? (object)DBNull.Value,
                CashReceived ?? (object)DBNull.Value,
                MemberId ?? (object)DBNull.Value,
                PromotionId ?? (object)DBNull.Value,
                Id
            };
            int rowsAffected = DBUtil.executeNonQuery(sql, parameters);
            return rowsAffected > 0;
        }

        /// <summary>
        /// Xóa hóa đơn theo Id
        /// </summary>
        public static bool Delete(int id)
        {
            string sql = "DELETE FROM bills WHERE id = @1";
            List<object> parameters = new List<object> { id };
            int rowsAffected = DBUtil.executeNonQuery(sql, parameters);
            return rowsAffected > 0;
        }

        /// <summary>
        /// Lấy phiếu theo mã (vd: HD001)
        /// </summary>
        public static BillDAL? GetByCode(string code)
        {
            string sql = "SELECT id, user_id, card_id, code, created_at, total, status, cancel_reason, subtotal, discount_amount, points_used, points_earned, payment_method, cash_received, member_id, promotion_id FROM bills WHERE code = @1";
            DataTable dt = DBUtil.queryDataTable(sql, new List<object> { code });
            return dt.Rows.Count > 0 ? MapRow(dt.Rows[0]) : null;
        }

        /// <summary>
        /// Tìm kiếm hóa đơn (dùng chung cho "Hóa đơn của tôi" và admin).
        /// userId: lọc theo nhân viên lập (null = tất cả); chỉPaid: chỉ lấy PAID.
        /// </summary>
        public static List<BillDAL> Search(DateTime? from, DateTime? to, int? userId, int? minTotal, int? maxTotal, string? status, string? code, bool onlyPaid = false)
        {
            string sql = @"SELECT b.id, b.user_id, b.card_id, b.code, b.created_at, b.total, b.status, b.cancel_reason,
                b.subtotal, b.discount_amount, b.points_used, b.points_earned, b.payment_method, b.cash_received, b.member_id, b.promotion_id,
                u.full_name AS staff_name, c.code AS card_code
                FROM bills b
                LEFT JOIN users u ON u.id = b.user_id
                LEFT JOIN cards c ON c.id = b.card_id
                WHERE (@1 IS NULL OR b.created_at >= @1)
                  AND (@2 IS NULL OR b.created_at < DATEADD(day, 1, @2))
                  AND (@3 IS NULL OR b.user_id = @3)
                  AND (@4 IS NULL OR b.total >= @4)
                  AND (@5 IS NULL OR b.total <= @5)
                  AND (@6 IS NULL OR b.status = @6)
                  AND (@7 IS NULL OR b.code LIKE '%' + @7 + '%')
                  AND (@8 = 0 OR b.status = 'PAID')
                ORDER BY b.created_at DESC, b.id DESC";
            List<object> ps = new List<object>
            {
                (object?)from ?? DBNull.Value,
                (object?)to ?? DBNull.Value,
                (object?)userId ?? DBNull.Value,
                (object?)minTotal ?? DBNull.Value,
                (object?)maxTotal ?? DBNull.Value,
                (object?)status ?? DBNull.Value,
                (object?)code ?? DBNull.Value,
                onlyPaid ? 1 : 0
            };
            DataTable dt = DBUtil.queryDataTable(sql, ps);
            List<BillDAL> list = new List<BillDAL>();
            foreach (DataRow row in dt.Rows)
            {
                var b = MapRow(row);
                b.StaffName = row["staff_name"] == DBNull.Value ? null : row["staff_name"].ToString();
                b.CardCode = row["card_code"] == DBNull.Value ? null : Convert.ToInt32(row["card_code"]);
                list.Add(b);
            }
            return list;
        }

        /// <summary>
        /// Tạo phiếu + chi tiết trong 1 transaction. Trả về Id phiếu (0 nếu lỗi)
        /// </summary>
        public static int CreateWithDetails(BillDAL bill, List<BillDetailDAL> details)
        {
            using (var conn = new Microsoft.Data.SqlClient.SqlConnection(DBUtil.connString))
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        using (var cmd = new Microsoft.Data.SqlClient.SqlCommand(
                            "INSERT INTO bills (user_id, card_id, code, created_at, total, status, cancel_reason, subtotal, discount_amount, points_used, points_earned, payment_method, cash_received, member_id, promotion_id) VALUES (@1,@2,@3,@4,@5,@6,@7,@8,@9,@10,@11,@12,@13,@14,@15); SELECT SCOPE_IDENTITY();", conn, tx))
                        {
                            DBUtil.AddParameters(cmd, new List<object>
                            {
                                bill.UserId, bill.CardId ?? (object)DBNull.Value, bill.Code, bill.CreatedAt, bill.Total,
                                bill.Status, bill.CancelReason ?? (object)DBNull.Value, bill.Subtotal, bill.DiscountAmount,
                                bill.PointsUsed, bill.PointsEarned, bill.PaymentMethod ?? (object)DBNull.Value,
                                bill.CashReceived ?? (object)DBNull.Value, bill.MemberId ?? (object)DBNull.Value, bill.PromotionId ?? (object)DBNull.Value
                            });
                            bill.Id = Convert.ToInt32(cmd.ExecuteScalar());
                        }
                        foreach (var d in details)
                        {
                            d.BillId = bill.Id;
                            using (var cmd = new Microsoft.Data.SqlClient.SqlCommand(
                                "INSERT INTO bill_details (bill_id, drink_id, quantity, price, note) VALUES (@1,@2,@3,@4,@5)", conn, tx))
                            {
                                DBUtil.AddParameters(cmd, new List<object> { d.BillId, d.DrinkId, d.Quantity, d.Price, d.Note ?? (object)DBNull.Value });
                                cmd.ExecuteNonQuery();
                            }
                        }
                        tx.Commit();
                        return bill.Id;
                    }
                    catch
                    {
                        tx.Rollback();
                        return 0;
                    }
                }
            }
        }

        /// <summary>
        /// Cập nhật phiếu + thay toàn bộ chi tiết trong 1 transaction
        /// </summary>
        public static bool UpdateWithDetails(BillDAL bill, List<BillDetailDAL> details)
        {
            using (var conn = new Microsoft.Data.SqlClient.SqlConnection(DBUtil.connString))
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        using (var cmd = new Microsoft.Data.SqlClient.SqlCommand(
                            "UPDATE bills SET card_id=@1, total=@2, status=@3 WHERE id=@4", conn, tx))
                        {
                            DBUtil.AddParameters(cmd, new List<object> { bill.CardId ?? (object)DBNull.Value, bill.Total, bill.Status, bill.Id });
                            cmd.ExecuteNonQuery();
                        }
                        using (var cmd = new Microsoft.Data.SqlClient.SqlCommand("DELETE FROM bill_details WHERE bill_id=@1", conn, tx))
                        {
                            DBUtil.AddParameters(cmd, new List<object> { bill.Id });
                            cmd.ExecuteNonQuery();
                        }
                        foreach (var d in details)
                        {
                            d.BillId = bill.Id;
                            using (var cmd = new Microsoft.Data.SqlClient.SqlCommand(
                                "INSERT INTO bill_details (bill_id, drink_id, quantity, price, note) VALUES (@1,@2,@3,@4,@5)", conn, tx))
                            {
                                DBUtil.AddParameters(cmd, new List<object> { d.BillId, d.DrinkId, d.Quantity, d.Price, d.Note ?? (object)DBNull.Value });
                                cmd.ExecuteNonQuery();
                            }
                        }
                        tx.Commit();
                        return true;
                    }
                    catch
                    {
                        tx.Rollback();
                        return false;
                    }
                }
            }
        }

        /// <summary>
        /// Lấy mã phiếu kế tiếp dạng HDxxxxxx
        /// </summary>
        public static string NextCode()
        {
            object? r = DBUtil.executeScalar("SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(code, 3, 6) AS INT)), 0) FROM bills WHERE code LIKE 'HD%'", null);
            return "HD" + (Convert.ToInt32(r) + 1).ToString("D6");
        }

        /// <summary>
        /// Cập nhật trạng thái phiếu (dùng cho hủy / thanh toán / điều chỉnh)
        /// </summary>
        public static bool UpdateStatus(int id, string status, string? cancelReason = null, string? paymentMethod = null, int? cashReceived = null)
        {
            int rows = DBUtil.executeNonQuery(
                "UPDATE bills SET status = @1, cancel_reason = @2, payment_method = ISNULL(@3, payment_method), cash_received = ISNULL(@4, cash_received) WHERE id = @5",
                new List<object> { status, (object?)cancelReason ?? DBNull.Value, (object?)paymentMethod ?? DBNull.Value, (object?)cashReceived ?? DBNull.Value, id });
            return rows > 0;
        }
    }
}
