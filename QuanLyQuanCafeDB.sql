/* =====================================================================
   DỰ ÁN .NET 1 - LAB 3 - BÀI 1: TẠO CƠ SỞ DỮ LIỆU
   Hệ thống quản lý bán đồ uống - Nhóm 2 (DoMixiProject) - Lớp SD22301
   CSDL: QuanLyQuanCafeDB (SQL Server)
   Gồm 12 bảng theo ERD Level 2 của tài liệu giới thiệu dự án:
   ===================================================================== */

USE master;
GO

-- Xóa CSDL cũ (nếu có) để chạy lại script từ đầu
IF DB_ID(N'QuanLyQuanCafeDB') IS NOT NULL
BEGIN
    ALTER DATABASE QuanLyQuanCafeDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE QuanLyQuanCafeDB;
END
GO

CREATE DATABASE QuanLyQuanCafeDB;
GO

USE QuanLyQuanCafeDB;
GO

/* =====================================================================
   PHẦN 1: TẠO BẢNG
   ===================================================================== */

-- 1. Loại đồ uống (UC09)
CREATE TABLE categories (
    id          INT PRIMARY KEY IDENTITY,
    name        NVARCHAR(250) NOT NULL UNIQUE,
    description NVARCHAR(250) NULL,
    active      BIT NOT NULL DEFAULT 1          -- 1 = đang dùng, 0 = ngừng dùng
);
GO

-- 2. Đồ uống (UC10)
CREATE TABLE drinks (
    id          INT PRIMARY KEY IDENTITY,
    category_id INT NOT NULL FOREIGN KEY REFERENCES categories(id),
    name        NVARCHAR(250) NOT NULL,
    price       INT NOT NULL CHECK (price > 0), -- giá bán hiện tại (đồng)
    image       NVARCHAR(500) NULL,
    description NVARCHAR(MAX) NULL,
    active      BIT NOT NULL DEFAULT 1          -- 1 = đang bán, 0 = ngừng bán
);
GO

-- 3. Người dùng: Nhân viên + Quản lý (UC01, UC02, UC03, UC04, UC11)
CREATE TABLE users (
    id               INT PRIMARY KEY IDENTITY,
    email            VARCHAR(100) NOT NULL UNIQUE,   -- dùng làm tên đăng nhập
    password         VARCHAR(255) NOT NULL,          -- mật khẩu đã mã hóa
    full_name        NVARCHAR(100) NOT NULL,
    phone            VARCHAR(10) NOT NULL UNIQUE,
    role             BIT NOT NULL,                   -- 0 = Nhân viên, 1 = Quản lý
    active           BIT NOT NULL DEFAULT 1,         -- 1 = hoạt động, 0 = bị khóa
    reset_code       VARCHAR(10) NULL,               -- mã xác nhận quên mật khẩu
    reset_expired_at DATETIME NULL                   -- thời hạn của mã
);
GO

-- 4. Thẻ gắn với phiếu bán hàng (UC05)
CREATE TABLE cards (
    id     INT PRIMARY KEY IDENTITY,
    code   INT NOT NULL UNIQUE,                      -- số thẻ
    status BIT NOT NULL DEFAULT 1                    -- 1 = đang dùng, 0 = ngừng dùng
);
GO

-- 5. Phiếu bán hàng / Hóa đơn (UC05, UC06, UC07, UC08, UC12, UC13)
CREATE TABLE bills (
    id            INT PRIMARY KEY IDENTITY,
    user_id       INT NOT NULL FOREIGN KEY REFERENCES users(id),
    card_id       INT NULL FOREIGN KEY REFERENCES cards(id),
    code          VARCHAR(10) NOT NULL UNIQUE,
    created_at    DATETIME NOT NULL DEFAULT GETDATE(),
    total         INT NOT NULL DEFAULT 0,            -- tổng tiền (đồng)
    status        VARCHAR(10) NOT NULL DEFAULT 'PENDING',
    cancel_reason NVARCHAR(250) NULL,                -- lý do hủy / điều chỉnh
    CONSTRAINT CK_bills_status CHECK (status IN ('PENDING', 'PAID', 'CANCELLED'))
);
GO

-- 6. Chi tiết phiếu bán hàng (bảng trung gian bills - drinks)
CREATE TABLE bill_details (
    id       INT PRIMARY KEY IDENTITY,
    bill_id  INT NOT NULL FOREIGN KEY REFERENCES bills(id),
    drink_id INT NOT NULL FOREIGN KEY REFERENCES drinks(id),
    quantity INT NOT NULL CHECK (quantity > 0),
    price    INT NOT NULL,                           -- đơn giá tại thời điểm bán
    note     NVARCHAR(250) NULL                      -- ít đường, nhiều đá, ...
);
GO

