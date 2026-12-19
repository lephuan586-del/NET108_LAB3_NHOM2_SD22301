using System.Data;
using Microsoft.Data.SqlClient;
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
        public bool IsAnonymized { get; set; }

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
                Active = Convert.ToBoolean(row["active"]),
                IsAnonymized = row["is_anonymized"] != DBNull.Value && Convert.ToBoolean(row["is_anonymized"])
            };
        }

        /// <summary>
        /// Lấy toàn bộ danh sách hội viên
        /// </summary>
        public static List<MemberDAL> GetAll()
        {
            string sql = "SELECT id, code, full_name, phone, email, birthday, points, total_spent, joined_at, consent_at, active, is_anonymized FROM members";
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
            string sql = "SELECT id, code, full_name, phone, email, birthday, points, total_spent, joined_at, consent_at, active, is_anonymized FROM members WHERE id = @1";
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
            string sql = "SELECT id, code, full_name, phone, email, birthday, points, total_spent, joined_at, consent_at, active, is_anonymized FROM members WHERE phone = @1";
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
            string sql = "SELECT id, code, full_name, phone, email, birthday, points, total_spent, joined_at, consent_at, active, is_anonymized FROM members WHERE code = @1";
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

        /// <summary>
        /// Tìm kiếm hội viên theo tên/SĐT/mã + lọc trạng thái + phân trang
        /// </summary>
        public static (List<MemberDAL> Items, int Total) Search(string? keyword, bool? active, int page, int pageSize)
        {
            string where = "WHERE (@1 IS NULL OR full_name LIKE '%' + @1 + '%' OR phone LIKE '%' + @1 + '%' OR code LIKE '%' + @1 + '%') AND (@2 IS NULL OR active = @2)";
            List<object> ps = new List<object> { (object?)keyword ?? DBNull.Value, active.HasValue ? active.Value : (object)DBNull.Value };
            object? totalObj = DBUtil.executeScalar($"SELECT COUNT(*) FROM members {where}", ps);
            int total = Convert.ToInt32(totalObj);
            var pg = Utils.PaginationUtil.Normalize(page, pageSize, total);
            ps.Add(pg.Offset);
            ps.Add(pg.PageSize);
            string sql = $"SELECT id, code, full_name, phone, email, birthday, points, total_spent, joined_at, consent_at, active, is_anonymized FROM members {where} ORDER BY id OFFSET @3 ROWS FETCH NEXT @4 ROWS ONLY";
            DataTable dt = DBUtil.queryDataTable(sql, ps);
            List<MemberDAL> list = new List<MemberDAL>();
            foreach (DataRow row in dt.Rows) list.Add(MapRow(row));
            return (list, total);
        }

        /// <summary>
        /// Kiểm tra SĐT đã tồn tại (excludeId: bỏ qua hội viên đang sửa)
        /// </summary>
        public static bool ExistsPhone(string phone, int excludeId = 0)
        {
            object? r = DBUtil.executeScalar("SELECT COUNT(*) FROM members WHERE phone = @1 AND id <> @2", new List<object> { phone, excludeId });
            return Convert.ToInt32(r) > 0;
        }

        /// <summary>
        /// Sinh mã HV + INSERT trong cùng 1 transaction (UPDLOCK/HOLDLOCK chống race),
        /// retry tối đa 3 lần khi trùng mã. Trả về Id mới (0 = lỗi), errorCode:
        /// "PHONE" = trùng SĐT, "DUP" = hết lượt retry, "DB" = lỗi khác.
        /// </summary>
        public static int InsertWithGeneratedCode(MemberDAL m, out string? errorCode)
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
                            m.Code = NextCodeInTx(conn, tx);
                            using (var cmd = new SqlCommand(
                                "INSERT INTO members (code, full_name, phone, email, birthday, points, total_spent, joined_at, consent_at, active) VALUES (@1,@2,@3,@4,@5,@6,@7,@8,@9,@10); SELECT SCOPE_IDENTITY();", conn, tx))
                            {
                                DBUtil.AddParameters(cmd, new List<object>
                                {
                                    m.Code, m.FullName ?? (object)DBNull.Value, m.Phone ?? (object)DBNull.Value,
                                    m.Email ?? (object)DBNull.Value, m.Birthday ?? (object)DBNull.Value,
                                    m.Points, m.TotalSpent, m.JoinedAt, m.ConsentAt, m.Active
                                });
                                object? r = cmd.ExecuteScalar();
                                m.Id = r != null ? Convert.ToInt32(r) : 0;
                            }
                            tx.Commit();
                            return m.Id;
                        }
                        catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
                        {
                            try { tx.Rollback(); } catch { }
                            // Phân biệt trùng SĐT (báo lỗi) vs trùng mã (retry)
                            if (!string.IsNullOrEmpty(m.Phone) && ExistsPhone(m.Phone))
                            {
                                errorCode = "PHONE";
                                return 0;
                            }
                            if (attempt >= 3) { errorCode = "DUP"; return 0; }
                        }
                        catch
                        {
                            try { tx.Rollback(); } catch { }
                            errorCode = "DB";
                            return 0;
                        }
                    }
                }
            }
            errorCode = "DUP";
            return 0;
        }

        private static string NextCodeInTx(SqlConnection conn, SqlTransaction tx)
        {
            using (var cmd = new SqlCommand("SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(code, 3, 6) AS INT)), 0) FROM members WITH (UPDLOCK, HOLDLOCK) WHERE code LIKE 'HV%'", conn, tx))
            {
                object? r = cmd.ExecuteScalar();
                return "HV" + (Convert.ToInt32(r) + 1).ToString("D06");
            }
        }

        /// <summary>
        /// Mã hội viên kế tiếp dạng HVxxxxxx
        /// </summary>
        public static string NextCode()
        {
            object? r = DBUtil.executeScalar("SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(code, 3, 6) AS INT)), 0) FROM members WHERE code LIKE 'HV%'", null);
            return "HV" + (Convert.ToInt32(r) + 1).ToString("D6");
        }

        /// <summary>
        /// Cộng/trừ điểm (delta âm = trừ). Trả về số dòng ảnh hưởng (0 = điểm không đủ)
        /// </summary>
        public static int AddPoints(int memberId, int delta)
        {
            return DBUtil.executeNonQuery("UPDATE members SET points = points + @1 WHERE id = @2 AND points + @1 >= 0",
                new List<object> { delta, memberId });
        }

        /// <summary>
        /// Điều chỉnh điểm và ghi lịch sử point_transactions trong cùng 1 transaction
        /// </summary>
        public static bool AdjustPointsWithTransaction(int memberId, int delta, string reason)
        {
            using var conn = new SqlConnection(DBUtil.connString);
            conn.Open();
            using var tx = conn.BeginTransaction();
            try
            {
                using (var cmdUpd = new SqlCommand("UPDATE members SET points = points + @1 WHERE id = @2 AND points + @1 >= 0 AND active = 1", conn, tx))
                {
                    DBUtil.AddParameters(cmdUpd, new List<object> { delta, memberId });
                    if (cmdUpd.ExecuteNonQuery() == 0)
                    {
                        tx.Rollback();
                        return false;
                    }
                }
                using (var cmdIns = new SqlCommand(
                    "INSERT INTO point_transactions (member_id, bill_id, points, type, created_at, note) VALUES (@1, NULL, @2, @3, @4, @5)", conn, tx))
                {
                    DBUtil.AddParameters(cmdIns, new List<object> { memberId, delta, "ADJUST", DateTime.Now, reason });
                    cmdIns.ExecuteNonQuery();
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
        /// Cộng tổng chi tiêu
        /// </summary>
        public static void AddTotalSpent(int memberId, int amount)
        {
            DBUtil.executeNonQuery("UPDATE members SET total_spent = total_spent + @1 WHERE id = @2",
                new List<object> { amount, memberId });
        }

        /// <summary>
        /// Ẩn danh hóa hội viên (lưu bản gốc vào orig_* trong cùng transaction để có thể khôi phục)
        /// </summary>
        public static bool Anonymize(int id)
        {
            string anonPhone = "X" + id.ToString("D9"); // "X" + 9 số = 10 ký tự, duy nhất
            using var conn = new SqlConnection(DBUtil.connString);
            conn.Open();
            using var tx = conn.BeginTransaction();
            try
            {
                bool isAnonymized;
                using (var cmdCheck = new SqlCommand("SELECT is_anonymized FROM members WITH (UPDLOCK, HOLDLOCK) WHERE id = @1", conn, tx))
                {
                    DBUtil.AddParameters(cmdCheck, new List<object> { id });
                    object? r = cmdCheck.ExecuteScalar();
                    if (r == null || r == DBNull.Value)
                    {
                        tx.Rollback();
                        return false;
                    }
                    isAnonymized = Convert.ToBoolean(r);
                }

                // Chỉ copy bản gốc nếu chưa ẩn danh, tránh ghi đè bản gốc bằng dữ liệu đã che
                if (!isAnonymized)
                {
                    using var cmdBackup = new SqlCommand(
                        @"UPDATE members
                          SET orig_full_name = full_name,
                              orig_phone = phone,
                              orig_email = email,
                              orig_birthday = birthday,
                              is_anonymized = 1
                          WHERE id = @1 AND is_anonymized = 0",
                        conn, tx);
                    DBUtil.AddParameters(cmdBackup, new List<object> { id });
                    cmdBackup.ExecuteNonQuery();
                }

                using (var cmdAnon = new SqlCommand(
                    "UPDATE members SET full_name = N'Hội viên đã ẩn danh', phone = @1, email = NULL, birthday = NULL, active = 0 WHERE id = @2",
                    conn, tx))
                {
                    DBUtil.AddParameters(cmdAnon, new List<object> { anonPhone, id });
                    cmdAnon.ExecuteNonQuery();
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
        /// Khôi phục thông tin gốc của hội viên đã ẩn danh
        /// </summary>
        public static bool Restore(int id, out string? errorMessage)
        {
            errorMessage = null;
            using var conn = new SqlConnection(DBUtil.connString);
            conn.Open();
            using var tx = conn.BeginTransaction();
            try
            {
                string? origPhone = null;
                string? origFullName = null;
                bool isAnonymized = false;

                using (var cmdRead = new SqlCommand(
                    "SELECT is_anonymized, orig_full_name, orig_phone FROM members WITH (UPDLOCK, HOLDLOCK) WHERE id = @1",
                    conn, tx))
                {
                    DBUtil.AddParameters(cmdRead, new List<object> { id });
                    using var reader = cmdRead.ExecuteReader();
                    if (!reader.Read())
                    {
                        reader.Close();
                        tx.Rollback();
                        errorMessage = "Không tìm thấy hội viên";
                        return false;
                    }
                    isAnonymized = reader["is_anonymized"] != DBNull.Value && Convert.ToBoolean(reader["is_anonymized"]);
                    origFullName = reader["orig_full_name"] == DBNull.Value ? null : reader["orig_full_name"].ToString();
                    origPhone = reader["orig_phone"] == DBNull.Value ? null : reader["orig_phone"].ToString();
                }

                if (!isAnonymized || string.IsNullOrEmpty(origFullName) || string.IsNullOrEmpty(origPhone))
                {
                    tx.Rollback();
                    errorMessage = "Hội viên không có dữ liệu gốc để khôi phục";
                    return false;
                }

                using (var cmdDup = new SqlCommand(
                    "SELECT COUNT(*) FROM members WHERE phone = @1 AND id <> @2",
                    conn, tx))
                {
                    DBUtil.AddParameters(cmdDup, new List<object> { origPhone, id });
                    if (Convert.ToInt32(cmdDup.ExecuteScalar()) > 0)
                    {
                        tx.Rollback();
                        errorMessage = $"Không thể khôi phục: số điện thoại gốc ({origPhone}) đã được hội viên khác sử dụng";
                        return false;
                    }
                }

                using (var cmdRestore = new SqlCommand(
                    @"UPDATE members
                      SET full_name = orig_full_name,
                          phone = orig_phone,
                          email = orig_email,
                          birthday = orig_birthday,
                          is_anonymized = 0,
                          orig_full_name = NULL,
                          orig_phone = NULL,
                          orig_email = NULL,
                          orig_birthday = NULL
                      WHERE id = @1 AND is_anonymized = 1",
                    conn, tx))
                {
                    DBUtil.AddParameters(cmdRestore, new List<object> { id });
                    cmdRestore.ExecuteNonQuery();
                }

                tx.Commit();
                return true;
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                try { tx.Rollback(); } catch { }
                errorMessage = "Không thể khôi phục: số điện thoại gốc đã được hội viên khác sử dụng";
                return false;
            }
            catch
            {
                try { tx.Rollback(); } catch { }
                throw;
            }
        }

        /// <summary>
        /// Tự động bổ sung 5 cột lưu bản gốc ẩn danh vào bảng members nếu chưa tồn tại
        /// </summary>
        public static void EnsureAnonymizeColumns()
        {
            string sql = @"
                IF COL_LENGTH('members', 'orig_full_name') IS NULL
                    ALTER TABLE dbo.members ADD orig_full_name NVARCHAR(100) NULL;
                IF COL_LENGTH('members', 'orig_phone') IS NULL
                    ALTER TABLE dbo.members ADD orig_phone VARCHAR(10) NULL;
                IF COL_LENGTH('members', 'orig_email') IS NULL
                    ALTER TABLE dbo.members ADD orig_email VARCHAR(100) NULL;
                IF COL_LENGTH('members', 'orig_birthday') IS NULL
                    ALTER TABLE dbo.members ADD orig_birthday DATE NULL;
                IF COL_LENGTH('members', 'is_anonymized') IS NULL
                    ALTER TABLE dbo.members ADD is_anonymized BIT NOT NULL CONSTRAINT DF_members_is_anonymized DEFAULT 0;";
            DBUtil.executeNonQuery(sql, null);
        }

        /// <summary>
        /// Cập nhật trạng thái hoạt động (active) của hội viên theo Id
        /// </summary>
        public static bool SetActive(int id, bool active)
        {
            int rows = DBUtil.executeNonQuery(
                "UPDATE members SET active = @1 WHERE id = @2",
                new List<object> { active, id });
            return rows > 0;
        }

        /// <summary>Số hội viên đăng ký trong ngày</summary>
        public static int CountJoinedOn(DateTime date)
        {
            object? r = DBUtil.executeScalar(
                "SELECT COUNT(*) FROM members WHERE CAST(joined_at AS date)=@1",
                new List<object> { date });
            return r == null ? 0 : Convert.ToInt32(r);
        }

        /// <summary>Số hội viên đăng ký trong khoảng [from, to)</summary>
        public static int CountJoinedRange(DateTime from, DateTime to)
        {
            object? r = DBUtil.executeScalar(
                "SELECT COUNT(*) FROM members WHERE joined_at >= @1 AND joined_at < @2",
                new List<object> { from, to });
            return r == null ? 0 : Convert.ToInt32(r);
        }

        /// <summary>Số hội viên đăng ký theo ngày trong N ngày gần nhất</summary>
        public static List<(DateTime Day, int Count)> DailyJoined(int days)
        {
            DataTable dt = DBUtil.queryDataTable(
                $@"SELECT CAST(joined_at AS date) AS d, COUNT(*) AS c
                  FROM members
                  WHERE joined_at >= DATEADD(day,-{days - 1},CAST(GETDATE() AS date))
                  GROUP BY CAST(joined_at AS date) ORDER BY d",
                null);
            var list = new List<(DateTime, int)>();
            foreach (DataRow row in dt.Rows)
                list.Add((Convert.ToDateTime(row["d"]), Convert.ToInt32(row["c"])));
            return list;
        }
    }
}
