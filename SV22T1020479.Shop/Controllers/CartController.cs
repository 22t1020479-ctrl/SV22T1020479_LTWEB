using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SV22T1020479.Shop.Data;
using SV22T1020479.Shop.Extensions;
using SV22T1020479.Shop.Models;
using System.Collections.Generic;
using System.Linq;

namespace SV22T1020479.Shop.Controllers
{
    [Route("Cart")]
    public class CartController : Controller
    {
        private const string CART_KEY = "Cart";
        private readonly ShopDbContext _context;

        public CartController(ShopDbContext context)
        {
            _context = context;
        }

        [Route("Index")]
        [Route("")]
        public IActionResult Index()
        {
            var cart = HttpContext.Session.GetObject<List<CartItem>>(CART_KEY) ?? new List<CartItem>();
            return View("~/Views/Cart/Index.cshtml", cart);
        }

        /// <summary>
        /// Logic cập nhật: 
        /// 1. Nếu có oldAttributes -> Đang sửa món.
        /// 2. Tạo định danh Attributes mới từ lựa chọn hiện tại.
        /// 3. Nếu Attributes mới khác cũ -> Kiểm tra xem trong giỏ đã có món nào giống Attributes mới chưa để cộng dồn, nếu không thì mới tạo mới.
        /// </summary>
        [HttpPost("AddToCart")]
        public IActionResult AddToCart(int id, int quantity, string sugar, string ice, string tea, string[] toppings, string oldAttributes = null)
        {
            var product = _context.Products.Find(id);
            if (product == null) return NotFound();

            var cart = HttpContext.Session.GetObject<List<CartItem>>(CART_KEY) ?? new List<CartItem>();

            // 1. Tạo chuỗi thuộc tính mới từ các lựa chọn hiện tại
            string toppingNames = (toppings != null && toppings.Length > 0) ? string.Join(", ", toppings) : "Không";
            decimal toppingPrice = (toppings != null) ? toppings.Length * 5000 : 0;
            string newAttributes = $"Đường: {sugar}, Đá: {ice}, Trà: {tea}, Topping: {toppingNames}";

            // 2. Xử lý CẬP NHẬT (Nếu có oldAttributes)
            if (!string.IsNullOrEmpty(oldAttributes))
            {
                var itemToUpdate = cart.FirstOrDefault(x => x.ProductID == id && x.Attributes == oldAttributes);
                if (itemToUpdate != null)
                {
                    // Kiểm tra: Nếu sau khi sửa mà cấu hình mới lại TRÙNG với một món khác đã có trong giỏ
                    var duplicateItem = cart.FirstOrDefault(x => x.ProductID == id && x.Attributes == newAttributes && x != itemToUpdate);

                    if (duplicateItem != null)
                    {
                        duplicateItem.Quantity += quantity; // Cộng dồn vào món trùng đó
                        cart.Remove(itemToUpdate);          // Xóa món cũ đang sửa
                    }
                    else
                    {
                        // Cập nhật trực tiếp lên chính món đó
                        itemToUpdate.Attributes = newAttributes;
                        itemToUpdate.Quantity = quantity; // Thường khi sửa trà sữa, ta lấy số lượng mới trên màn hình
                        itemToUpdate.Price = ((decimal?)product.Price ?? 0m) + toppingPrice;
                        itemToUpdate.Sugar = sugar;
                        itemToUpdate.Ice = ice;
                        itemToUpdate.Tea = tea;
                        itemToUpdate.Toppings = toppingNames;
                    }

                    HttpContext.Session.SetObject(CART_KEY, cart);
                    return RedirectToAction("Index");
                }
            }

            // 3. Xử lý THÊM MỚI (Nếu không có oldAttributes hoặc không tìm thấy món cũ)
            var existingItem = cart.FirstOrDefault(c => c.ProductID == id && c.Attributes == newAttributes);
            if (existingItem != null)
            {
                existingItem.Quantity += quantity;
            }
            else
            {
                cart.Add(new CartItem
                {
                    ProductID = id,
                    ProductName = product.ProductName,
                    Photo = product.Photo,
                    Price = ((decimal?)product.Price ?? 0m) + toppingPrice,
                    Quantity = quantity,
                    Attributes = newAttributes,
                    Sugar = sugar,
                    Ice = ice,
                    Tea = tea,
                    Toppings = toppingNames
                });
            }

            HttpContext.Session.SetObject(CART_KEY, cart);
            return RedirectToAction("Index");
        }

        [HttpPost("UpdateQuantity")]
        public IActionResult UpdateQuantity(int id, string attributes, int change)
        {
            var cart = HttpContext.Session.GetObject<List<CartItem>>(CART_KEY);
            if (cart == null) return Json(new { success = false });

            var item = cart.FirstOrDefault(x => x.ProductID == id && x.Attributes == attributes);
            if (item != null)
            {
                item.Quantity += change;
                if (item.Quantity <= 0) cart.Remove(item);

                HttpContext.Session.SetObject(CART_KEY, cart);

                return Json(new
                {
                    success = true,
                    itemQuantity = item.Quantity,
                    itemTotal = item.TotalPrice.ToString("N0"),
                    cartTotal = cart.Sum(x => x.TotalPrice).ToString("N0"),
                    isEmpty = cart.Count == 0
                });
            }
            return Json(new { success = false, msg = "Không tìm thấy món" });
        }

        [Route("Remove")]
        public IActionResult Remove(int id, string attributes)
        {
            var cart = HttpContext.Session.GetObject<List<CartItem>>(CART_KEY) ?? new List<CartItem>();
            cart.RemoveAll(p => p.ProductID == id && p.Attributes == attributes);
            HttpContext.Session.SetObject(CART_KEY, cart);
            return RedirectToAction("Index");
        }

        [Route("Edit")]
        public IActionResult Edit(int id, string attributes)
        {
            var cart = HttpContext.Session.GetObject<List<CartItem>>(CART_KEY);
            var item = cart?.FirstOrDefault(x => x.ProductID == id && x.Attributes == attributes);

            if (item == null) return RedirectToAction("Index");

            var product = _context.Products.Find(id);
            if (product == null) return NotFound();

            // Truyền dữ liệu sang View Details để hiển thị lại các lựa chọn cũ
            ViewBag.IsEdit = true;
            ViewBag.OldAttributes = attributes;
            ViewBag.CurrentItem = item;

            // Load danh sách topping để hiển thị trong Checkbox (nếu có)
            ViewBag.ToppingList = _context.Products.Where(p => p.CategoryID == 10).ToList(); // Giả sử CategoryID 10 là Topping

            return View("~/Views/Product/Details.cshtml", product);
        }

        [Route("Clear")]
        public IActionResult Clear()
        {
            HttpContext.Session.Remove(CART_KEY);
            return RedirectToAction("Index");
        }
    }
}