/* =====================================================================
   ===================== PHẦN NÂNG CẤP (BỔ SUNG) ========================
   Cập nhật theo tài liệu giới thiệu dự án (mục 3.1 - ERD Level 2, 12 bảng)
   - Toàn bộ code ở trên được GIỮ NGUYÊN, chỉ bổ sung phần dưới đây.
   - Thêm 6 bảng mới: members, point_rules, promotions, shifts,
     point_transactions, work_schedules
   - Thêm cột mới cho bills (8 cột) và bill_details (2 cột)
   - Thêm dữ liệu mẫu cho các bảng mới và điền giá trị cho cột mới
   ===================================================================== */

/* =====================================================================
   PHẦN 4: TẠO BẢNG MỚI (nhóm không phụ thuộc bảng nào mới)
   ===================================================================== */

-- 7. Hội viên (UC14, UC15, UC16, UC17, UC18, UC20)
CREATE TABLE members (
    id             INT PRIMARY KEY IDENTITY,
    code           VARCHAR(10) NOT NULL UNIQUE,         -- mã hội viên hiển thị
    full_name      NVARCHAR(100) NOT NULL,
    phone          VARCHAR(10) NOT NULL UNIQUE,         -- dùng để tra cứu nhanh
    email          VARCHAR(100) NULL,
    birthday       DATE NULL,
    points         INT NOT NULL DEFAULT 0,              -- số điểm hiện có
    total_spent    INT NOT NULL DEFAULT 0,              -- tổng chi tiêu tích lũy (đồng)
    joined_at      DATETIME NOT NULL DEFAULT GETDATE(), -- thời điểm đăng ký
    consent_at     DATETIME NOT NULL DEFAULT GETDATE(), -- thời điểm khách đồng ý lưu thông tin
    active         BIT NOT NULL DEFAULT 1,              -- 1 = hoạt động, 0 = bị khóa
    orig_full_name NVARCHAR(100) NULL,                  -- họ tên gốc trước khi ẩn danh
    orig_phone     VARCHAR(10) NULL,                    -- SĐT gốc trước khi ẩn danh
    orig_email     VARCHAR(100) NULL,                   -- email gốc trước khi ẩn danh
    orig_birthday  DATE NULL,                           -- ngày sinh gốc trước khi ẩn danh
    is_anonymized  BIT NOT NULL DEFAULT 0,              -- 1 = đang ẩn danh, 0 = bình thường
    CONSTRAINT CK_members_points CHECK (points >= 0)
);
GO

-- 8. Quy tắc tích điểm - chỉ có 1 dòng hiện hành (UC19)
CREATE TABLE point_rules (
    id              INT PRIMARY KEY IDENTITY,
    spend_per_point INT NOT NULL CHECK (spend_per_point > 0), -- chi bao nhiêu đồng được 1 điểm
    point_value     INT NOT NULL CHECK (point_value > 0),     -- 1 điểm quy đổi bao nhiêu đồng
    min_redeem_pts  INT NOT NULL,                             -- số điểm tối thiểu được dùng
    max_redeem_pct  INT NOT NULL,                             -- % tối đa số tiền trả bằng điểm
    updated_at      DATETIME NOT NULL DEFAULT GETDATE(),
    CONSTRAINT CK_point_rules_min CHECK (min_redeem_pts >= 0),
    CONSTRAINT CK_point_rules_pct CHECK (max_redeem_pct BETWEEN 1 AND 100)
);
GO

-- 9. Khuyến mãi (UC25)
CREATE TABLE promotions (
    id             INT PRIMARY KEY IDENTITY,
    code           VARCHAR(20) NOT NULL UNIQUE,
    name           NVARCHAR(100) NOT NULL,
    discount_type  VARCHAR(10) NOT NULL,             -- PERCENT (theo %), AMOUNT (theo số tiền)
    discount_value INT NOT NULL CHECK (discount_value > 0),
    min_order      INT NOT NULL DEFAULT 0,           -- giá trị phiếu tối thiểu (đồng)
    max_discount   INT NULL,                         -- giảm tối đa (đồng), dùng cho loại %
    start_date     DATETIME NOT NULL,
    end_date       DATETIME NOT NULL,
    active         BIT NOT NULL DEFAULT 1,           -- 1 = đang áp dụng, 0 = ngừng
    CONSTRAINT CK_promotions_type  CHECK (discount_type IN ('PERCENT', 'AMOUNT')),
    CONSTRAINT CK_promotions_pct   CHECK (discount_type <> 'PERCENT' OR discount_value <= 100),
    CONSTRAINT CK_promotions_dates CHECK (end_date > start_date)
);
GO

