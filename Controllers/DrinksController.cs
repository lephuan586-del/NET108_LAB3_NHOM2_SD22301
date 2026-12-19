using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NET108_LAB3_NHOM2_SD22301.DAL;
using NET108_LAB3_NHOM2_SD22301.Models;
using NET108_LAB3_NHOM2_SD22301.Utils;

namespace NET108_LAB3_NHOM2_SD22301.Controllers
{
    [Authorize(Policy = "ManagerOnly")]
    public class DrinksController : Controller
    {
        private const int PageSize = 10;
        private readonly IWebHostEnvironment _env;

        public DrinksController(IWebHostEnvironment env)
        {
            _env = env;
        }

        // UC10: danh sách + tìm tên + lọc loại
        [HttpGet]
        public IActionResult Index(string? name, int? categoryId, int page = 1)
        {
            var (items, total) = DrinkDAL.Search(name, categoryId, page, PageSize);
            var pg = Utils.PaginationUtil.Normalize(page, PageSize, total);
            ViewBag.Name = name; ViewBag.CategoryId = categoryId;
            ViewBag.Categories = CategoryDAL.GetAll();
            ViewBag.Page = pg.Page;
            ViewBag.TotalPages = (int)Math.Ceiling(total / (double)PageSize);
            return View(items);
        }

        [HttpGet]
        public IActionResult Create()
        {
            ViewBag.Categories = CategoryDAL.GetAll().Where(c => c.Active).ToList();
            return View("Form", new DrinkFormViewModel { Active = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(DrinkFormViewModel model)
        {
            if (!ValidateDrink(model, 0, out string error))
            {
                ModelState.AddModelError("", error);
                ViewBag.Categories = CategoryDAL.GetAll().Where(c => c.Active).ToList();
                return View("Form", model);
            }
            string? img = ResolveDrinkImage(model, null, out string? imgError);
            if (imgError != null)
            {
                ModelState.AddModelError("ImageUrl", imgError);
                ViewBag.Categories = CategoryDAL.GetAll().Where(c => c.Active).ToList();
                return View("Form", model);
            }
            new DrinkDAL
            {
                CategoryId = model.CategoryId,
                Name = model.Name.Trim(),
                Price = model.Price,
                Image = img,
                Description = model.Description,
                Active = model.Active
            }.Insert();
            TempData["Msg"] = "Thêm đồ uống thành công";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            var d = DrinkDAL.GetById(id);
            if (d == null) return NotFound();
            ViewBag.Categories = CategoryDAL.GetAll().Where(c => c.Active || c.Id == d.CategoryId).ToList();
            return View("Form", new DrinkFormViewModel
            {
                Id = d.Id, CategoryId = d.CategoryId, Name = d.Name ?? "", Price = d.Price,
                Description = d.Description, Active = d.Active, CurrentImage = d.Image
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(DrinkFormViewModel model)
        {
            var old = DrinkDAL.GetById(model.Id);
            if (old == null) return NotFound();
            if (!ValidateDrink(model, model.Id, out string error))
            {
                ModelState.AddModelError("", error);
                ViewBag.Categories = CategoryDAL.GetAll().Where(c => c.Active || c.Id == old.CategoryId).ToList();
                return View("Form", model);
            }
            string? img = ResolveDrinkImage(model, old.Image, out string? imgError);
            if (imgError != null)
            {
                ModelState.AddModelError("ImageUrl", imgError);
                ViewBag.Categories = CategoryDAL.GetAll().Where(c => c.Active || c.Id == old.CategoryId).ToList();
                return View("Form", model);
            }

            string? oldImg = old.Image;
            old.CategoryId = model.CategoryId;
            old.Name = model.Name.Trim();
            old.Price = model.Price;
            old.Image = img;
            old.Description = model.Description;
            old.Active = model.Active;
            if (!old.Update())
            {
                TempData["Error"] = "Cập nhật đồ uống thất bại";
                ViewBag.Categories = CategoryDAL.GetAll().Where(c => c.Active || c.Id == old.CategoryId).ToList();
                return View("Form", model);
            }
            // Chỉ xóa ảnh cũ (file local) sau khi Update DB thành công
            if (img != oldImg && !string.IsNullOrEmpty(oldImg) && !oldImg.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                FileUtil.DeleteImage(oldImg, _env);
            }
            TempData["Msg"] = "Cập nhật đồ uống thành công";
            return RedirectToAction(nameof(Index));
        }

        // UC10: xóa - nếu đã có trong hóa đơn thì chỉ ngừng bán
        [HttpGet]
        public IActionResult Delete(int id)
        {
            var d = DrinkDAL.GetById(id);
            if (d == null) return NotFound();
            ViewBag.UsedInBills = DrinkDAL.UsedInBills(id);
            return View(d);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id, bool confirm = true) => DeleteConfirmed(id);

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(int id)
        {
            var d = DrinkDAL.GetById(id);
            if (d == null) return NotFound();
            if (DrinkDAL.UsedInBills(id))
            {
                d.Active = false;
                d.Update();
                TempData["Msg"] = "Đồ uống đã có trong hóa đơn nên được chuyển sang ngừng bán";
            }
            else
            {
                try
                {
                    DrinkDAL.Delete(id);
                    FileUtil.DeleteImage(d.Image, _env);
                    TempData["Msg"] = "Đã xóa đồ uống";
                }
                catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number == 547)
                {
                    TempData["Error"] = "Không thể xóa: đồ uống đang được tham chiếu trong hóa đơn";
                }
            }
            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// Ưu tiên: file upload &gt; liên kết ảnh http(s) &gt; ảnh hiện tại.
        /// </summary>
        private string? ResolveDrinkImage(DrinkFormViewModel model, string? currentImage, out string? error)
        {
            error = null;
            if (model.Image != null && model.Image.Length > 0)
            {
                var img = FileUtil.SaveImage(model.Image, "drinks", _env);
                if (img == null) { error = "Ảnh không hợp lệ, chỉ nhận JPG/PNG/WEBP tối đa 2MB"; return null; }
                return img;
            }
            if (!string.IsNullOrWhiteSpace(model.ImageUrl))
            {
                var u = model.ImageUrl.Trim();
                if (Uri.TryCreate(u, UriKind.Absolute, out var uri) &&
                    (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp))
                    return u;
                error = "Liên kết ảnh phải là URL http(s) hợp lệ";
                return null;
            }
            return currentImage;
        }

        private bool ValidateDrink(DrinkFormViewModel m, int excludeId, out string error)
        {
            error = "";
            if (CategoryDAL.GetById(m.CategoryId) == null) { error = "Loại đồ uống không tồn tại"; return false; }
            if (string.IsNullOrWhiteSpace(m.Name)) { error = "Tên đồ uống không được trống"; return false; }
            if (DrinkDAL.ExistsNameInCategory(m.Name.Trim(), m.CategoryId, excludeId)) { error = "Tên đồ uống đã tồn tại trong loại này"; return false; }
            if (m.Price <= 0) { error = "Giá phải lớn hơn 0"; return false; }
            return true;
        }
    }
}
