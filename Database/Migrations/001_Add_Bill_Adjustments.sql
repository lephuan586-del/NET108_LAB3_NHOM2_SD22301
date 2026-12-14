-- Migration: Tạo bảng bill_adjustments để lưu lịch sử điều chỉnh phương thức thanh toán tách biệt khỏi cancel_reason
IF OBJECT_ID(N'dbo.bill_adjustments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.bill_adjustments (
        id INT IDENTITY(1,1) PRIMARY KEY,
        bill_id INT NOT NULL REFERENCES dbo.bills(id),
        old_payment_method VARCHAR(10) NULL,
        new_payment_method VARCHAR(10) NOT NULL,
        reason NVARCHAR(250) NOT NULL,
        adjusted_by INT NULL REFERENCES dbo.users(id),
        adjusted_at DATETIME NOT NULL DEFAULT GETDATE()
    );
    CREATE INDEX IX_bill_adjustments_bill_id ON dbo.bill_adjustments(bill_id);
END
GO

-- Di chuyển dữ liệu cũ từng ghi nhầm vào cancel_reason của hóa đơn PAID sang bill_adjustments (an toàn, chạy nhiều lần không trùng)
BEGIN TRANSACTION;
    INSERT INTO dbo.bill_adjustments (bill_id, old_payment_method, new_payment_method, reason, adjusted_by, adjusted_at)
    SELECT b.id, NULL, ISNULL(b.payment_method, 'CASH'), b.cancel_reason, NULL, b.created_at
    FROM dbo.bills b
    WHERE b.status = 'PAID'
      AND b.cancel_reason LIKE N'Điều chỉnh TT:%'
      AND NOT EXISTS (
          SELECT 1 FROM dbo.bill_adjustments a WHERE a.bill_id = b.id AND a.reason = b.cancel_reason
      );

    UPDATE dbo.bills
    SET cancel_reason = NULL,
        cash_received = CASE WHEN payment_method IN ('TRANSFER', 'CARD') THEN NULL ELSE cash_received END
    WHERE status = 'PAID'
      AND cancel_reason LIKE N'Điều chỉnh TT:%';
COMMIT TRANSACTION;
GO