-- 10. Ca làm việc (UC26)
CREATE TABLE shifts (
    id         INT PRIMARY KEY IDENTITY,
    name       NVARCHAR(50) NOT NULL UNIQUE,
    start_time TIME NOT NULL,
    end_time   TIME NOT NULL,
    active     BIT NOT NULL DEFAULT 1,               -- 1 = đang dùng, 0 = ngừng dùng
    CONSTRAINT CK_shifts_time CHECK (end_time > start_time)
);
GO

/* =====================================================================
   PHẦN 5: BỔ SUNG CỘT CHO BẢNG ĐÃ CÓ (bills, bill_details)
   Không sửa/xóa cột cũ, chỉ ADD thêm cột mới.
   ===================================================================== */

-- bills: UC05, UC14-UC19, UC24, UC25
ALTER TABLE bills ADD
    subtotal        INT NOT NULL CONSTRAINT DF_bills_subtotal DEFAULT 0,        -- tiền trước giảm giá
    discount_amount INT NOT NULL CONSTRAINT DF_bills_discount DEFAULT 0,        -- tiền giảm từ khuyến mãi
    points_used     INT NOT NULL CONSTRAINT DF_bills_points_used DEFAULT 0,     -- điểm hội viên đã dùng
    points_earned   INT NOT NULL CONSTRAINT DF_bills_points_earned DEFAULT 0,   -- điểm được cộng khi chốt
    payment_method  VARCHAR(10) NULL,                                           -- CASH | TRANSFER | CARD
    cash_received   INT NULL,                                                   -- tiền khách đưa (tiền mặt)
    member_id       INT NULL CONSTRAINT FK_bills_members    FOREIGN KEY REFERENCES members(id),
    promotion_id    INT NULL CONSTRAINT FK_bills_promotions FOREIGN KEY REFERENCES promotions(id),
    CONSTRAINT CK_bills_payment_method CHECK (payment_method IN ('CASH', 'TRANSFER', 'CARD')),
    CONSTRAINT CK_bills_amounts CHECK (subtotal >= 0 AND discount_amount >= 0
                                       AND points_used >= 0 AND points_earned >= 0);
GO

-- bill_details: UC23 Tùy chọn món (mặc định theo SRS: đường 100%, đá vừa)
ALTER TABLE bill_details ADD
    sugar_level INT NULL CONSTRAINT DF_bill_details_sugar DEFAULT 100,          -- mức đường (%)
    ice_level   VARCHAR(10) NULL CONSTRAINT DF_bill_details_ice DEFAULT 'NORMAL', -- NONE | LESS | NORMAL | MORE
    CONSTRAINT CK_bill_details_sugar CHECK (sugar_level IN (0, 30, 50, 70, 100)),
    CONSTRAINT CK_bill_details_ice   CHECK (ice_level IN ('NONE', 'LESS', 'NORMAL', 'MORE'));
GO

/* =====================================================================
   PHẦN 6: TẠO BẢNG MỚI (nhóm phụ thuộc bills / users)
   ===================================================================== */

-- 11. Lịch sử điểm (UC05, UC12, UC17, UC18, UC20)
CREATE TABLE point_transactions (
    id         INT PRIMARY KEY IDENTITY,
    member_id  INT NOT NULL FOREIGN KEY REFERENCES members(id),
    bill_id    INT NULL FOREIGN KEY REFERENCES bills(id),   -- NULL khi điều chỉnh thủ công
    points     INT NOT NULL,                                -- dương = cộng, âm = trừ
    type       VARCHAR(10) NOT NULL,                        -- EARN | REDEEM | REVERSE | ADJUST
    created_at DATETIME NOT NULL DEFAULT GETDATE(),
    note       NVARCHAR(250) NULL,                          -- bắt buộc nhập lý do khi ADJUST
    CONSTRAINT CK_point_transactions_type CHECK (type IN ('EARN', 'REDEEM', 'REVERSE', 'ADJUST')),
    CONSTRAINT CK_point_transactions_adjust_note CHECK (type <> 'ADJUST' OR note IS NOT NULL)
);
GO

-- 12. Phân công ca làm việc (UC26)
CREATE TABLE work_schedules (
    id        INT PRIMARY KEY IDENTITY,
    work_date DATE NOT NULL,
    shift_id  INT NOT NULL FOREIGN KEY REFERENCES shifts(id),
    user_id   INT NOT NULL FOREIGN KEY REFERENCES users(id),
    CONSTRAINT UQ_work_schedules UNIQUE (work_date, shift_id, user_id)  -- không phân công trùng
);
GO

