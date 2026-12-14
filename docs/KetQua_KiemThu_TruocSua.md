# Báo Cáo Kiểm Thử Hệ Thống DoMixi Drink (Trước Khi Sửa Lỗi)

## 1. Thông tin môi trường & Chuẩn bị
- **Dự án**: `NET108_LAB3_NHOM2_SD22301` (ASP.NET Core MVC – DoMixi Drink)
- **SDK / Runtime**: .NET SDK `10.0.402` (`net10.0`)
- **URL kiểm thử**: `http://localhost:5027` (`ASPNETCORE_ENVIRONMENT=Development`)
- **CSDL thực tế**: `(localdb)\MSSQLLocalDB`, database `QuanLyQuanCafeDB` (SQL Server 2025 Express `17.0.4025.3`) — *Lưu ý: `appsettings.json` cấu hình `(localdb)\MSSQLLocalDB`, không phải `ABCXYZ\SQLEXPRESS`.*
- **Bản sao lưu DB trước khi test**: `C:\Users\Admin\Desktop\NET108_LAB3_NHOM2_SD22301\docs\QuanLyQuanCafeDB_before_test.bak` (809 pages, 0.105s)
- **Thời điểm test**: 2026-12-14 18:45 – 19:08 (+07:00)
- **Kết quả `dotnet build`**: Thành công – **0 Error(s), 6 Warning(s)** (`CS8602` tại `Controllers/CategoriesController.cs:49,77`; `CS8604` tại `DAL/BillDAL.cs:232,233,277` và `Views/Bills/MyBills.cshtml:57`).
- **Cơ chế Anti-Forgery**: Hầu hết các action `POST` đều gắn `[ValidateAntiForgeryToken]` (riêng `BillsController.Preview` không gắn). Khi gửi request thủ công cần lấy `__RequestVerificationToken` từ form HTML hoặc gửi header `RequestVerificationToken` kèm cookie xác thực.
- **Tài khoản test**:
  - `manager@domixi.com` / `Manager@123` (role=1) & `staff@domixi.com` / `Staff@123` (role=0). *(Lưu ý: `Login.cshtml:12-13` và `Program.cs:58-61` seed mật khẩu là `Manager@123` và `Staff@123`, không phải `123456` như ghi chú ban đầu; `123456` chỉ dùng cho tài khoản cũ như `quanly@quancafe.vn`).*

---

## 2. Bảng tổng hợp kết quả

