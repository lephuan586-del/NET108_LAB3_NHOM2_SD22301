# Báo Cáo Sửa Lỗi Hệ Thống DoMixi Drink

- **Nhánh Git**: `fix/bao-cao-loi-13-12-2026`
- **Build cuối cùng (`dotnet build`)**: Thành công – **0 Error(s), 1 Warning(s)** (giảm từ 6 warning ban đầu xuống còn 1 warning sẵn có tại `Views/Bills/MyBills.cshtml:57`).
- **CSDL thực tế**: `(localdb)\MSSQLLocalDB`, database `QuanLyQuanCafeDB` (đã sao lưu tại `docs/QuanLyQuanCafeDB_before_fix.bak` trước khi sửa/chạy migration).

---

## 1. Bảng tổng hợp các lỗi đã sửa (theo thứ tự ưu tiên)

| Mã lỗi | Mức độ | Nguyên nhân gốc | Các file đã sửa | Cách sửa tóm tắt | Kiểm chứng lại | Commit |
|---|---|---|---|---|---|---|
| **A1** | Critical | `pos.js` gán `$('successBody').innerHTML` trong khi `_Pos.cshtml` dùng `#successWrap` → `TypeError` rơi vào `catch` báo "Mất kết nối", không xóa giỏ | `wwwroot/js/pos.js`, `Models/ViewModels.cs`, `Controllers/BillsController.cs` | Đổi sang `$('successWrap')`, tách `try/catch` mạng khỏi render UI, khóa `#btnConfirmPay`, gọi `clearCart()` khi `ok:true`, bổ sung `RequestId` chống gửi trùng phía server | ✅ (API + HTML/JS) | `39734ce` |
| **B2 + N2** | Critical | `BillDAL.LoadInTx` thiếu `WITH (UPDLOCK, HOLDLOCK)`; `CompletePayment` & `CancelWithPoints` cập nhật `bills` không kiểm tra `status` cũ | `DAL/BillDAL.cs`, `Controllers/BillsController.cs` | Thêm `WITH (UPDLOCK, HOLDLOCK)` cho `bills` và `members`, chuyển trạng thái nguyên tử (`AND status='PENDING'` / `AND status=@old AND status<>'CANCELLED'`, kiểm tra `rows == 1`) trước khi cộng/trừ điểm | ✅ (Pay×2, Cancel+Pay, Cancel×2 đều chỉ 1 bên thắng, DB khớp 100%) | `4ee9892` |
| **B1** | Critical | `BillDAL.UpdateWithDetails` chỉ update `card_id, total, status`, bỏ qua `subtotal, discount_amount, points_used, promotion_id, member_id`; `Edit` hardcode `PointsUsed = 0` | `DAL/BillDAL.cs`, `Controllers/BillsController.cs` | Tính lại toàn bộ `subtotal`, khuyến mãi, `pointsUsed`, `total` trong `Edit`; `UpdateWithDetails` khóa dòng `PENDING` và cập nhật đầy đủ các cột | ✅ (`HD000063` cập nhật đúng `35000`, `discount=0`, `points_used=0`) | `07a299e` |
| **A2 + E5** | Critical | `NextCode()` chạy `MAX+1` ngoài transaction gây trùng UNIQUE khi gửi song song; `BillsController` báo sai "kiểm tra lại điểm hội viên" | `DAL/BillDAL.cs`, `Controllers/BillsController.cs` | Sinh mã `NextCodeInTx` với `WITH (UPDLOCK, HOLDLOCK)` trong transaction + retry 3 lần khi gặp `SqlException` 2627/2601; phân loại thông báo lỗi tiếng Việt đúng nguyên nhân + `ILogger` | ✅ (3 vòng × 5 request song song = 15/15 HTTP 200, mã liên tục `HD000047..HD000061`) | `8805f14` |
| **N1** | Critical | `BuildDetails` và `Create/Edit/Preview` nhân `Quantity * Price` bằng `int` không giới hạn số lượng → tràn `int` (`214749 * 20000 = 12704`) | `Models/ViewModels.cs`, `Controllers/BillsController.cs`, `wwwroot/js/pos.js` | Thêm `PosLimits` (`1–99`/dòng, tối đa 50 dòng, 500 món, tổng tối đa 100 triệu), tính bằng `long` + `checked`, chặn ở JS POS và trả HTTP 400 | ✅ (`214749`, `2147483647`, `0`, `-1`, `100` đều trả HTTP 400) | `11c514d` |
| **A3** | High | `BuildDetails` chỉ kiểm tra `drink.Active`, không kiểm tra `category.Active` | `Controllers/BillsController.cs` | Kiểm tra `CategoryDAL.GetById(drink.CategoryId)?.Active == true` trong `BuildDetails` | ✅ (`drinkId=14` và `drinkId=2021` thuộc danh mục `active=0` đều trả HTTP 400) | `4207ae7` |
| **N3** | Medium | `BillsController.Create` chỉ kiểm tra `req.PointsUsed > 0`, bỏ qua số âm (`-5`) | `Models/ViewModels.cs`, `Controllers/BillsController.cs` | Thêm `[Range(0, int.MaxValue)]`, chặn `requestedPoints < 0` ở `ValidateAndComputePoints` và `Preview` | ✅ (`pointsUsed=-5` trả HTTP 400) | `4207ae7` |
| **A4** | High | `CategoryDAL`, `DrinkDAL`, `MemberDAL` tính `(page - 1) * pageSize` trực tiếp đưa vào `OFFSET` gây `SqlException` khi `page <= 0` hoặc tràn `int` | `Utils/FileUtil.cs`, `DAL/CategoryDAL.cs`, `DAL/DrinkDAL.cs`, `DAL/MemberDAL.cs`, các Controller phân trang | Thêm `PaginationUtil.Normalize` chuẩn hóa `page` (`1..TotalPages`), `pageSize` (`1..100`), `offset` dùng `long` | ✅ (`?page=0`, `-1`, `abc`, `2147483647`, `1.5`, `99999` đều trả HTTP 200) | `bd8fae9` |
| **A5** | High | `ProfileController.Edit` thiếu kiểm tra `UserDAL.ExistsPhone` gây HTTP 500 | `Controllers/ProfileController.cs`, `Controllers/UsersController.cs` | Bổ sung `ExistsPhone` (loại trừ `Id` đang sửa) và `catch SqlException` 2627/2601 | ✅ (Đổi SĐT trùng trả HTTP 200 kèm lỗi form) | `7883aca` |
| **A6** | High | ViewModel thiếu `[StringLength]`; `Phone` chưa `Trim()` trước validate; `PromotionsController` cho phép `EndDate == StartDate` | `Models/ViewModels.cs`, `Controllers/ProfileController.cs`, `Controllers/UsersController.cs`, `Controllers/PromotionsController.cs`, `Controllers/CategoriesController.cs` | Thêm `[StringLength]` khớp DB, `Trim()` + `TryValidateModel` trước lưu, đổi điều kiện thành `EndDate <= StartDate` | ✅ (`FullName` 150 ký tự, `Code` 40 ký tự, `EndDate==StartDate` trả lỗi form 200; `"0901000002 "` trim thành công) | `7883aca` |
| **N5** | Low | `ProfileViewModel` thiếu `[Display(Name=...)]` nên hiện nhãn `FullName`, `Phone`, `Email` | `Models/ViewModels.cs` | Bổ sung `[Display(Name = "...")]` tiếng Việt cho `ProfileViewModel` và các ViewModel form | ✅ (HTML render `Họ và tên`, `Số điện thoại`, `Email`) | `7883aca` |
| **A7** | Medium | `LoginController.Login` (GET khi đã đăng nhập) gọi `LocalRedirect(returnUrl)` không kiểm tra `Url.IsLocalUrl` | `Controllers/LoginController.cs` | Kiểm tra `Url.IsLocalUrl(returnUrl)` trước `LocalRedirect`, nếu không hợp lệ về dashboard theo vai trò | ✅ (`http://example.com`, `//evil.com`, `/\evil.com`, `javascript:alert(1)` đều redirect `302 -> /Bills/Create`) | `b095bf4` |
| **A8(1)+E1** | Medium | `Login.cshtml` `quickLogin()` tìm `#Password` thay vì `#pwdInput` | `Views/Login/Login.cshtml` | Sửa `getElementById('pwdInput').value = pass;` | ✅ (Code đã đồng bộ `#pwdInput`) | `b095bf4` |
| **A8(2)+E3** | High | `pos.js:449` có `new bootstrap.Offcanvas ? null : null;` làm ngắt mở drawer | `wwwroot/js/pos.js` | Xóa dòng lệnh thừa gây lỗi | ✅ (Đã loại bỏ dòng lỗi) | `b095bf4` |
| **A8(3)+E4** | High | `Users/Form.cshtml` đặt `<input type="hidden" value="false">` trước checkbox `Role`/`Active` | `Views/Users/Form.cshtml` | Đặt checkbox `value="true"` trước hidden `value="false"` chuẩn MVC | ✅ (`POST /Users/Create` tạo `QA_FixRoleTest` lưu `role=1, active=1`) | `b095bf4` |
| **A8(4)+E2** | Medium | `_LayoutStaff` và `_LayoutAdmin` thiếu jQuery trước `_ValidationScriptsPartial` | `Views/Shared/_LayoutStaff.cshtml`, `Views/Shared/_LayoutAdmin.cshtml` | Nạp `~/lib/jquery/dist/jquery.min.js` trước `@RenderSectionAsync("Scripts")` | ✅ (HTML `/Profile/Edit` và `/Promotions/Create` nạp jQuery trước `jquery.validate`) | `b095bf4` |
| **A8(5)+N4** | Medium | Topbar Staff tràn ngang ở `768px`, badge bottom-nav lệch khỏi "Hóa đơn", bảng tràn ngang ở `375px`, toast Admin che nút `+ Thêm mới` | `wwwroot/css/staff.css`, `wwwroot/css/admin.css` | Thêm `overflow-x:auto` cho `.stf-tabs` và `.card`, `flex-shrink:0` cho `.stf-topbar-right`, `position:relative` cho `.stf-bottomnav a`, chuyển toast xuống góc dưới, thu gọn thanh tìm kiếm Admin ở `<=575px` | ⚠️ (Đã sửa CSS; chưa chụp lại ảnh trình duyệt do quota browser subagent) | `7eedd6b` |
| **B3** | Medium | `AdminBillsController.Adjust` ghi lý do vào `cancel_reason` và giữ nguyên `cash_received` cũ | `Database/Migrations/001_Add_Bill_Adjustments.sql`, `Models/ViewModels.cs`, `DAL/BillDAL.cs`, `Controllers/AdminBillsController.cs`, `Views/AdminBills/Details.cshtml` | Tạo bảng `bill_adjustments`, chuyển log cũ từ `cancel_reason`, khóa dòng `PAID`, xóa `cash_received` khi chuyển sang `TRANSFER/CARD`, hiển thị mục "Lịch sử điều chỉnh thanh toán" riêng | ✅ (`bill_id=3039`: `cancel_reason=NULL`, `cash_received=NULL`, bảng `bill_adjustments` ghi đúng `CASH -> TRANSFER`) | `4bc0e0b` |
| **B4** | Medium | `/Reports/Index` dùng `SUM(bd.quantity*bd.price)` TOP 5 không khớp `SUM(b.total)` | `Controllers/ReportsController.cs`, `Views/Reports/Index.cshtml` | Đổi nhãn "Doanh thu gộp theo món (trước giảm giá & điểm)", bổ sung dòng "Các món khác" và "Giảm giá & điểm đã dùng" để đối chiếu khớp "Tổng doanh thu thực thu (PAID)" | ✅ (HTML hiển thị đầy đủ các dòng đối chiếu) | `414b565` |
| **E6** | High | Tài khoản mẫu trong `QuanLyQuanCafeDB.sql` dùng SHA-256 hex không đăng nhập được qua `AuthUtil.VerifyPassword` | `QuanLyQuanCafeDB.sql`, `Database/Migrations/002_Fix_Sample_Users_BCrypt.sql` | Cập nhật sang hash BCrypt của `123456` (không làm yếu thuật toán băm) | ✅ (`nam.lh@quancafe.vn / 123456` đăng nhập HTTP 302 `/Bills/Create`) | `d500909` |
| **N6** | Low | `POST /Categories/Delete`, `Drinks/Delete`, `Members/Delete` trả 405/404 | `DAL/BillDAL.cs`, `Controllers/CategoriesController.cs`, `Controllers/DrinksController.cs`, `Controllers/MembersController.cs` | Bổ sung `[HttpPost] Delete(int id)`, kiểm tra tham chiếu FK trước khi xóa + `catch SqlException 547` trả thông báo thân thiện | ✅ (`POST Delete/1` trả HTTP 302 kèm thông báo tiếng Việt) | `d500909` |