-- 13. Lịch sử điều chỉnh phương thức thanh toán hóa đơn (UC12)
IF OBJECT_ID(N'dbo.bill_adjustments', N'U') IS NULL
BEGIN
    CREATE TABLE bill_adjustments (
        id                   INT PRIMARY KEY IDENTITY,
        bill_id              INT NOT NULL FOREIGN KEY REFERENCES bills(id),
        old_payment_method   VARCHAR(10) NULL,
        new_payment_method   VARCHAR(10) NOT NULL,
        reason               NVARCHAR(250) NOT NULL,
        adjusted_by          INT NULL FOREIGN KEY REFERENCES users(id),
        adjusted_at          DATETIME NOT NULL DEFAULT GETDATE()
    );
    CREATE INDEX IX_bill_adjustments_bill_id ON bill_adjustments(bill_id);
END
GO

/* =====================================================================
   PHẦN 2: THÊM DỮ LIỆU MẪU
   (Chạy trên CSDL vừa tạo mới nên id tự tăng bắt đầu từ 1)
   ===================================================================== */

-- ---------- categories ----------
INSERT INTO categories (name, description, active) VALUES
(N'Cà phê',   N'Các loại cà phê pha phin và pha máy',        1),
(N'Trà',      N'Trà trái cây và trà truyền thống',           1),
(N'Sinh tố',  N'Sinh tố trái cây tươi xay cùng đá và sữa',   1),
(N'Nước ép',  N'Nước ép trái cây nguyên chất',               1),
(N'Đá xay',   N'Các món đá xay (blended) mát lạnh',          1);
GO

-- ---------- drinks ----------
INSERT INTO drinks (category_id, name, price, image, description, active) VALUES
(1, N'Cà phê đen',        20000, N'https://commons.wikimedia.org/wiki/Special:FilePath/Iced%20Coffee%20(Unsplash).jpg?width=400',      N'Cà phê phin đậm đà, không đường',               1),
(1, N'Cà phê sữa',        25000, N'https://commons.wikimedia.org/wiki/Special:FilePath/Cafe%20Latte.jpg?width=400',      N'Cà phê phin pha cùng sữa đặc',                  1),
(1, N'Bạc xỉu',           29000, N'https://commons.wikimedia.org/wiki/Special:FilePath/B%E1%BA%A1c%20x%E1%BB%89u%20%C4%91%C3%A1.png?width=400',         N'Nhiều sữa, ít cà phê, vị ngọt béo',             1),
(2, N'Trà đào cam sả',    35000, N'https://commons.wikimedia.org/wiki/Special:FilePath/Peach%20iced%20tea.jpg?width=400',  N'Trà đen, đào miếng, cam tươi và sả',            1),
(2, N'Trà vải',           32000, N'https://commons.wikimedia.org/wiki/Special:FilePath/Lychee%20tea.jpg?width=400',         N'Trà hoa nhài kết hợp vải thiều',                1),
(2, N'Trà chanh',         25000, N'https://commons.wikimedia.org/wiki/Special:FilePath/Lemon%20Iced%20Tea%201.JPG?width=400',       N'Trà chanh giải khát truyền thống',              1),
(3, N'Sinh tố bơ',        40000, N'https://commons.wikimedia.org/wiki/Special:FilePath/Avocado%20shake.jpg?width=400',      N'Bơ sáp xay sữa đặc, béo mịn',                   1),
(3, N'Sinh tố xoài',      38000, N'https://commons.wikimedia.org/wiki/Special:FilePath/Mango%20smoothie%20homemade.jpg?width=400',    N'Xoài cát chín xay cùng sữa chua',               1),
(3, N'Sinh tố dâu',       38000, N'https://commons.wikimedia.org/wiki/Special:FilePath/Strawberry%20smoothie.jpg?width=400',     N'Dâu tây tươi xay cùng sữa chua',                1),
(4, N'Nước ép cam',       35000, N'https://commons.wikimedia.org/wiki/Special:FilePath/Orange%20juice%20(Unsplash).jpg?width=400',     N'Cam vắt nguyên chất, không đường',              1),
(4, N'Nước ép dưa hấu',   30000, N'https://commons.wikimedia.org/wiki/Special:FilePath/Watermelon%20juice%20in%20a%20glass.jpg?width=400', N'Dưa hấu tươi mát lạnh',                         1),
(5, N'Matcha đá xay',     45000, N'https://commons.wikimedia.org/wiki/Special:FilePath/Matcha%20green%20tea%20latte%20art.jpg?width=400',   N'Matcha Nhật xay đá, phủ kem tươi',              1),
(5, N'Cookie đá xay',     45000, N'https://commons.wikimedia.org/wiki/Special:FilePath/Chocolate%20Milkshake.jpg?width=400',   N'Bánh cookie xay đá, phủ kem tươi',              1),
(5, N'Cacao đá xay',      42000, N'https://commons.wikimedia.org/wiki/Special:FilePath/Iced%20Mocha%20-%20Ikigai%202025-07-11.jpg?width=400',    N'Cacao xay đá (hiện ngừng kinh doanh)',          0);
GO