| Mã lỗi | Mô tả ngắn | Kết quả | Khác báo cáo cũ? | Mức độ | File:dòng thực tế |
|---|---|---|---|---|---|
| **A1** | POS thanh toán xong báo "Mất kết nối", bấm lần 2 tạo đơn trùng | ✅ Tái hiện được | Không | Critical | `wwwroot/js/pos.js:484,493-495,586`; `Views/Bills/_Pos.cshtml:185` |
| **A2** | Tạo đơn đồng thời trùng mã hóa đơn (`NextCode` MAX+1) | ✅ Tái hiện được | Không | Critical | `DAL/BillDAL.cs:484-488,218-260`; `Controllers/BillsController.cs:81,94-95` |
| **A3** | Bán món ngừng kinh doanh (`drinkId=14`, `active=0`) | ⚠️ Tái hiện một phần | Có (bổ sung lỗ hổng danh mục `active=0`) | High | `Controllers/BillsController.cs:325-326` |
| **A4** | Phân trang `?page=0`, `?page=-1`, `?page=2147483647` gây HTTP 500 | ✅ Tái hiện được | Không (bổ sung `2147483647` cũng 500) | High | `DAL/CategoryDAL.cs:115`; `DAL/MemberDAL.cs:172`; `DAL/DrinkDAL.cs:127` |
| **A5** | `/Profile/Edit` đổi SĐT trùng gây HTTP 500 (thiếu `ExistsPhone`) | ✅ Tái hiện được | Không | High | `Controllers/ProfileController.cs:38-45` |
| **A6** | Input bất thường: `FullName` 150 ký tự, `Code` 40 ký tự, `EndDate==StartDate` → 500 | ✅ Tái hiện được | Không | High | `Models/ViewModels.cs:61-70,217-248`; `Controllers/PromotionsController.cs:108-112` |
| **A7** | Đã đăng nhập, `GET /Login/Login?returnUrl=http://example.com` → HTTP 500 | ✅ Tái hiện được | Không | Medium | `Controllers/LoginController.cs:33-39` |
| **A8(1)** | Nút demo "Nhân viên"/"Quản lý" lỗi Console `TypeError` (`#Password` vs `#pwdInput`) | ✅ Tái hiện được | Không | Medium | `Views/Login/Login.cshtml:78,141` |
| **A8(2)** | Drawer "Phiếu chờ" / "Hóa đơn hôm nay" trên POS không mở | ✅ Tái hiện được | Không | High | `wwwroot/js/pos.js:446-467` (dòng `449` + CSS/handler) |
| **A8(3)** | `/Users/Create` tick "Quản lý" + "Hoạt động" nhưng lưu `role=0, active=0` | ✅ Tái hiện được | Không | High | `Views/Users/Form.cshtml:37-46` |
| **A8(4)** | Console `jQuery is not defined` ở `/Profile/Edit` & `/Promotions/Create` | ✅ Tái hiện được | Không | Medium | `Views/Shared/_LayoutStaff.cshtml:97-111`; `Views/Shared/_LayoutAdmin.cshtml` |
| **A8(5)** | Tràn ngang làm mất avatar ở topbar POS / MyBills (tại `768px`) | ✅ Tái hiện được | Không (xảy ra rõ ở `768px`) | Medium | `Views/Shared/_LayoutStaff.cshtml:35-80`; `wwwroot/css/staff.css` |
| **B1** | Sửa đơn chờ làm lệch `subtotal`, `discount_amount`, `points_used`, `promotion_id` | ✅ Tái hiện được | Không | Critical | `DAL/BillDAL.cs:274-279`; `Controllers/BillsController.cs:121-148` |
| **B2** | Thanh toán 2 lần đồng thời nhân đôi điểm & `total_spent` | ✅ Tái hiện được | Không | Critical | `DAL/BillDAL.cs:311-338,382-414,448-457` |
| **B3** | Điều chỉnh phương thức thanh toán ghi đè vào `cancel_reason`, giữ `cash_received` cũ | ✅ Tái hiện được | Không | Medium | `Controllers/AdminBillsController.cs:88`; `DAL/BillDAL.cs:493-499` |
| **B4** | Báo cáo `/Reports/Index`: "Top Items" (`bd.quantity*bd.price`, TOP 5) lệch "Tổng doanh thu" (`b.total`) | ✅ Tái hiện được | Không | Medium | `Controllers/ReportsController.cs:145-165` |
| **E1** | Nút đăng nhập nhanh lỗi do id sai (`#Password` vs `#pwdInput`) | ✅ Tái hiện được | Không | Medium | `Views/Login/Login.cshtml:78,141` |
| **E2** | Thiếu jQuery trong `_LayoutStaff` và `_LayoutAdmin` | ✅ Tái hiện được | Không | Medium | `Views/Shared/_LayoutStaff.cshtml`; `Views/Shared/_LayoutAdmin.cshtml` |
| **E3** | Drawer POS hỏng (`new bootstrap.Offcanvas ? null : null;`) | ✅ Tái hiện được | Không | High | `wwwroot/js/pos.js:449` |
| **E4** | Form tạo/sửa nhân viên đảo ngược/mất giá trị checkbox Role/Active | ✅ Tái hiện được | Không | High | `Views/Users/Form.cshtml:37-46` |
| **E5** | Thông báo lỗi sai nguyên nhân khi trùng mã hóa đơn | ✅ Tái hiện được | Không | Medium | `Controllers/BillsController.cs:95` |
| **E6** | Tài khoản mẫu lưu SHA-256 hex (`nam.lh@quancafe.vn`, ...) không đăng nhập được bằng `123456` | ✅ Tái hiện được | Không | High | `Utils/FileUtil.cs:60-68`; `QuanLyQuanCafeDB.sql` |
| **N1** | **MỚI**: Tràn số nguyên `int` khi đặt số lượng lớn (`qty=214749` → 12.704đ) | ✅ Lỗi mới | — | Critical | `Controllers/BillsController.cs:33,324-335` |
| **N2** | **MỚI**: Hủy + Thanh toán đồng thời & Hủy + Hủy đồng thời gây sai lệch điểm / double reverse | ✅ Lỗi mới | — | Critical | `DAL/BillDAL.cs:343-380,382-414` |
| **N3** | **MỚI**: `pointsUsed` âm (`-5`) bị bỏ qua âm thầm, vẫn tạo hóa đơn HTTP 200 | ✅ Lỗi mới | — | Medium | `Controllers/BillsController.cs:52` |
| **N4** | **MỚI**: Bảng Admin/Staff tràn ngang tại `375px`, badge bottom-nav lệch vị trí | ✅ Lỗi mới | — | Medium | `Views/Shared/_LayoutStaff.cshtml:88-95`; `Views/Shared/_LayoutAdmin.cshtml` |
| **N5** | **MỚI**: `/Profile/Edit` hiển thị nhãn tiếng Anh (`FullName`, `Phone`, `Email`) | ✅ Lỗi mới | — | Low | `Models/ViewModels.cs:57-71` |
| **N6** | **MỚI**: Xóa Danh mục/Đồ uống/Hội viên có FK trả về HTTP 405 / 404 thay vì thông báo thân thiện | ✅ Lỗi mới | — | Low | `Controllers/CategoriesController.cs`; `DrinksController.cs`; `MembersController.cs` |