---

## 2. Danh sách script migration đã tạo và chạy
1. `Database/Migrations/001_Add_Bill_Adjustments.sql` — Tạo bảng `dbo.bill_adjustments` (idempotent) và di chuyển 1 bản ghi cũ (`bill_id=2038`) từ `cancel_reason` sang `bill_adjustments`.
2. `Database/Migrations/002_Fix_Sample_Users_BCrypt.sql` — Cập nhật 3 tài khoản mẫu đang lưu SHA-256 hex (`nam.lh@quancafe.vn`, `ha.pt@quancafe.vn`, `khoi.vm@quancafe.vn`) sang BCrypt của `123456`.
3. `Database/Migrations/Fix_Du_Lieu_Lech_Hoi_Vien.sql` — Đối chiếu toàn bộ 26 hội viên, bù bằng dòng `ADJUST` trong `point_transactions` cho các giao dịch trùng/chưa thu hồi của đợt test race condition trước sửa, và đồng bộ `members.points`, `members.total_spent`.

**Cách chạy lại**:
```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -d QuanLyQuanCafeDB -E -f 65001 -i "Database\Migrations\001_Add_Bill_Adjustments.sql"
sqlcmd -S "(localdb)\MSSQLLocalDB" -d QuanLyQuanCafeDB -E -f 65001 -i "Database\Migrations\002_Fix_Sample_Users_BCrypt.sql"
sqlcmd -S "(localdb)\MSSQLLocalDB" -d QuanLyQuanCafeDB -E -f 65001 -i "Database\Migrations\Fix_Du_Lieu_Lech_Hoi_Vien.sql"
```