-- ---------- users ----------
-- Mật khẩu mẫu của tất cả tài khoản: 123456 (lưu dạng SHA-256 viết hoa, 64 ký tự)
-- role: 0 = Nhân viên, 1 = Quản lý | active: 1 = hoạt động, 0 = bị khóa
INSERT INTO users (email, password, full_name, phone, role, active) VALUES
('quanly@quancafe.vn',  '$2a$11$jnl/zP53rT30nTb9Sg7vGuuJhN3mSPVb4xwXX5.yAGOwil.JqDzOe', N'Nguyễn Văn Quản', '0901000001', 1, 1),
('mai.tt@quancafe.vn',  '$2a$11$jnl/zP53rT30nTb9Sg7vGuuJhN3mSPVb4xwXX5.yAGOwil.JqDzOe', N'Trần Thị Mai',    '0901000002', 0, 1),
('nam.lh@quancafe.vn',  '$2a$11$jnl/zP53rT30nTb9Sg7vGuuJhN3mSPVb4xwXX5.yAGOwil.JqDzOe', N'Lê Hoàng Nam',    '0901000003', 0, 1),
('ha.pt@quancafe.vn',   '$2a$11$jnl/zP53rT30nTb9Sg7vGuuJhN3mSPVb4xwXX5.yAGOwil.JqDzOe', N'Phạm Thu Hà',     '0901000004', 0, 1),
('khoi.vm@quancafe.vn', '$2a$11$jnl/zP53rT30nTb9Sg7vGuuJhN3mSPVb4xwXX5.yAGOwil.JqDzOe', N'Võ Minh Khôi',    '0901000005', 0, 0);
GO

-- ---------- cards ----------
INSERT INTO cards (code, status) VALUES
(1, 1), (2, 1), (3, 1), (4, 1),
(5, 1), (6, 1), (7, 1), (8, 0);
GO

-- ---------- bills ----------
-- status: PAID (đã chốt) | PENDING (chưa chốt) | CANCELLED (đã hủy)
INSERT INTO bills (user_id, card_id, code, created_at, total, status, cancel_reason) VALUES
(2, 1, 'HD001', '2026-11-10 08:15:00',  85000, 'PAID',      NULL),
(2, 2, 'HD002', '2026-11-10 09:30:00',  49000, 'PAID',      NULL),
(3, 3, 'HD003', '2026-11-11 14:05:00', 125000, 'PAID',      NULL),
(3, 1, 'HD004', '2026-11-12 10:20:00',  96000, 'PAID',      NULL),
(4, 4, 'HD005', '2026-11-13 16:45:00',  85000, 'CANCELLED', N'Khách đổi ý, không thanh toán'),
(4, 5, 'HD006', '2026-11-14 19:10:00', 108000, 'PENDING',   NULL),
(2, 2, 'HD007', '2026-11-15 07:50:00',  88000, 'PAID',      NULL);
GO

-- ---------- bill_details ----------
-- price = đơn giá tại thời điểm bán; total của bills = SUM(quantity * price)
INSERT INTO bill_details (bill_id, drink_id, quantity, price, note) VALUES
-- HD001: 2*25000 + 1*35000 = 85000
(1,  2, 2, 25000, N'Ít đường'),
(1,  4, 1, 35000, N'Nhiều đá'),
-- HD002: 1*20000 + 1*29000 = 49000
(2,  1, 1, 20000, NULL),
(2,  3, 1, 29000, N'Ít đá'),
-- HD003: 2*40000 + 1*45000 = 125000
(3,  7, 2, 40000, NULL),
(3, 12, 1, 45000, N'Thêm kem tươi'),
-- HD004: 3*32000 = 96000
(4,  5, 3, 32000, N'Ít đường'),
-- HD005: 1*35000 + 2*25000 = 85000 (đã hủy)
(5, 10, 1, 35000, NULL),
(5,  6, 2, 25000, NULL),
-- HD006: 1*38000 + 1*45000 + 1*25000 = 108000 (chưa chốt)
(6,  8, 1, 38000, NULL),
(6, 13, 1, 45000, N'Ít ngọt'),
(6,  2, 1, 25000, N'Nhiều đá'),
-- HD007: 2*29000 + 1*30000 = 88000
(7,  3, 2, 29000, NULL),
(7, 11, 1, 30000, N'Không đá');
GO

/* =====================================================================
   PHẦN 7: DỮ LIỆU MẪU CHO BẢNG MỚI VÀ CỘT MỚI
   ===================================================================== */