---

## 3. Chi tiết xác minh các lỗi cũ

### A1. POS thanh toán xong không hiện màn hình success → bấm lần 2 tạo hóa đơn trùng
- **Kết quả**: ✅ Tái hiện được (Critical)
- **Các bước tái hiện**:
  1. Đăng nhập `staff@domixi.com` / `Staff@123`, mở `/Bills/Create`.
  2. Thêm 1× "Cà phê đen" (`20.000 ₫`) vào giỏ.
  3. Bấm "Thanh toán" (`#btnPay`), chọn "Tiền mặt", bấm "Đủ tiền", bấm "Xác nhận thanh toán" (`#btnConfirmPay`).
  4. Quan sát kết quả, sau đó bấm `#btnConfirmPay` thêm lần thứ 2.
- **Kết quả mong đợi**: Hiện màn hình thanh toán thành công với mã hóa đơn và nút in/đóng, đồng thời xóa giỏ hàng.
- **Kết quả thực tế**:
  - Lần 1: `POST /Bills/Create` trả về **HTTP 200 OK** (`{"ok":true,"id":2047,"code":"HD000045","total":20000}`), nhưng modal hiện `"Mất kết nối, vui lòng thử lại"`, toast hiện `"Mất kết nối, thử lại"`, giỏ hàng **không bị xóa**.
  - Lần 2: `POST /Bills/Create` tiếp tục trả về **HTTP 200 OK** và tạo hóa đơn trùng `id=2048` (`HD000046`).
- **Ảnh bằng chứng**:
  - `docs/evidence/before/A1_pos_pay_error_1.png`
  - `docs/evidence/before/A1_pos_pay_duplicate_2.png`
- **Nguyên nhân gốc rễ**: `wwwroot/js/pos.js:586` gọi `$('successBody').innerHTML = ...` trong khi `Views/Bills/_Pos.cshtml:185` chỉ có `<div id="successWrap" class="d-none"></div>` (không có `#successBody`). Lệnh gán `null.innerHTML` ném `TypeError`, bị khối `try/catch` tại `pos.js:493-495` bắt lại và hiển thị thông báo mất kết nối giả.

### A2 & E5. Tạo đơn đồng thời bị trùng mã hóa đơn & thông báo lỗi sai nguyên nhân
- **Kết quả**: ✅ Tái hiện được (Critical / Medium)
- **Các bước tái hiện**: Gửi 5 request `POST /Bills/Create` song song (`Task.WaitAll`) bằng PowerShell với cookie nhân viên và `RequestVerificationToken`. Lặp lại 3 vòng.
- **Kết quả thực tế**:
  - Vòng 1: 2 thành công (`HD000029`, `HD000030`), 3 lỗi **HTTP 400**: `{"ok":false,"message":"Lưu phiếu thất bại (kiểm tra lại điểm hội viên)"}`.
  - Vòng 2: 2 thành công (`HD000031`, `HD000032`), 3 lỗi **HTTP 400** cùng thông báo trên.
  - Vòng 3: 3 thành công (`HD000033`, `HD000034`, `HD000035`), 2 lỗi **HTTP 400** cùng thông báo trên.
  - Lưu ý: các đơn này **không gắn hội viên** nhưng vẫn báo `"kiểm tra lại điểm hội viên"` (xác nhận **E5**).
