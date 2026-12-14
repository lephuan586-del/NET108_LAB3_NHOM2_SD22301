-- Migration E6: Chuyển mật khẩu mẫu đang lưu dạng SHA-256 hex của '123456' sang BCrypt để AuthUtil.VerifyPassword xác thực được
UPDATE dbo.users
SET password = N'$2a$11$jnl/zP53rT30nTb9Sg7vGuuJhN3mSPVb4xwXX5.yAGOwil.JqDzOe'
WHERE password = CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', '123456'), 2);
GO