-- ---------- point_rules ----------
-- 10.000đ = 1 điểm | 1 điểm = 1.000đ | dùng tối thiểu 10 điểm | tối đa 50% hóa đơn
INSERT INTO point_rules (spend_per_point, point_value, min_redeem_pts, max_redeem_pct, updated_at) VALUES
(10000, 1000, 10, 50, '2026-11-01 08:00:00');
GO

-- ---------- promotions ----------
INSERT INTO promotions (code, name, discount_type, discount_value, min_order, max_discount, start_date, end_date, active) VALUES
('GIAM10',     N'Giảm 10% cho phiếu từ 50.000đ',      'PERCENT', 10, 50000,  20000, '2026-11-01 00:00:00', '2026-12-31 23:59:59', 1),
('GIAM15K',    N'Giảm 15.000đ cho phiếu từ 100.000đ', 'AMOUNT',  15000, 100000, NULL,  '2026-11-01 00:00:00', '2026-12-31 23:59:59', 1),
('NOEL',       N'Khuyến mãi Giáng sinh giảm 20%',     'PERCENT', 20, 80000,  30000, '2026-12-20 00:00:00', '2026-12-26 23:59:59', 1),
('KHAITRUONG', N'Khai trương giảm 15% (đã kết thúc)', 'PERCENT', 15, 0,      25000, '2026-09-01 00:00:00', '2026-09-30 23:59:59', 0);
GO

-- ---------- shifts ----------
INSERT INTO shifts (name, start_time, end_time, active) VALUES
(N'Ca sáng',      '06:00', '12:00', 1),
(N'Ca chiều',     '12:00', '18:00', 1),
(N'Ca tối',       '18:00', '23:00', 1),
(N'Ca hành chính','08:00', '17:00', 0);
GO

-- ---------- members ----------
INSERT INTO members (code, full_name, phone, email, birthday, points, total_spent, joined_at, consent_at, active) VALUES
('TV001', N'Nguyễn Thị Lan', '0912000001', 'lan.nt@gmail.com', '1995-03-12',  15, 150300, '2026-11-01 09:00:00', '2026-11-01 09:00:00', 1),
('TV002', N'Trần Quốc Bảo',  '0912000002', 'bao.tq@gmail.com', '1990-07-25',  41, 113000, '2026-11-05 15:30:00', '2026-11-05 15:30:00', 1),
('TV003', N'Lê Minh Châu',   '0912000003', NULL,               '2001-11-02',  10,      0, '2026-11-16 12:00:00', '2026-11-16 12:00:00', 1),
('TV004', N'Phạm Gia Huy',   '0912000004', 'huy.pg@gmail.com', '1998-11-17',  20,      0, '2026-11-17 09:00:00', '2026-11-17 09:00:00', 1),
('TV005', N'Võ Thanh Tâm',   '0912000005', NULL,               NULL,           0,      0, '2026-11-03 10:00:00', '2026-11-03 10:00:00', 0);
GO

-- ---------- điền giá trị cột mới cho 7 phiếu CŨ (HD001 - HD007) ----------
-- Chỉ cập nhật các cột MỚI; dữ liệu cũ (total, status, ...) giữ nguyên.
-- Phiếu cũ không có khuyến mãi / hội viên => subtotal = total, discount = 0.
UPDATE bills SET subtotal = total WHERE code IN ('HD001','HD002','HD003','HD004','HD005','HD006','HD007');
UPDATE bills SET payment_method = 'CASH',     cash_received = 100000 WHERE code = 'HD001';
UPDATE bills SET payment_method = 'TRANSFER'                         WHERE code = 'HD002';
UPDATE bills SET payment_method = 'CARD'                             WHERE code = 'HD003';
UPDATE bills SET payment_method = 'CASH',     cash_received = 100000 WHERE code = 'HD004';
UPDATE bills SET payment_method = 'CASH',     cash_received = 100000 WHERE code = 'HD007';
-- HD005 (CANCELLED) và HD006 (PENDING) chưa thanh toán => payment_method để NULL
GO

-- ---------- điền giá trị cột mới cho 14 dòng chi tiết CŨ ----------
-- Mặc định đường 100%, đá vừa; sau đó chỉnh theo đúng cột note đã có.
UPDATE bill_details SET sugar_level = 100, ice_level = 'NORMAL' WHERE id BETWEEN 1 AND 14;
UPDATE bill_details SET sugar_level = 30   WHERE id IN (1, 7);   -- note: Ít đường
UPDATE bill_details SET sugar_level = 50   WHERE id = 11;        -- note: Ít ngọt
UPDATE bill_details SET ice_level   = 'MORE' WHERE id IN (2, 12);-- note: Nhiều đá
UPDATE bill_details SET ice_level   = 'LESS' WHERE id = 4;       -- note: Ít đá
UPDATE bill_details SET ice_level   = 'NONE' WHERE id = 14;      -- note: Không đá
GO