- **Nguyên nhân gốc rễ**: `BillsController.cs:81` gọi `BillDAL.NextCode()` (`DAL/BillDAL.cs:484-488`, dùng `MAX(...) + 1` ngoài transaction). Các luồng song song lấy cùng mã `HDxxxxxx`, vi phạm ràng buộc `UNIQUE` trên `bills.code` khi `INSERT`, `CreateWithDetails` (`DAL/BillDAL.cs:253-257`) catch và trả `0`, `BillsController.cs:95` trả thông báo cố định sai nguyên nhân.

### A3. Bán món ngừng kinh doanh (và danh mục ngừng kinh doanh)
- **Kết quả**: ⚠️ Tái hiện một phần (High)
- **Kết quả thực tế**:
  - Với `drinkId=14` (`active=0`): `POST /Bills/Create` trả về **HTTP 400** `{"ok":false,"message":"Có món không tồn tại hoặc đã ngừng bán"}` (đã chặn đúng như báo cáo cũ).
  - **Mở rộng danh mục `active=0`**: Tạo danh mục `QA_InactiveCat` (`id=2016, active=0`) và đồ uống `QA_DrinkInInactiveCat` (`id=2021, active=1`). Gửi `POST /Bills/Create` với `drinkId=2021` → **HTTP 200 OK** (`{"ok":true,"id":2043,"code":"HD000041","total":30000}`)!
- **Nguyên nhân gốc rễ**: `BillsController.BuildDetails` (`Controllers/BillsController.cs:325-326`) chỉ kiểm tra `drink == null || !drink.Active`, không kiểm tra `Category.Active`.

### A4. Phân trang lỗi với `page <= 0` hoặc tràn số nguyên
- **Kết quả**: ✅ Tái hiện được (High)
- **Kết quả thực tế**:
  - `/Categories/Index`, `/Members/Index`, `/Drinks/Index` với `?page=0`, `?page=-1`, và `?page=2147483647` (tràn số `(page - 1) * pageSize` thành số âm) đều trả về **HTTP 500**.
  - `?page=abc`, `?page=1.5` trả về **HTTP 200** (model binder fallback về `page=1`).
  - `/AdminBills/Index`, `/Bills/MyBills`, `/Users/Index`, `/Promotions/Index` trả về **HTTP 200** với mọi giá trị trên.
- **Nguyên nhân gốc rễ**: `DAL/CategoryDAL.cs:115`, `DAL/MemberDAL.cs:172`, `DAL/DrinkDAL.cs:127` tính trực tiếp `(page - 1) * pageSize` đưa vào `OFFSET @n ROWS` của SQL Server mà không chặn `page < 1` hoặc tràn `int`.

### A5. Đổi SĐT trùng ở `/Profile/Edit` gây HTTP 500
- **Kết quả**: ✅ Tái hiện được (High)
- **Các bước tái hiện**: Staff (`id=7`) gửi `POST /Profile/Edit` với `Phone = "0900000001"` (SĐT của Manager `id=6`).
- **Kết quả thực tế**: Server trả về **HTTP 500** do vi phạm `UNIQUE` constraint trên `users.phone`.
- **Nguyên nhân gốc rễ**: `Controllers/ProfileController.cs:38-45` chỉ gọi `UserDAL.ExistsEmail(model.Email, model.Id)`, thiếu kiểm tra `UserDAL.ExistsPhone(model.Phone.Trim(), model.Id)`.

### A6. Input bất thường trên `/Profile/Edit` và `/Promotions/Create`
- **Kết quả**: ✅ Tái hiện được (High)
- **Kết quả thực tế**:
  - `/Profile/Edit` với `FullName` 150 ký tự → **HTTP 500** (string truncation).
  - `/Profile/Edit` với `Phone = "0900000002 "` (khoảng trắng cuối) → **HTTP 200** kèm lỗi validation `"Số điện thoại phải gồm 10 chữ số"` do chưa `Trim()` trước khi validate regex.
  - `/Promotions/Create` với `EndDate == StartDate` (`2026-12-20T00:00`) → **HTTP 500** (vi phạm check constraint `CK_promotions_dates`).
  - `/Promotions/Create` với `Code` 40 ký tự → **HTTP 500** (string truncation).
  - `/Promotions/Create` với `EndDate < StartDate` → **HTTP 200** (báo lỗi validation đúng).
- **Nguyên nhân gốc rễ**: `Models/ViewModels.cs:61-70,217-248` thiếu `[StringLength]`; `Controllers/PromotionsController.cs:108` dùng `m.EndDate < m.StartDate` thay vì `<=`.

