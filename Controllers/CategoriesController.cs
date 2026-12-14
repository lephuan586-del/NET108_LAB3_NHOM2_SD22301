using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NET108_LAB3_NHOM2_SD22301.DAL;

namespace NET108_LAB3_NHOM2_SD22301.Controllers
{
    public class CategoriesController : Controller
    {
        private const int PageSize = 10;

        // UC09: danh sách (cả 2 vai trò)
        [HttpGet]
        [Authorize(Policy = "EmployeeOrManager")]
        public IActionResult Index(string? keyword, int page = 1)
        {
            var (items, total) = CategoryDAL.Search(keyword, page, PageSize);
            var pg = Utils.PaginationUtil.Normalize(page, PageSize, total);
            ViewBag.Keyword = keyword;
            ViewBag.Page = pg.Page;
            ViewBag.TotalPages = (int)Math.Ceiling(total / (double)PageSize);
            return View(items);
        }

        // UC09: chi tiết (cả 2 vai trò)
        [HttpGet]
        [Authorize(Policy = "EmployeeOrManager")]
        public IActionResult Details(int id)
        {
            var c = CategoryDAL.GetById(id);
            if (c == null) return NotFound();
            ViewBag.Drinks = DrinkDAL.GetAll().Where(d => d.CategoryId == id).ToList();
            return View(c);
        }

        [HttpGet]
        [Authorize(Policy = "ManagerOnly")]
        public IActionResult Create() => View("Form", new CategoryDAL { Active = true });

        [HttpPost]
        [Authorize(Policy = "ManagerOnly")]
        [ValidateAntiForgeryToken]
        public IActionResult Create(CategoryDAL model)
        {
            model.Name = (model.Name ?? "").Trim();
            model.Description = model.Description?.Trim();
            if (string.IsNullOrWhiteSpace(model.Name))
                ModelState.AddModelError("Name", "Tên danh mục bắt buộc");
            else if (model.Name.Length > 250)
                ModelState.AddModelError("Name", "Tên danh mục tối đa 250 ký tự");
            else if (CategoryDAL.ExistsName(model.Name))
                ModelState.AddModelError("Name", "Tên danh mục đã tồn tại");
            if (model.Description != null && model.Description.Length > 250)
                ModelState.AddModelError("Description", "Mô tả tối đa 250 ký tự");
            if (!ModelState.IsValid) return View("Form", model);

            new CategoryDAL { Name = model.Name, Description = model.Description, Active = model.Active }.Insert();
            TempData["Msg"] = "Thêm danh mục thành công";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [Authorize(Policy = "ManagerOnly")]
        public IActionResult Edit(int id)
        {
            var c = CategoryDAL.GetById(id);
            if (c == null) return NotFound();
            return View("Form", c);
        }

        [HttpPost]
        [Authorize(Policy = "ManagerOnly")]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(CategoryDAL model)
        {
            model.Name = (model.Name ?? "").Trim();
            model.Description = model.Description?.Trim();
            if (string.IsNullOrWhiteSpace(model.Name))
                ModelState.AddModelError("Name", "Tên danh mục bắt buộc");
            else if (model.Name.Length > 250)
                ModelState.AddModelError("Name", "Tên danh mục tối đa 250 ký tự");
            else if (CategoryDAL.ExistsName(model.Name, model.Id))
                ModelState.AddModelError("Name", "Tên danh mục đã tồn tại");
            if (model.Description != null && model.Description.Length > 250)
                ModelState.AddModelError("Description", "Mô tả tối đa 250 ký tự");
            if (!ModelState.IsValid) return View("Form", model);

            var c = CategoryDAL.GetById(model.Id);
            if (c == null) return NotFound();
            c.Name = model.Name;
            c.Description = model.Description;
            c.Active = model.Active;
            c.Update();
            TempData["Msg"] = "Cập nhật danh mục thành công";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [Authorize(Policy = "ManagerOnly")]
        public IActionResult Delete(int id)
        {
            var c = CategoryDAL.GetById(id);
            if (c == null) return NotFound();
            ViewBag.DrinkCount = CategoryDAL.CountDrinks(id);
            return View(c);
        }

        [HttpPost]
        [Authorize(Policy = "ManagerOnly")]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id, bool confirm = true) => DeleteConfirmed(id);

        [HttpPost]
        [Authorize(Policy = "ManagerOnly")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(int id)
        {
            if (CategoryDAL.CountDrinks(id) > 0)
            {
                TempData["Error"] = "Không thể xóa: danh mục đang có đồ uống tham chiếu (có thể chuyển sang ngừng hoạt động)";
                return RedirectToAction(nameof(Index));
            }
            try
            {
                CategoryDAL.Delete(id);
                TempData["Msg"] = "Đã xóa danh mục";
            }
            catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number == 547)
            {
                TempData["Error"] = "Không thể xóa: danh mục đang được sử dụng trong dữ liệu khác";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