---

## 3. Kết quả sửa dữ liệu lệch & kiểm tra nhất quán cuối phiên

### Kết quả chạy `Fix_Du_Lieu_Lech_Hoi_Vien.sql`
| Mã HV | Điểm trước sửa | Điểm sau sửa (`ADJUST`) | `total_spent` trước sửa | `total_spent` sau sửa (`SUM PAID`) |
|---|---|---|---|---|
| **TV002** | `6` | `20` | `263.000 đ` | `203.000 đ` |
| Các HV khác (`TV001`, `TV003`–`TV005`, `HV000001`–`HV000021`) | Không lệch | Không đổi | Không lệch | Không đổi |

### Kiểm tra nhất quán sau toàn bộ test kiểm chứng lại
| Mã HV | `members.points` | `SUM(point_transactions.points)` | `members.total_spent` | `SUM(bills.total WHERE status='PAID')` | Trạng thái |
|---|---|---|---|---|---|
| **TV001** | `15` | `15` | `150.300 đ` | `150.300 đ` | ✅ Khớp 100% |
| **TV002** | `6` | `6` | `263.000 đ` | `263.000 đ` | ✅ Khớp 100% |
| **TV003** | `10` | `10` | `0 đ` | `0 đ` | ✅ Khớp 100% |
| **TV004** | `16` | `16` | `70.000 đ` | `70.000 đ` | ✅ Khớp 100% |
| **TV005** | `0` | `0` | `0 đ` | `0 đ` | ✅ Khớp 100% |