### A7. Open Redirect / HTTP 500 tại `GET /Login/Login?returnUrl=...` khi đã đăng nhập
- **Kết quả**: ✅ Tái hiện được (Medium)
- **Kết quả thực tế**: Khi đã đăng nhập Staff, truy cập `GET /Login/Login?returnUrl=http://example.com`, `//evil.com`, `/\evil.com`, `javascript:alert(1)` đều trả về **HTTP 500** (`InvalidOperationException: The supplied URL is not local`).
- **Nguyên nhân gốc rễ**: `Controllers/LoginController.cs:33-39` gọi `LocalRedirect(returnUrl)` mà không kiểm tra `Url.IsLocalUrl(returnUrl)` (trong khi `POST Login` ở dòng 80 có kiểm tra).

### A8 & E1–E4. Các lỗi tương tác UI
1. **A8(1) / E1 (Nút đăng nhập nhanh)**: ✅ Tái hiện được. Bấm "Nhân viên" hoặc "Quản lý" trên `/Login/Login` gây Console `Uncaught TypeError: Cannot set properties of null (setting 'value')` tại `Login.cshtml:141` (`getElementById('Password')` trong khi input có `id="pwdInput"` ở dòng 78). Ảnh: `docs/evidence/before/E1_A8_1_login_quick_btn.png`, `E1_A8_1_login_demo_manager.png`.
2. **A8(2) / E3 (Drawer POS)**: ✅ Tái hiện được. Bấm `#btnPending` / `#btnToday` không mở drawer (`#drawer` giữ nguyên ngoài màn hình `x: 1280`), không gửi bất kỳ request nào tới `/Bills/PendingJson` hay `/Bills/TodayJson`. Nguyên nhân: `wwwroot/js/pos.js:449` có biểu thức lỗi `new bootstrap.Offcanvas ? null : null;` làm ngắt thực thi trước khi thêm class `show` và `fetch`. Ảnh: `docs/evidence/before/A8_2_pos_drawer_pending.png`.
3. **A8(3) / E4 (`/Users/Create` checkbox Role/Active)**: ✅ Tái hiện được. Điền `QA_RoleTest`, tick cả "Quản lý" (`#role`) và "Hoạt động" (`#active`), bấm Lưu → DB lưu `id=3014, role=0, active=0` (hiển thị "Nhân viên" / "Bị khóa"). Nguyên nhân: `Views/Users/Form.cshtml:37-46` đặt `<input type="hidden" value="false">` **trước** `<input type="checkbox" value="true">`, khiến model binder nhận giá trị đầu tiên (`false`). Ảnh: `docs/evidence/before/A8_3_E4_users_create_before.png`, `A8_3_E4_users_index_after.png`.
4. **A8(4) / E2 (`jQuery is not defined`)**: ✅ Tái hiện được. Cả `/Profile/Edit` và `/Promotions/Create` đều báo 2 lỗi Console: `Uncaught ReferenceError: jQuery is not defined` tại `jquery.validate.min.js:4` và `jquery.validate.unobtrusive.min.js:8` do `_LayoutStaff.cshtml` và `_LayoutAdmin.cshtml` không nạp jQuery trước `@RenderSectionAsync("Scripts")`. Ảnh: `docs/evidence/before/A8_4_E2_profile_edit_jquery.png`, `A8_4_E2_promotions_create_jquery.png`.
5. **A8(5) (Tràn ngang topbar POS / MyBills)**: ✅ Tái hiện được tại `768px`. Tại `768x1024`, thanh nav desktop không ẩn/xuống dòng khiến mục "Tổng quan ca" bị cắt và avatar `"N"` bị đẩy ra ngoài khung nhìn (`x: 990..1060 > 768`). Ảnh: `docs/evidence/before/A8_5_pos_768_overflow.png`, `A8_5_mybills_768_overflow.png`.

### B1. Sửa đơn chờ làm lệch điểm / giảm giá
- **Kết quả**: ✅ Tái hiện được (Critical)
- **Các bước tái hiện & Đối chiếu DB**:
  - Trước test: `TV004` (`id=4`) có `points=20`, `total_spent=0`.
  - Tạo đơn chờ `HD000036` (`id=2038`): 2× Trà đào cam sả (`70.000đ`), KM `GIAM10` (`-7.000đ`), `pointsUsed=10` (`-10.000đ`) → `total=53.000đ`.
  - Sửa đơn thành 1× Trà đào cam sả, `pointsUsed=0` → `POST /Bills/Edit/2038` trả **HTTP 200** `{"ok":true,"id":2038,"total":35000}`.
  - Thanh toán `35.000đ` tiền mặt → `POST /Bills/Pay/2038` trả **HTTP 302**.
