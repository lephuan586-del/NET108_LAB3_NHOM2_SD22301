using Microsoft.AspNetCore.Mvc;
using NET108_LAB3_NHOM2_SD22301.DAL;

namespace NET108_LAB3_NHOM2_SD22301.Controllers
{
    [Route("TestDal")]
    public class TestDalController : Controller
    {
        [HttpGet("")]
        public IActionResult Index()
        {
            try
            {
                // 1. Thử nghiệm GetAll() cho cả 12 bảng và đếm số dòng
                var categories = CategoryDAL.GetAll();
                var drinks = DrinkDAL.GetAll();
                var users = UserDAL.GetAll();
                var cards = CardDAL.GetAll();
                var bills = BillDAL.GetAll();
                var billDetails = BillDetailDAL.GetAll();
                var members = MemberDAL.GetAll();
                var pointRules = PointRuleDAL.GetAll();
                var promotions = PromotionDAL.GetAll();
                var shifts = ShiftDAL.GetAll();
                var pointTransactions = PointTransactionDAL.GetAll();
                var workSchedules = WorkScheduleDAL.GetAll();

                // 2. Thử nghiệm GetById(1)
                var categoryById1 = CategoryDAL.GetById(1);
                var drinkById1 = DrinkDAL.GetById(1);
                var userById1 = UserDAL.GetById(1);
                var memberById1 = MemberDAL.GetById(1);
                var promotionById1 = PromotionDAL.GetById(1);
                var shiftById1 = ShiftDAL.GetById(1);
                var pointRuleById1 = PointRuleDAL.GetById(1);

                // 3. Thử nghiệm Insert -> Update -> Delete với CategoryDAL
                var sampleCat = new CategoryDAL
                {
                    Name = "Test_" + DateTime.Now.Ticks,
                    Description = "Danh mục test tạm",
                    Active = true
                };

                // Insert
                int insertedId = sampleCat.Insert();

                // Update
                sampleCat.Name = "Test_Updated";
                sampleCat.Description = "Đã cập nhật";
                bool updateOk = sampleCat.Update();
                var categoryAfterUpdate = CategoryDAL.GetById(insertedId);

                // Delete
                bool deleteOk = CategoryDAL.Delete(insertedId);
                var categoryAfterDelete = CategoryDAL.GetById(insertedId);

                // 4. Thử nghiệm tra cứu hội viên theo số điện thoại (UC14)
                var memberByPhone = MemberDAL.GetByPhone("0912000001");

                // 5. Thử nghiệm lấy khuyến mãi đang áp dụng (UC05)
                var activePromotions = PromotionDAL.GetActiveNow();

                // 6. Thử nghiệm Insert -> Update -> Delete với ShiftDAL
                var sampleShift = new ShiftDAL
                {
                    Name = "Test_" + DateTime.Now.Ticks,
                    StartTime = new TimeSpan(8, 0, 0),
                    EndTime = new TimeSpan(9, 0, 0),
                    Active = true
                };

                // Insert
                int insertedShiftId = sampleShift.Insert();

                // Update
                sampleShift.Name = "Test_Shift_Updated";
                bool shiftUpdateOk = sampleShift.Update();
                var shiftAfterUpdate = ShiftDAL.GetById(insertedShiftId);

                // Delete
                bool shiftDeleteOk = ShiftDAL.Delete(insertedShiftId);
                var shiftAfterDelete = ShiftDAL.GetById(insertedShiftId);

                return Json(new
                {
                    success = true,
                    message = "Kiểm tra toàn bộ DAL thành công!",
                    recordCounts = new
                    {
                        categories = categories.Count,
                        drinks = drinks.Count,
                        users = users.Count,
                        cards = cards.Count,
                        bills = bills.Count,
                        billDetails = billDetails.Count,
                        members = members.Count,
                        pointRules = pointRules.Count,
                        promotions = promotions.Count,
                        shifts = shifts.Count,
                        pointTransactions = pointTransactions.Count,
                        workSchedules = workSchedules.Count
                    },
                    checks = new
                    {
                        bills = bills.Count == 13,
                        billDetails = billDetails.Count == 26,
                        members = members.Count == 5,
                        pointRules = pointRules.Count == 1,
                        promotions = promotions.Count == 4,
                        shifts = shifts.Count == 4,
                        pointTransactions = pointTransactions.Count == 11,
                        workSchedules = workSchedules.Count == 18
                    },
                    getByIdSample = new
                    {
                        category1 = categoryById1,
                        drink1 = drinkById1,
                        user1 = userById1,
                        member1 = memberById1,
                        promotion1 = promotionById1,
                        shift1 = shiftById1,
                        pointRule1 = pointRuleById1
                    },
                    memberByPhoneCheck = new
                    {
                        phone = "0912000001",
                        member = memberByPhone,
                        codeIsTv001 = (memberByPhone != null && memberByPhone.Code == "TV001")
                    },
                    activePromotionsCount = activePromotions.Count,
                    crudTestOnCategory = new
                    {
                        insertedId = insertedId,
                        updateSuccess = updateOk,
                        dataAfterUpdate = categoryAfterUpdate,
                        deleteSuccess = deleteOk,
                        existsAfterDelete = (categoryAfterDelete != null)
                    },
                    crudTestOnShift = new
                    {
                        insertedId = insertedShiftId,
                        updateSuccess = shiftUpdateOk,
                        dataAfterUpdate = shiftAfterUpdate,
                        deleteSuccess = shiftDeleteOk,
                        existsAfterDelete = (shiftAfterDelete != null)
                    }
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    error = ex.Message,
                    stackTrace = ex.StackTrace
                });
            }
        }
    }
}