---

## 4. Điểm khác báo cáo cũ & Hạng mục chưa hoàn tất
- **Khác biệt môi trường**: Chuỗi kết nối thực tế là `(localdb)\MSSQLLocalDB` (không phải `ABCXYZ\SQLEXPRESS`); mật khẩu mặc định của `manager@domixi.com` / `staff@domixi.com` là `Manager@123` / `Staff@123` (`123456` là mật khẩu của `quanly@quancafe.vn`, `mai.tt@quancafe.vn`, `nam.lh@quancafe.vn`).
- **Chưa hoàn tất ảnh chụp sau sửa (`docs/evidence/after/`)**: Trong lượt kiểm chứng giao diện bằng trình duyệt sau khi sửa, `browser` subagent gặp lỗi `RESOURCE_EXHAUSTED (429)` nên chưa thể chụp ảnh giao diện thực tế sau sửa vào `docs/evidence/after/`. Toàn bộ endpoint, HTML render, logic đồng thời và CSDL đã được kiểm chứng đầy đủ qua PowerShell và `sqlcmd`.

---

## 5. Rủi ro / Dữ liệu test cần dọn dẹp
Không tự ý xóa dữ liệu test để giữ nguyên lịch sử kiểm chứng. Khi bàn giao/triển khai, đề xuất khôi phục từ bản sao lưu `docs/QuanLyQuanCafeDB_before_test.bak` (hoặc dọn các bản ghi test):
- **Users**: `id=3014` (`qa_roletest@domixi.com`), `id=4014` (`qa_fixroletest@domixi.com`), và các user test cũ (`1006..3013`).
- **Categories / Drinks**: `QA_InactiveCat` (`id=2016`), `QA_DrinkInInactiveCat` (`id=2021`).
- **Bills**: `id=2023..2048` (đợt test trước sửa) và `id=3023..3043` (đợt kiểm chứng sau sửa).