- **Kết quả DB sau khi thanh toán**:
  ```sql
  SELECT id, code, status, subtotal, discount_amount, points_used, points_earned, total, promotion_id
  FROM bills WHERE id = 2038;
  -- 2038 | HD000036 | PAID | 70000 | 7000 | 10 | 3 | 35000 | 1
  SELECT points, type FROM point_transactions WHERE bill_id = 2038;
  -- -10 REDEEM ; +3 EARN
  SELECT code, points, total_spent FROM members WHERE id = 4;
  -- TV004 | 13 | 35000
  ```
- **Nguyên nhân gốc rễ**: `DAL/BillDAL.cs:274-279` (`UpdateWithDetails`) chỉ `UPDATE bills SET card_id=@1, total=@2, status=@3 WHERE id=@4`, bỏ quên `subtotal`, `discount_amount`, `points_used`, `promotion_id`, `member_id`.

### B2. Thanh toán 2 lần đồng thời nhân đôi điểm & `total_spent`
- **Kết quả**: ✅ Tái hiện được (Critical)
- **Các bước tái hiện**: Tạo 3 đơn chờ cho `TV002` (`id=2`, ban đầu `points=41, total_spent=113000`), mỗi đơn 2× Cà phê đen + `pointsUsed=10` (`total=30.000đ`). Mỗi đơn gửi 2 `POST /Bills/Pay/{id}` song song.
- **Kết quả thực tế & DB**:
  - Vòng 1 (`id=2039`, `HD000037`): cả 2 trả **302**; `point_transactions` ghi **4 dòng** (`-10 REDEEM`, `+3 EARN`, `-10 REDEEM`, `+3 EARN`).
  - Vòng 2 (`id=2040`, `HD000038`): cả 2 trả **302**; `point_transactions` ghi **4 dòng** tương tự.
  - Vòng 3 (`id=2041`, `HD000039`): cả 2 trả **302**; luồng 1 trừ điểm còn `6`, luồng 2 thất bại điều kiện `points >= 10`.
  - Tổng cộng `TV002.total_spent` tăng từ `113.000đ` lên `263.000đ` (tăng `150.000đ` cho 3 đơn `90.000đ`, **lệch +60.000đ**).
- **Nguyên nhân gốc rễ**: `DAL/BillDAL.cs:382-414` (`LoadInTx`) đọc `SELECT` không có `WITH (UPDLOCK, HOLDLOCK)` và câu `UPDATE bills SET status='PAID' ... WHERE id=@4` ở dòng `327` không kiểm tra `AND status='PENDING'`.

### B3. Điều chỉnh phương thức thanh toán ghi sai vào `cancel_reason`
- **Kết quả**: ✅ Tái hiện được (Medium)
- **Kết quả DB** (trên hóa đơn `id=2038` sau khi Manager `POST /AdminBills/Adjust/2038` đổi `CASH` → `TRANSFER`, lý do `"QA_Test_Adjust_B3"`):
  - `payment_method = 'TRANSFER'`, `cash_received = 35000` (vẫn giữ tiền mặt cũ), `cancel_reason = 'Điều chỉnh TT: TRANSFER. Lý do: QA_Test_Adjust_B3'`.
- **Nguyên nhân gốc rễ**: `Controllers/AdminBillsController.cs:88` truyền chuỗi lý do điều chỉnh vào tham số `cancelReason` của `BillDAL.UpdateStatus` (`DAL/BillDAL.cs:493-499`), và `ISNULL(@4, cash_received)` giữ nguyên `cash_received` cũ khi truyền `null`.

### B4. Báo cáo doanh thu `/Reports/Index` không khớp giữa "Tổng doanh thu" và "Top Items"
- **Kết quả**: ✅ Tái hiện được (Medium)
- **Kết quả thực tế** (kỳ `01/12/2026 – 31/12/2026` tại thời điểm kiểm tra trên UI):
  - UI hiển thị **Tổng doanh thu**: `368.000 ₫` (`13` phiếu PAID).
  - UI hiển thị **Top 5 đồ uống bán chạy**: `Bạc xỉu` (`203.000 ₫`) + `Cà phê đen` (`160.000 ₫`) + `Trà đào cam sả` (`35.000 ₫`) = **`398.000 ₫`** (chênh `30.000 ₫`).
