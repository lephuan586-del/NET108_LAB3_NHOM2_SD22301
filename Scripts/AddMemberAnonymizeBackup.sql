-- Thêm 5 cột lưu bản gốc khi ẩn danh hóa hội viên để có thể khôi phục khi mở khóa
-- Idempotent: có thể chạy lại nhiều lần an toàn

IF NOT EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.members') AND name = N'orig_full_name'
)
BEGIN
    ALTER TABLE dbo.members ADD orig_full_name NVARCHAR(100) NULL;
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.members') AND name = N'orig_phone'
)
BEGIN
    ALTER TABLE dbo.members ADD orig_phone VARCHAR(10) NULL;
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.members') AND name = N'orig_email'
)
BEGIN
    ALTER TABLE dbo.members ADD orig_email VARCHAR(100) NULL;
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.members') AND name = N'orig_birthday'
)
BEGIN
    ALTER TABLE dbo.members ADD orig_birthday DATE NULL;
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.members') AND name = N'is_anonymized'
)
BEGIN
    ALTER TABLE dbo.members ADD is_anonymized BIT NOT NULL CONSTRAINT DF_members_is_anonymized DEFAULT 0;
END
GO
