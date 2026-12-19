using System.Data;
using Microsoft.Data.SqlClient;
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
            string sql = @"SELECT b.id, b.user_id, b.card_id, b.code, b.created_at, b.total, b.status, b.cancel_reason,
                b.subtotal, b.discount_amount, b.points_used, b.points_earned, b.payment_method, b.cash_received, b.member_id, b.promotion_id,
                c.code AS card_code
                FROM bills b
                LEFT JOIN cards c ON c.id = b.card_id
                WHERE b.id = @1";
            List<object> parameters = new List<object> { id };
            DataTable dt = DBUtil.queryDataTable(sql, parameters);
            if (dt.Rows.Count > 0)
            {
                var b = MapRow(dt.Rows[0]);
                b.CardCode = dt.Rows[0]["card_code"] == DBNull.Value ? null : Convert.ToInt32(dt.Rows[0]["card_code"]);
                return b;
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
        public static List<BillDAL> Search(DateTime? from, DateTime? to, int? userId, int? minTotal, int? maxTotal, string? status, string? code, bool onlyPaid = false, int? memberId = null)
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
                  AND (@9 IS NULL OR b.member_id = @9)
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
                onlyPaid ? 1 : 0,
                (object?)memberId ?? DBNull.Value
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
        public static int CreateWithDetails(BillDAL bill, List<BillDetailDAL> details) =>
            CreateWithDetails(bill, details, out _);

        /// <summary>
        /// Tạo phiếu + chi tiết trong 1 transaction (sinh mã an toàn đồng thời, thử lại tối đa 3 lần khi trùng mã).
        /// Trả về Id phiếu (0 nếu lỗi) và mã lỗi qua errorCode.
        /// </summary>
        public static int CreateWithDetails(BillDAL bill, List<BillDetailDAL> details, out string? errorCode)
        {
            errorCode = null;
            for (int attempt = 1; attempt <= 3; attempt++)
            {
                using (var conn = new SqlConnection(DBUtil.connString))
                {
                    conn.Open();
                    using (var tx = conn.BeginTransaction())
                    {
                        try
                        {
                            bill.Code = NextCodeInTx(conn, tx);
                            using (var cmd = new SqlCommand(
                                "INSERT INTO bills (user_id, card_id, code, created_at, total, status, cancel_reason, subtotal, discount_amount, points_used, points_earned, payment_method, cash_received, member_id, promotion_id) VALUES (@1,@2,@3,@4,@5,@6,@7,@8,@9,@10,@11,@12,@13,@14,@15); SELECT SCOPE_IDENTITY();", conn, tx))
                            {
                                DBUtil.AddParameters(cmd, new List<object>
                                {
                                    bill.UserId, bill.CardId ?? (object)DBNull.Value, bill.Code, bill.CreatedAt, bill.Total,
                                    bill.Status ?? "PENDING", bill.CancelReason ?? (object)DBNull.Value, bill.Subtotal, bill.DiscountAmount,
                                    bill.PointsUsed, bill.PointsEarned, bill.PaymentMethod ?? (object)DBNull.Value,
                                    bill.CashReceived ?? (object)DBNull.Value, bill.MemberId ?? (object)DBNull.Value, bill.PromotionId ?? (object)DBNull.Value
                                });
                                bill.Id = Convert.ToInt32(cmd.ExecuteScalar());
                            }
                            foreach (var d in details)
                            {
                                d.BillId = bill.Id;
                                using (var cmd = new SqlCommand(
                                    "INSERT INTO bill_details (bill_id, drink_id, quantity, price, note, sugar_level, ice_level) VALUES (@1,@2,@3,@4,@5,@6,@7)", conn, tx))
                                {
                                    DBUtil.AddParameters(cmd, new List<object> { d.BillId, d.DrinkId, d.Quantity, d.Price, d.Note ?? (object)DBNull.Value, d.SugarLevel ?? (object)DBNull.Value, d.IceLevel ?? (object)DBNull.Value });
                                    cmd.ExecuteNonQuery();
                                }
                            }
                            if (bill.Status == "PAID") ApplyPointsPaid(conn, tx, bill);
                            tx.Commit();
                            return bill.Id;
                        }
                        catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
                        {
                            try { tx.Rollback(); } catch { }
                            errorCode = "DUPLICATE";
                            if (attempt < 3) continue;
                            return 0;
                        }
                        catch (InvalidOperationException ex)
                        {
                            try { tx.Rollback(); } catch { }
                            errorCode = ex.Message; // POINTS / MEMBER
                            return 0;
                        }
                        catch
                        {
                            try { tx.Rollback(); } catch { }
                            errorCode = "DB_ERROR";
                            return 0;
                        }
                    }
                }
            }
            return 0;
        }

        private static string NextCodeInTx(SqlConnection conn, SqlTransaction tx)
        {
            using (var cmd = new SqlCommand("SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(code, 3, 6) AS INT)), 0) FROM bills WITH (UPDLOCK, HOLDLOCK) WHERE code LIKE 'HD%'", conn, tx))
            {
                object? r = cmd.ExecuteScalar();
                return "HD" + (Convert.ToInt32(r) + 1).ToString("D6");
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
                        using (var cmdChk = new SqlCommand("SELECT status FROM bills WITH (UPDLOCK, HOLDLOCK) WHERE id=@1", conn, tx))
                        {
                            cmdChk.Parameters.AddWithValue("@1", bill.Id);
                            var st = cmdChk.ExecuteScalar()?.ToString();
                            if (st != "PENDING") { tx.Rollback(); return false; }
                        }
                        using (var cmd = new Microsoft.Data.SqlClient.SqlCommand(
                            "UPDATE bills SET card_id=@1, member_id=@2, promotion_id=@3, subtotal=@4, discount_amount=@5, points_used=@6, points_earned=0, total=@7, status='PENDING' WHERE id=@8 AND status='PENDING'", conn, tx))
                        {
                            DBUtil.AddParameters(cmd, new List<object>
                            {
                                bill.CardId ?? (object)DBNull.Value,
                                bill.MemberId ?? (object)DBNull.Value,
                                bill.PromotionId ?? (object)DBNull.Value,
                                bill.Subtotal,
                                bill.DiscountAmount,
                                bill.PointsUsed,
                                bill.Total,
                                bill.Id
                            });
                            if (cmd.ExecuteNonQuery() != 1) { tx.Rollback(); return false; }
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
                                "INSERT INTO bill_details (bill_id, drink_id, quantity, price, note, sugar_level, ice_level) VALUES (@1,@2,@3,@4,@5,@6,@7)", conn, tx))
                            {
                                DBUtil.AddParameters(cmd, new List<object> { d.BillId, d.DrinkId, d.Quantity, d.Price, d.Note ?? (object)DBNull.Value, d.SugarLevel ?? (object)DBNull.Value, d.IceLevel ?? (object)DBNull.Value });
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
        /// Thanh toán phiếu PENDING -> PAID trong 1 transaction (kèm trừ/cộng điểm hội viên)
        /// Trả về: true = OK, false = lỗi trạng thái, "POINTS" = điểm không đủ
        /// </summary>
        public static string CompletePayment(int billId, string paymentMethod, int? cashReceived)
        {
            using (var conn = new SqlConnection(DBUtil.connString))
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        var bill = LoadInTx(conn, tx, billId);
                        if (bill == null || bill.Status != "PENDING") { tx.Rollback(); return "STATUS"; }
                        // Chuyển trạng thái nguyên tử trước khi cộng/trừ điểm
                        using (var cmd = new SqlCommand("UPDATE bills SET status='PAID', payment_method=@1, cash_received=@2 WHERE id=@3 AND status='PENDING'", conn, tx))
                        {
                            DBUtil.AddParameters(cmd, new List<object> { paymentMethod, (object?)cashReceived ?? DBNull.Value, billId });
                            if (cmd.ExecuteNonQuery() != 1) { tx.Rollback(); return "STATUS"; }
                        }
                        if (bill.MemberId.HasValue)
                        {
                            string? err = ApplyPointsPaidWithCheck(conn, tx, bill);
                            if (err != null) { tx.Rollback(); return err; }
                            using (var cmd = new SqlCommand("UPDATE bills SET points_earned=@1 WHERE id=@2", conn, tx))
                            {
                                DBUtil.AddParameters(cmd, new List<object> { bill.PointsEarned, billId });
                                cmd.ExecuteNonQuery();
                            }
                        }
                        tx.Commit();
                        return "OK";
                    }
                    catch { tx.Rollback(); return "ERROR"; }
                }
            }
        }

        /// <summary>
        /// Hủy phiếu + hoàn/thu hồi điểm hội viên trong 1 transaction
        /// </summary>
        public static bool CancelWithPoints(int billId, string reason)
        {
            using (var conn = new SqlConnection(DBUtil.connString))
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        var bill = LoadInTx(conn, tx, billId);
                        if (bill == null || bill.Status == "CANCELLED") { tx.Rollback(); return false; }
                        string oldStatus = bill.Status ?? "";
                        using (var cmd = new SqlCommand("UPDATE bills SET status='CANCELLED', cancel_reason=@1 WHERE id=@2 AND status=@3 AND status <> 'CANCELLED'", conn, tx))
                        {
                            DBUtil.AddParameters(cmd, new List<object> { reason, billId, oldStatus });
                            if (cmd.ExecuteNonQuery() != 1) { tx.Rollback(); return false; }
                        }
                        if (bill.MemberId.HasValue && oldStatus == "PAID")
                        {
                            // Hoàn điểm đã dùng (+), thu hồi điểm đã cộng (-, không để <0)
                            int refund = bill.PointsUsed;
                            int clawback = Math.Min(bill.PointsEarned, bill.MemberPoints + refund);
                            if (refund > 0)
                                InsertPointTx(conn, tx, bill.MemberId.Value, billId, refund, "REVERSE", $"Hoàn điểm đã dùng do hủy hóa đơn {bill.Code}");
                            if (clawback > 0)
                                InsertPointTx(conn, tx, bill.MemberId.Value, billId, -clawback, "REVERSE", $"Thu hồi điểm đã tích do hủy hóa đơn {bill.Code}");
                            using (var cmd = new SqlCommand("UPDATE members SET points = points + @1, total_spent = CASE WHEN total_spent - @2 < 0 THEN 0 ELSE total_spent - @2 END WHERE id = @3", conn, tx))
                            {
                                DBUtil.AddParameters(cmd, new List<object> { refund - clawback, bill.Total, bill.MemberId.Value });
                                cmd.ExecuteNonQuery();
                            }
                        }
                        tx.Commit();
                        return true;
                    }
                    catch { tx.Rollback(); return false; }
                }
            }
        }

        private static BillDAL? LoadInTx(SqlConnection conn, SqlTransaction tx, int billId)
        {
            using (var cmd = new SqlCommand("SELECT id, user_id, card_id, code, created_at, total, status, cancel_reason, subtotal, discount_amount, points_used, points_earned, payment_method, cash_received, member_id, promotion_id FROM bills WITH (UPDLOCK, HOLDLOCK) WHERE id=@1", conn, tx))
            {
                cmd.Parameters.AddWithValue("@1", billId);
                BillDAL? b = null;
                int? memberId = null;
                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read()) return null;
                    memberId = r["member_id"] == DBNull.Value ? null : Convert.ToInt32(r["member_id"]);
                    b = new BillDAL
                    {
                        Id = Convert.ToInt32(r["id"]), UserId = Convert.ToInt32(r["user_id"]),
                        CardId = r["card_id"] == DBNull.Value ? null : Convert.ToInt32(r["card_id"]),
                        Code = r["code"].ToString(), CreatedAt = Convert.ToDateTime(r["created_at"]),
                        Total = Convert.ToInt32(r["total"]), Status = r["status"].ToString(),
                        Subtotal = Convert.ToInt32(r["subtotal"]), DiscountAmount = Convert.ToInt32(r["discount_amount"]),
                        PointsUsed = Convert.ToInt32(r["points_used"]), PointsEarned = Convert.ToInt32(r["points_earned"]),
                        MemberId = memberId
                    };
                }
                if (memberId.HasValue)
                {
                    using (var cmd2 = new SqlCommand("SELECT points FROM members WITH (UPDLOCK, HOLDLOCK) WHERE id=@1", conn, tx))
                    {
                        cmd2.Parameters.AddWithValue("@1", memberId.Value);
                        b!.MemberPoints = Convert.ToInt32(cmd2.ExecuteScalar());
                    }
                }
                return b;
            }
        }

        private static void InsertPointTx(SqlConnection conn, SqlTransaction tx, int memberId, int billId, int points, string type, string note)
        {
            using (var cmd = new SqlCommand("INSERT INTO point_transactions (member_id, bill_id, points, type, note) VALUES (@1,@2,@3,@4,@5)", conn, tx))
            {
                DBUtil.AddParameters(cmd, new List<object> { memberId, billId, points, type, note });
                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Trừ điểm đã dùng + cộng điểm tích lũy khi phiếu chuyển PAID (trong transaction có sẵn)
        /// Trả về null nếu OK, "POINTS" nếu điểm không đủ, "MEMBER" nếu hội viên lỗi
        /// </summary>
        private static string? ApplyPointsPaidWithCheck(SqlConnection conn, SqlTransaction tx, BillDAL bill)
        {
            // đọc rule hiện hành
            int spendPerPoint = 10000, pointValue = 1000;
            using (var cmd = new SqlCommand("SELECT TOP 1 spend_per_point, point_value FROM point_rules ORDER BY id", conn, tx))
            using (var r = cmd.ExecuteReader())
            {
                if (r.Read()) { spendPerPoint = Convert.ToInt32(r["spend_per_point"]); pointValue = Convert.ToInt32(r["point_value"]); }
            }
            // kiểm tra hội viên active (khóa dòng members tránh race condition)
            using (var cmd = new SqlCommand("SELECT active FROM members WITH (UPDLOCK, HOLDLOCK) WHERE id=@1", conn, tx))
            {
                cmd.Parameters.AddWithValue("@1", bill.MemberId!.Value);
                object? act = cmd.ExecuteScalar();
                if (act == null || act == DBNull.Value || !Convert.ToBoolean(act)) return "MEMBER";
            }
            int earned = bill.Total / spendPerPoint;
            bill.PointsEarned = earned;
            // trừ điểm đã dùng (không để âm) + cộng điểm mới + cộng total_spent trong 1 lệnh
            using (var cmd = new SqlCommand("UPDATE members SET points = points - @1 + @2, total_spent = total_spent + @3 WHERE id = @4 AND points >= @1", conn, tx))
            {
                DBUtil.AddParameters(cmd, new List<object> { bill.PointsUsed, earned, bill.Total, bill.MemberId.Value });
                if (cmd.ExecuteNonQuery() == 0) return "POINTS";
            }
            if (bill.PointsUsed > 0)
                InsertPointTx(conn, tx, bill.MemberId.Value, bill.Id, -bill.PointsUsed, "REDEEM", $"Dùng {bill.PointsUsed} điểm cho hóa đơn {bill.Code}");
            if (earned > 0)
                InsertPointTx(conn, tx, bill.MemberId.Value, bill.Id, earned, "EARN", $"Tích điểm hóa đơn {bill.Code}");
            return null;
        }

        /// <summary>
        /// Wrapper cho CreateWithDetails: áp điểm khi PAID (bill đã insert trong tx)
        /// </summary>
        private static void ApplyPointsPaid(SqlConnection conn, SqlTransaction tx, BillDAL bill)
        {
            if (!bill.MemberId.HasValue) return;
            string? err = ApplyPointsPaidWithCheck(conn, tx, bill);
            if (err != null) throw new InvalidOperationException(err);
            // cập nhật lại points_earned trên bills
            using (var cmd = new SqlCommand("UPDATE bills SET points_earned=@1 WHERE id=@2", conn, tx))
            {
                DBUtil.AddParameters(cmd, new List<object> { bill.PointsEarned, bill.Id });
                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Điểm hiện tại của hội viên (đọc ngoài transaction)
        /// </summary>
        public int MemberPoints { get; set; }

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

        public class BillAdjustmentInfo
        {
            public int Id { get; set; }
            public int BillId { get; set; }
            public string? OldMethod { get; set; }
            public string NewMethod { get; set; } = "";
            public string Reason { get; set; } = "";
            public string? StaffName { get; set; }
            public DateTime AdjustedAt { get; set; }
        }

        public static List<BillAdjustmentInfo> GetAdjustments(int billId)
        {
            var list = new List<BillAdjustmentInfo>();
            DataTable dt;
            try
            {
                dt = DBUtil.queryDataTable(
                    @"SELECT a.id, a.bill_id, a.old_payment_method, a.new_payment_method, a.reason, a.adjusted_at, u.full_name AS staff_name
                      FROM bill_adjustments a LEFT JOIN users u ON u.id = a.adjusted_by
                      WHERE a.bill_id = @1 ORDER BY a.adjusted_at DESC, a.id DESC",
                    new List<object> { billId });
            }
            catch (SqlException)
            {
                // Bảng bill_adjustments chưa tồn tại hoặc lỗi DB: không làm sập trang chi tiết
                return list;
            }
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new BillAdjustmentInfo
                {
                    Id = Convert.ToInt32(r["id"]),
                    BillId = Convert.ToInt32(r["bill_id"]),
                    OldMethod = r["old_payment_method"] == DBNull.Value ? null : r["old_payment_method"].ToString(),
                    NewMethod = r["new_payment_method"].ToString() ?? "",
                    Reason = r["reason"].ToString() ?? "",
                    StaffName = r["staff_name"] == DBNull.Value ? null : r["staff_name"].ToString(),
                    AdjustedAt = Convert.ToDateTime(r["adjusted_at"])
                });
            }
            return list;
        }

        /// <summary>
        /// Điều chỉnh phương thức thanh toán an toàn (khóa dòng, không ghi đè cancel_reason, lưu lịch sử vào bill_adjustments)
        /// </summary>
        public static bool AdjustPaymentMethod(int billId, string newMethod, int? cashReceived, string reason, int adjustedBy, out string? error)
        {
            error = null;
            using (var conn = new SqlConnection(DBUtil.connString))
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        var bill = LoadInTx(conn, tx, billId);
                        if (bill == null) { tx.Rollback(); error = "Không tìm thấy hóa đơn"; return false; }
                        if (bill.Status != "PAID") { tx.Rollback(); error = "Chỉ được điều chỉnh hóa đơn đã thanh toán"; return false; }

                        string? oldMethod = null;
                        using (var cmdOld = new SqlCommand("SELECT payment_method FROM bills WHERE id=@1", conn, tx))
                        {
                            cmdOld.Parameters.AddWithValue("@1", billId);
                            var o = cmdOld.ExecuteScalar();
                            oldMethod = o == null || o == DBNull.Value ? null : o.ToString();
                        }

                        if (newMethod == "CASH" && (!cashReceived.HasValue || cashReceived.Value < bill.Total))
                        {
                            tx.Rollback();
                            error = "Tiền khách đưa phải lớn hơn hoặc bằng tổng tiền hóa đơn";
                            return false;
                        }
                        int? finalCash = newMethod == "CASH" ? cashReceived : null;

                        using (var cmd = new SqlCommand("UPDATE bills SET payment_method=@1, cash_received=@2 WHERE id=@3 AND status='PAID'", conn, tx))
                        {
                            DBUtil.AddParameters(cmd, new List<object> { newMethod, (object?)finalCash ?? DBNull.Value, billId });
                            if (cmd.ExecuteNonQuery() != 1) { tx.Rollback(); error = "Hóa đơn đã thay đổi trạng thái"; return false; }
                        }

                        using (var cmdLog = new SqlCommand(
                            "INSERT INTO bill_adjustments (bill_id, old_payment_method, new_payment_method, reason, adjusted_by) VALUES (@1,@2,@3,@4,@5)", conn, tx))
                        {
                            DBUtil.AddParameters(cmdLog, new List<object> { billId, (object?)oldMethod ?? DBNull.Value, newMethod, reason, adjustedBy });
                            cmdLog.ExecuteNonQuery();
                        }

                        tx.Commit();
                        return true;
                    }
                    catch (SqlException ex)
                    {
                        try { tx.Rollback(); } catch { }
                        error = ex.Number is 208 or 207 or 2812
                            ? "Chức năng điều chỉnh chưa sẵn sàng (thiếu bảng lịch sử), vui lòng liên hệ quản trị"
                            : "Điều chỉnh thất bại do lỗi hệ thống, vui lòng thử lại";
                        return false;
                    }
                    catch
                    {
                        try { tx.Rollback(); } catch { }
                        error = "Điều chỉnh thất bại";
                        return false;
                    }
                }
            }
        }

        // ===== Thống kê nhanh cho dashboard nhân viên =====

        public static int CountByMember(int memberId)
        {
            object? r = DBUtil.executeScalar("SELECT COUNT(*) FROM bills WHERE member_id=@1", new List<object> { memberId });
            return r == null ? 0 : Convert.ToInt32(r);
        }

        /// <summary>Số phiếu của 1 nhân viên trong ngày (null status = mọi trạng thái)</summary>
        public static int CountByUserDate(int userId, DateTime date, string? status = null)
        {
            object? r = DBUtil.executeScalar(
                "SELECT COUNT(*) FROM bills WHERE user_id=@1 AND CAST(created_at AS date)=@2 AND (@3 IS NULL OR status=@3)",
                new List<object> { userId, date, (object?)status ?? DBNull.Value });
            return r == null ? 0 : Convert.ToInt32(r);
        }

        /// <summary>Tổng doanh thu PAID của 1 nhân viên trong ngày</summary>
        public static int RevenueByUserDate(int userId, DateTime date)
        {
            object? r = DBUtil.executeScalar(
                "SELECT ISNULL(SUM(total),0) FROM bills WHERE user_id=@1 AND CAST(created_at AS date)=@2 AND status='PAID'",
                new List<object> { userId, date });
            return r == null ? 0 : Convert.ToInt32(r);
        }

        /// <summary>Số phiếu PENDING đang chờ thanh toán của 1 nhân viên</summary>
        public static int CountPendingByUser(int userId)
        {
            object? r = DBUtil.executeScalar(
                "SELECT COUNT(*) FROM bills WHERE user_id=@1 AND status='PENDING'",
                new List<object> { userId });
            return r == null ? 0 : Convert.ToInt32(r);
        }

        /// <summary>Thống kê 7 ngày gần nhất: (ngày, số phiếu, doanh thu PAID) của 1 nhân viên</summary>
        public static List<(DateTime Day, int Count, int Revenue)> DailyStats7(int userId)
        {
            DataTable dt = DBUtil.queryDataTable(
                @"SELECT CAST(created_at AS date) AS d, COUNT(*) AS c,
                    ISNULL(SUM(CASE WHEN status='PAID' THEN total ELSE 0 END),0) AS rev
                  FROM bills
                  WHERE user_id=@1 AND created_at >= DATEADD(day,-6,CAST(GETDATE() AS date))
                  GROUP BY CAST(created_at AS date)",
                new List<object> { userId });
            List<(DateTime, int, int)> list = new List<(DateTime, int, int)>();
            foreach (DataRow row in dt.Rows)
                list.Add((Convert.ToDateTime(row["d"]), Convert.ToInt32(row["c"]), Convert.ToInt32(row["rev"])));
            return list;
        }

        // ===== Thống kê cho dashboard quản lý =====

        /// <summary>Số phiếu toàn hệ thống trong ngày (null date = mọi ngày; null status = mọi trạng thái)</summary>
        public static int CountBills(DateTime? date, string? status = null)
        {
            object? r = DBUtil.executeScalar(
                "SELECT COUNT(*) FROM bills WHERE (@1 IS NULL OR CAST(created_at AS date)=@1) AND (@2 IS NULL OR status=@2)",
                new List<object> { (object?)date ?? DBNull.Value, (object?)status ?? DBNull.Value });
            return r == null ? 0 : Convert.ToInt32(r);
        }

        /// <summary>Doanh thu PAID toàn hệ thống trong ngày</summary>
        public static int RevenueByDate(DateTime date)
        {
            object? r = DBUtil.executeScalar(
                "SELECT ISNULL(SUM(total),0) FROM bills WHERE CAST(created_at AS date)=@1 AND status='PAID'",
                new List<object> { date });
            return r == null ? 0 : Convert.ToInt32(r);
        }

        /// <summary>Doanh thu PAID theo ngày trong N ngày gần nhất</summary>
        public static List<(DateTime Day, int Revenue)> DailyRevenue(int days)
        {
            DataTable dt = DBUtil.queryDataTable(
                $@"SELECT CAST(created_at AS date) AS d, SUM(total) AS rev FROM bills
                  WHERE status='PAID' AND created_at >= DATEADD(day,-{days - 1},CAST(GETDATE() AS date))
                  GROUP BY CAST(created_at AS date) ORDER BY d",
                null);
            List<(DateTime, int)> list = new List<(DateTime, int)>();
            foreach (DataRow row in dt.Rows)
                list.Add((Convert.ToDateTime(row["d"]), Convert.ToInt32(row["rev"])));
            return list;
        }

        /// <summary>Số hóa đơn và số phiếu chờ theo ngày trong N ngày gần nhất</summary>
        public static List<(DateTime Day, int TotalCount, int PendingCount)> DailyCounts(int days)
        {
            DataTable dt = DBUtil.queryDataTable(
                $@"SELECT CAST(created_at AS date) AS d, COUNT(*) AS total_c,
                    ISNULL(SUM(CASE WHEN status='PENDING' THEN 1 ELSE 0 END), 0) AS pending_c
                  FROM bills
                  WHERE created_at >= DATEADD(day,-{days - 1},CAST(GETDATE() AS date))
                  GROUP BY CAST(created_at AS date) ORDER BY d",
                null);
            var list = new List<(DateTime, int, int)>();
            foreach (DataRow row in dt.Rows)
                list.Add((Convert.ToDateTime(row["d"]), Convert.ToInt32(row["total_c"]), Convert.ToInt32(row["pending_c"])));
            return list;
        }

        /// <summary>Đếm phiếu theo trạng thái (PAID/PENDING/CANCELLED)</summary>
        public static Dictionary<string, int> StatusCounts()
        {
            DataTable dt = DBUtil.queryDataTable("SELECT status, COUNT(*) AS c FROM bills GROUP BY status", null);
            var d = new Dictionary<string, int>();
            foreach (DataRow row in dt.Rows)
                d[row["status"].ToString() ?? ""] = Convert.ToInt32(row["c"]);
            return d;
        }

        /// <summary>Top món bán chạy N ngày gần nhất (chỉ phiếu PAID): (tên, số lượng)</summary>
        public static List<(string Name, int Qty)> TopDrinks(int days)
        {
            DataTable dt = DBUtil.queryDataTable(
                $@"SELECT TOP 5 d.name, SUM(bd.quantity) AS qty
                  FROM bill_details bd
                  JOIN bills b ON b.id = bd.bill_id
                  JOIN drinks d ON d.id = bd.drink_id
                  WHERE b.status='PAID' AND b.created_at >= DATEADD(day,-{days - 1},CAST(GETDATE() AS date))
                  GROUP BY d.name ORDER BY qty DESC",
                null);
            List<(string, int)> list = new List<(string, int)>();
            foreach (DataRow row in dt.Rows)
                list.Add((row["name"].ToString() ?? "", Convert.ToInt32(row["qty"])));
            return list;
        }

        /// <summary>Doanh thu PAID theo nhân viên trong N ngày: (tên, doanh thu)</summary>
        public static List<(string Name, int Revenue)> RevenueByStaff(int days)
        {
            DataTable dt = DBUtil.queryDataTable(
                $@"SELECT TOP 8 u.full_name AS n, SUM(b.total) AS rev
                  FROM bills b JOIN users u ON u.id = b.user_id
                  WHERE b.status='PAID' AND b.created_at >= DATEADD(day,-{days - 1},CAST(GETDATE() AS date))
                  GROUP BY u.full_name ORDER BY rev DESC",
                null);
            List<(string, int)> list = new List<(string, int)>();
            foreach (DataRow row in dt.Rows)
                list.Add((row["n"].ToString() ?? "", Convert.ToInt32(row["rev"])));
            return list;
        }

        /// <summary>Đếm hóa đơn PAID theo phương thức thanh toán</summary>
        public static Dictionary<string, int> PaymentMethodCounts()
        {
            DataTable dt = DBUtil.queryDataTable(
                "SELECT ISNULL(payment_method,'') AS m, COUNT(*) AS c FROM bills WHERE status='PAID' GROUP BY payment_method", null);
            var d = new Dictionary<string, int>();
            foreach (DataRow row in dt.Rows)
                d[row["m"].ToString() ?? ""] = Convert.ToInt32(row["c"]);
            return d;
        }
    }
}