- **Ảnh bằng chứng**: `docs/evidence/before/B4_reports_index_2026_12.png`
- **Nguyên nhân gốc rễ**: `Controllers/ReportsController.cs:145` tính `SUM(total)` (sau giảm giá/điểm), trong khi dòng `160-162` lấy `TOP 5` và tính `SUM(bd.quantity * bd.price)` (trước giảm giá/điểm).

### E6. Tài khoản mẫu trong `QuanLyQuanCafeDB.sql` lưu SHA-256 hex không đăng nhập được
- **Kết quả**: ✅ Tái hiện được (High)
- **Kết quả thực tế**: `nam.lh@quancafe.vn` (lưu hash SHA-256 64 ký tự `8D969EEF6ECAD3C29A3A...`) đăng nhập với mật khẩu `123456` → **HTTP 200** (thất bại). Trong khi `quanly@quancafe.vn` (đã rehash sang BCrypt `$2a$11$...`) đăng nhập thành công (`HTTP 302`).
- **Nguyên nhân gốc rễ**: `Utils/FileUtil.cs:60-68` (`AuthUtil.VerifyPassword`) chỉ hỗ trợ hash BCrypt (`$2...`) hoặc plain-text, không hỗ trợ SHA-256 hex.

---

## 4. Danh sách lỗi MỚI phát hiện (Exploratory)

### N1. Tràn số nguyên `int` khi đặt số lượng lớn trên POS (Critical)
- **Các bước tái hiện**: Gửi `POST /Bills/Create` với `drinkId=1` (Cà phê đen `20.000đ`), `quantity=214749`.
- **Kết quả mong đợi**: Chặn số lượng vượt ngưỡng hợp lý hoặc dùng `long` để tính tổng tiền, trả về HTTP 400.
- **Kết quả thực tế**: `214749 * 20000 = 4.294.980.000` tràn 32-bit `int` thành `12.704`. Server trả về **HTTP 200 OK** (`{"ok":true,"id":2044,"code":"HD000042","total":12704}`), tạo hóa đơn bán **214.749 ly cà phê với giá 12.704đ**!
- **Nguyên nhân gốc rễ**: `Controllers/BillsController.cs:33,324` chỉ kiểm tra `item.Quantity <= 0` và tính `d.Quantity * d.Price` bằng kiểu `int` không có `checked`.

### N2. Hủy + Thanh toán đồng thời & Hủy + Hủy đồng thời làm sai lệch điểm (Critical)
- **Các bước tái hiện**:
  1. Tạo đơn chờ `id=2045` (`HD000043`, `TV002`), gửi đồng thời `POST /Bills/Pay/2045` và `POST /AdminBills/Cancel/2045`.
  2. Tạo đơn đã thanh toán `id=2046` (`HD000044`, `TV002`), gửi đồng thời 2× `POST /AdminBills/Cancel/2046`.
- **Kết quả thực tế (DB)**:
  - `HD000043`: Trạng thái là `CANCELLED`, nhưng `point_transactions` vẫn còn `+2 EARN` không bị thu hồi!
  - `HD000044`: Trạng thái `CANCELLED`, nhưng `point_transactions` bị ghi **2 dòng `-2 REVERSE`** (thu hồi điểm 2 lần và trừ `total_spent` 2 lần)!
- **Nguyên nhân gốc rễ**: `DAL/BillDAL.cs:343-380` (`CancelWithPoints`) dùng `LoadInTx` không có khóa `UPDLOCK` và `UPDATE bills SET status='CANCELLED'` ở dòng `369` không kiểm tra `AND status <> 'CANCELLED'`.

### N3. `pointsUsed` âm bị bỏ qua âm thầm trên POS (Medium)
- **Kết quả thực tế**: Gửi `POST /Bills/Create` với `memberId=1, pointsUsed=-5` → **HTTP 200 OK** (`{"ok":true,"id":2042,"code":"HD000040","total":40000}`).
- **Nguyên nhân gốc rễ**: `Controllers/BillsController.cs:52` chỉ kiểm tra `if (member != null && req.PointsUsed > 0)`, không báo lỗi 400 khi `req.PointsUsed < 0`.

