-- Script kiểm tra và sửa dữ liệu lệch của hội viên sau lỗi race condition (B2, N2)
-- Định nghĩa chuẩn:
--   members.total_spent = ISNULL(SUM(b.total), 0) với b.status = 'PAID'
--   members.points      = ISNULL(SUM(pt.points), 0) từ bảng point_transactions

-- 1. Đối chiếu trước khi sửa: TẤT CẢ hội viên
SELECT m.id, m.code, m.full_name,
       m.points AS current_points, ISNULL(pt.sum_pts, 0) AS tx_sum_points,
       m.total_spent AS current_total_spent, ISNULL(b.sum_paid, 0) AS calc_total_spent
FROM dbo.members m
LEFT JOIN (SELECT member_id, SUM(points) AS sum_pts FROM dbo.point_transactions GROUP BY member_id) pt ON pt.member_id = m.id
LEFT JOIN (SELECT member_id, SUM(total) AS sum_paid FROM dbo.bills WHERE status = 'PAID' GROUP BY member_id) b ON b.member_id = m.id
ORDER BY m.id;

-- 2. Liệt kê các đơn có point_transactions bị trùng (COUNT > 1 cùng bill_id và type)
SELECT bill_id, type, COUNT(*) AS tx_count, SUM(points) AS sum_points
FROM dbo.point_transactions
WHERE bill_id IS NOT NULL
GROUP BY bill_id, type
HAVING COUNT(*) > 1;

-- 3. Liệt kê các đơn CANCELLED còn dư EARN chưa thu hồi
SELECT b.id AS bill_id, b.code, b.member_id, pt.id AS pt_id, pt.points, pt.type
FROM dbo.bills b
JOIN dbo.point_transactions pt ON pt.bill_id = b.id
WHERE b.status = 'CANCELLED' AND pt.type = 'EARN'
  AND NOT EXISTS (
      SELECT 1 FROM dbo.point_transactions pt2
      WHERE pt2.bill_id = b.id AND pt2.type = 'REVERSE' AND pt2.points < 0
  );

-- 4. Sửa dữ liệu lệch trong 1 transaction (không xóa lịch sử point_transactions, dùng ADJUST để truy vết)
BEGIN TRANSACTION;

-- 4a. Bù/thu hồi bằng dòng ADJUST cho các hóa đơn CANCELLED còn dư EARN (ví dụ HD000043)
INSERT INTO dbo.point_transactions (member_id, bill_id, points, type, note)
SELECT b.member_id, b.id, -pt.points, 'ADJUST', N'Thu hồi điểm EARN còn dư trên đơn đã hủy ' + b.code
FROM dbo.bills b
JOIN dbo.point_transactions pt ON pt.bill_id = b.id
WHERE b.status = 'CANCELLED' AND pt.type = 'EARN'
  AND b.member_id IS NOT NULL
  AND NOT EXISTS (
      SELECT 1 FROM dbo.point_transactions pt2
      WHERE pt2.bill_id = b.id AND (pt2.type = 'REVERSE' OR pt2.type = 'ADJUST') AND pt2.points < 0
  );

-- 4b. Bù bằng dòng ADJUST cho các đơn có giao dịch trùng lặp do race condition (B2/N2)
-- (chỉ bù phần dư = (COUNT - 1) lần sai lệch cho bill_id >= 2039 trong đợt test)
INSERT INTO dbo.point_transactions (member_id, bill_id, points, type, note)
SELECT d.member_id, d.bill_id, -d.extra_pts, 'ADJUST',
       N'Điều chỉnh bù sai lệch race condition (' + d.type + N') cho bill #' + CAST(d.bill_id AS NVARCHAR(20))
FROM (
    SELECT pt.member_id, pt.bill_id, pt.type,
           SUM(pt.points) - (SUM(pt.points) / COUNT(*)) AS extra_pts
    FROM dbo.point_transactions pt
    WHERE pt.bill_id >= 2039 AND pt.type IN ('EARN', 'REDEEM', 'REVERSE')
    GROUP BY pt.member_id, pt.bill_id, pt.type
    HAVING COUNT(*) > 1
) d
WHERE d.extra_pts <> 0
  AND NOT EXISTS (
      SELECT 1 FROM dbo.point_transactions pt2
      WHERE pt2.bill_id = d.bill_id AND pt2.type = 'ADJUST'
        AND pt2.note = N'Điều chỉnh bù sai lệch race condition (' + d.type + N') cho bill #' + CAST(d.bill_id AS NVARCHAR(20))
  );

-- 4c. Cập nhật members.points và members.total_spent khớp 100% với dữ liệu giao dịch (chỉ update dòng lệch)
UPDATE m
SET m.points = ISNULL(pt.sum_pts, 0),
    m.total_spent = ISNULL(b.sum_paid, 0)
OUTPUT deleted.id, deleted.code,
       deleted.points AS points_before, inserted.points AS points_after,
       deleted.total_spent AS spent_before, inserted.total_spent AS spent_after
FROM dbo.members m
LEFT JOIN (SELECT member_id, SUM(points) AS sum_pts FROM dbo.point_transactions GROUP BY member_id) pt ON pt.member_id = m.id
LEFT JOIN (SELECT member_id, SUM(total) AS sum_paid FROM dbo.bills WHERE status = 'PAID' GROUP BY member_id) b ON b.member_id = m.id
WHERE m.points <> ISNULL(pt.sum_pts, 0)
   OR m.total_spent <> ISNULL(b.sum_paid, 0);

COMMIT TRANSACTION;
GO