-- ---------- bills mới (HD008 - HD013): có hội viên, khuyến mãi, điểm, thanh toán ----------
-- total = subtotal - discount_amount - points_used * point_value (1 điểm = 1.000đ)
INSERT INTO bills (user_id, card_id, code, created_at, total, status, cancel_reason,
                   subtotal, discount_amount, points_used, points_earned,
                   payment_method, cash_received, member_id, promotion_id) VALUES
-- HD008: TV001, GIAM10 (10% của 100.000 = 10.000), chuyển khoản, tích 9 điểm
(2, 3, 'HD008', '2026-11-16 08:30:00',  90000, 'PAID',      NULL,
 100000, 10000,  0,  9, 'TRANSFER', NULL,   1, 1),
-- HD009: TV002, GIAM15K, dùng 20 điểm (20.000đ), tiền mặt, tích 11 điểm
(3, 4, 'HD009', '2026-11-16 10:00:00', 113000, 'PAID',      NULL,
 148000, 15000, 20, 11, 'CASH',     120000, 2, 2),
-- HD010: TV001, GIAM10 (10% của 67.000 = 6.700), thẻ ngân hàng, tích 6 điểm
(4, 1, 'HD010', '2026-11-17 14:20:00',  60300, 'PAID',      NULL,
 67000,   6700,  0,  6, 'CARD',     NULL,   1, 1),
-- HD011: khách vãng lai, không khuyến mãi (dưới 50.000đ), tiền mặt
(2, 2, 'HD011', '2026-11-17 16:00:00',  45000, 'PAID',      NULL,
 45000,      0,  0,  0, 'CASH',     50000,  NULL, NULL),
-- HD012: TV003, chưa chốt (PENDING), đã áp GIAM10 (10% của 83.000 = 8.300)
(3, 5, 'HD012', '2026-11-18 09:15:00',  74700, 'PENDING',   NULL,
 83000,   8300,  0,  0, NULL,       NULL,   3, 1),
-- HD013: TV002, đã thanh toán rồi hủy => hoàn/thu hồi điểm trong point_transactions
(4, 6, 'HD013', '2026-11-18 11:40:00',  89000, 'CANCELLED', N'Khách yêu cầu hủy sau khi thanh toán',
 114000, 15000, 10,  8, 'TRANSFER', NULL,   2, 2);
GO

-- ---------- bill_details mới (bắt đầu từ id = 15) ----------
INSERT INTO bill_details (bill_id, drink_id, quantity, price, note, sugar_level, ice_level) VALUES
-- HD008: 40000 + 35000 + 25000 = 100000
(8,   7, 1, 40000, NULL,            70,  'NORMAL'),
(8,   4, 1, 35000, N'Nhiều đá',     100, 'MORE'),
(8,   2, 1, 25000, N'Ít đường',     30,  'NORMAL'),
-- HD009: 2*45000 + 2*29000 = 148000
(9,  12, 2, 45000, N'Thêm kem tươi',100, 'NORMAL'),
(9,   3, 2, 29000, NULL,            50,  'LESS'),
-- HD010: 35000 + 32000 = 67000
(10, 10, 1, 35000, N'Không đường',  0,   'NORMAL'),
(10,  5, 1, 32000, N'Ít đá',        70,  'LESS'),
-- HD011: 20000 + 25000 = 45000
(11,  1, 1, 20000, NULL,            0,   'NONE'),
(11,  2, 1, 25000, NULL,            100, 'NORMAL'),
-- HD012: 38000 + 45000 = 83000
(12,  9, 1, 38000, NULL,            70,  'NORMAL'),
(12, 13, 1, 45000, N'Ít ngọt',      50,  'NORMAL'),
-- HD013: 3*38000 = 114000
(13,  8, 3, 38000, NULL,            100, 'NORMAL');
GO