### N4. Giao diện Mobile (`375px`) tràn ngang & lệch badge trên nhiều trang (Medium)
- **Kết quả thực tế**:
  - Staff (`375px`): Badge số phiếu chờ (`14`/`17`) ở bottom-nav bị lệch sang phía trên mục "Hội viên" thay vì "Hóa đơn"; bảng `/Bills/MyBills` tràn ngang (`623.84px > 375px`).
  - Admin (`375px`): Tất cả 5 trang danh sách (`/AdminBills/Index`, `/Categories/Index`, `/Drinks/Index`, `/Members/Index`, `/Users/Index`) đều tràn bảng ngang (`427px–1000px > 375px`); nút `"Tìm chức năng…"` đè lên chuông thông báo; toast ở `/Users/Index` che khuất nút `+ Thêm mới`.
- **Ảnh bằng chứng**: `docs/evidence/before/N_mybills_375_responsive.png`, `N_adminbills_375_overflow.png`, `N_members_375_overflow.png`.

### N5. `/Profile/Edit` hiển thị nhãn tiếng Anh thô (Low)
- **Kết quả thực tế**: Form hiển thị nhãn `FullName`, `Phone`, `Email` thay vì tiếng Việt.
- **Nguyên nhân gốc rễ**: `Models/ViewModels.cs:57-71` (`ProfileViewModel`) thiếu thuộc tính `[Display(Name = "...")]`.

### N6. Xóa bản ghi có khóa ngoại trả về HTTP 405 / 404 (Low)
- **Kết quả thực tế**: Gửi `POST /Categories/Delete/1`, `POST /Drinks/Delete/1` trả về **HTTP 405**; `POST /Members/Delete/1` trả về **HTTP 404** thay vì thông báo lỗi thân thiện.

---

## 5. Dữ liệu test đã tạo & Cách khôi phục
- **Users**: `id=3014` (`qa_roletest@domixi.com`, `QA_RoleTest`, `0799998888`, `role=0`, `active=0`).
- **Categories**: `id=2016` (`QA_InactiveCat`, `active=0`).
- **Drinks**: `id=2021` (`QA_DrinkInInactiveCat`, `category_id=2016`, `active=1`).
- **Bills**: `id=2023..2048` (`HD000029..HD000046`).
- **Members bị thay đổi điểm/chi tiêu**: `TV002` (`points: 41 → 6`, `total_spent: 113000 → 263000`), `TV004` (`points: 20 → 13`, `total_spent: 0 → 35000`).
- **Khôi phục DB**: Chạy lệnh `RESTORE DATABASE [QuanLyQuanCafeDB] FROM DISK = N'C:\Users\Admin\Desktop\NET108_LAB3_NHOM2_SD22301\docs\QuanLyQuanCafeDB_before_test.bak' WITH REPLACE;` (sau khi ngắt kết nối ứng dụng).

---

## 6. Kết luận
- **Tổng hợp kết quả**:
  - Xác nhận tái hiện hoàn toàn: **21/22** hạng mục (tính chi tiết A1–A2, A4–A7, A8(1)–(5), B1–B4, E1–E6).
  - Tái hiện một phần: **1/22** (**A3** – món `active=0` đã bị chặn đúng, nhưng món `active=1` thuộc danh mục `active=0` vẫn bán được).
  - Không tái hiện: **0/22**.
  - Lỗi mới phát hiện: **6 lỗi (N1–N6)**.
  - Kiểm tra nhất quán DB cuối phiên: `TV002.total_spent` (`263.000đ`) lệch **+60.000đ** so với tổng hóa đơn `PAID` (`203.000đ`) do lỗi race condition B2.
- **5 lỗi nghiêm trọng nhất cần sửa trước**:
  1. **A1**: Sửa `#successBody` → `#successWrap` (hoặc bổ sung `#successBody`) trong `pos.js` / `_Pos.cshtml` để tránh tạo hóa đơn trùng khi thanh toán POS.
  2. **B2 & N2**: Thêm `WITH (UPDLOCK, HOLDLOCK)` và điều kiện `AND status='PENDING'` / `AND status<>'CANCELLED'` trong `CompletePayment` và `CancelWithPoints`.
  3. **B1**: Cập nhật đầy đủ `subtotal`, `discount_amount`, `points_used`, `promotion_id`, `member_id` trong `BillDAL.UpdateWithDetails`.
  4. **A2 & E5**: Sinh mã hóa đơn an toàn đồng thời (dùng `SEQUENCE` trong SQL Server hoặc retry trong transaction) và sửa thông báo lỗi tại `BillsController.cs:95`.
  5. **N1**: Kiểm tra giới hạn số lượng / dùng `checked` hoặc `long` khi tính tiền trong `BillsController.BuildDetails` để chặn tràn số nguyên `int`.