-- ---------- point_transactions ----------
-- Tổng points theo từng hội viên phải khớp với cột members.points
INSERT INTO point_transactions (member_id, bill_id, points, type, created_at, note) VALUES
(2, NULL, 50,  'ADJUST',  '2026-11-15 18:00:00', N'Chuyển điểm tích lũy từ sổ ghi tay cũ'),
(1, 8,     9,  'EARN',    '2026-11-16 08:35:00', N'Tích điểm hóa đơn HD008'),
(2, 9,   -20,  'REDEEM',  '2026-11-16 10:05:00', N'Dùng 20 điểm cho hóa đơn HD009'),
(2, 9,    11,  'EARN',    '2026-11-16 10:05:00', N'Tích điểm hóa đơn HD009'),
(3, NULL, 10,  'ADJUST',  '2026-11-16 12:00:00', N'Tặng điểm chào mừng hội viên mới'),
(4, NULL, 20,  'ADJUST',  '2026-11-17 09:00:00', N'Tặng điểm sinh nhật'),
(1, 10,    6,  'EARN',    '2026-11-17 14:25:00', N'Tích điểm hóa đơn HD010'),
(2, 13,    8,  'EARN',    '2026-11-18 11:45:00', N'Tích điểm hóa đơn HD013'),
(2, 13,  -10,  'REDEEM',  '2026-11-18 11:45:00', N'Dùng 10 điểm cho hóa đơn HD013'),
(2, 13,   10,  'REVERSE', '2026-11-18 12:30:00', N'Hoàn điểm đã dùng do hủy hóa đơn HD013'),
(2, 13,   -8,  'REVERSE', '2026-11-18 12:30:00', N'Thu hồi điểm đã tích do hủy hóa đơn HD013');
GO

-- ---------- work_schedules ----------
-- Chỉ phân công nhân viên đang hoạt động (user 2, 3, 4); user 5 đã bị khóa
INSERT INTO work_schedules (work_date, shift_id, user_id) VALUES
('2026-11-10', 1, 2), ('2026-11-11', 2, 3), ('2026-11-12', 1, 3),
('2026-11-13', 2, 4), ('2026-11-14', 3, 4), ('2026-11-15', 1, 2),
('2026-11-16', 1, 2), ('2026-11-16', 1, 3),
('2026-11-17', 2, 4), ('2026-11-17', 2, 2),
('2026-11-18', 1, 3), ('2026-11-18', 1, 4),
('2026-11-30', 1, 2), ('2026-11-30', 2, 3), ('2026-11-30', 3, 4),
('2026-12-01', 1, 3), ('2026-12-01', 2, 4), ('2026-12-01', 3, 2);
GO

/* =====================================================================
   PHẦN 3: KIỂM TRA DỮ LIỆU
   ===================================================================== */
SELECT * FROM categories;
SELECT * FROM drinks;
SELECT * FROM users;
SELECT * FROM cards;
SELECT * FROM bills;
SELECT * FROM bill_details;
SELECT * FROM members;
SELECT * FROM point_rules;
SELECT * FROM promotions;
SELECT * FROM shifts;
SELECT * FROM point_transactions;
SELECT * FROM work_schedules;
SELECT * FROM bills;
SELECT * FROM bill_details;

-- Đối chiếu tổng tiền phiếu với tổng các dòng chi tiết (cột chênh lệch phải = 0)
SELECT b.code, b.total AS total_bill, SUM(d.quantity * d.price) AS total_detail,
       b.total - SUM(d.quantity * d.price) AS chenh_lech
FROM bills b
JOIN bill_details d ON d.bill_id = b.id
GROUP BY b.code, b.total;
GO

-- 1) subtotal của phiếu phải bằng tổng các dòng chi tiết (chênh lệch = 0)
SELECT b.code, b.subtotal, SUM(d.quantity * d.price) AS total_detail,
       b.subtotal - SUM(d.quantity * d.price) AS chenh_lech
FROM bills b
JOIN bill_details d ON d.bill_id = b.id
GROUP BY b.code, b.subtotal;

-- 2) total = subtotal - discount_amount - points_used * point_value (chênh lệch = 0)
SELECT b.code, b.total,
       b.subtotal - b.discount_amount - b.points_used * r.point_value AS total_tinh_lai,
       b.total - (b.subtotal - b.discount_amount - b.points_used * r.point_value) AS chenh_lech
FROM bills b CROSS JOIN point_rules r;

-- 3) members.points phải bằng tổng points trong point_transactions (chênh lệch = 0)
SELECT m.code, m.points AS points_hien_co, ISNULL(SUM(t.points), 0) AS tong_giao_dich,
       m.points - ISNULL(SUM(t.points), 0) AS chenh_lech
FROM members m
LEFT JOIN point_transactions t ON t.member_id = m.id
GROUP BY m.code, m.points;

-- 4) members.total_spent phải bằng tổng total các hóa đơn PAID của hội viên (chênh lệch = 0)
SELECT m.code, m.total_spent, ISNULL(SUM(b.total), 0) AS tong_hoa_don_paid,
       m.total_spent - ISNULL(SUM(b.total), 0) AS chenh_lech
FROM members m
LEFT JOIN bills b ON b.member_id = m.id AND b.status = 'PAID'
GROUP BY m.code, m.total_spent;
GO
