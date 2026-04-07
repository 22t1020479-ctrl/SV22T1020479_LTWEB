using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using SV22T1020479.Shop.Data;
using SV22T1020479.Shop.Models;
using System.Security.Claims;

namespace SV22T1020479.Controllers
{
    /// <summary>
    /// Controller quản lý các tác vụ liên quan đến tài khoản người dùng (Khách hàng).
    /// Bao gồm: Đăng ký, Đăng nhập, Quản lý hồ sơ cá nhân và Bảo mật.
    /// </summary>
    public class AccountController : Controller
    {
        private readonly ShopDbContext _context;

        /// <summary>
        /// Khởi tạo AccountController với Database Context.
        /// </summary>
        /// <param name="context">Đối tượng kết nối cơ sở dữ liệu của cửa hàng.</param>
        public AccountController(ShopDbContext context)
        {
            _context = context;
        }

        #region 1. ĐĂNG KÝ (REGISTER)

        /// <summary>
        /// Hiển thị giao diện trang Đăng ký tài khoản mới.
        /// </summary>
        [HttpGet]
        public IActionResult Register() => View();

        /// <summary>
        /// Xử lý dữ liệu đăng ký từ người dùng.
        /// Kiểm tra tính hợp lệ của dữ liệu, sự tồn tại của Email và lưu khách hàng mới vào DB.
        /// </summary>
        /// <param name="model">Thông tin khách hàng từ Form đăng ký.</param>
        [HttpPost]
        public async Task<IActionResult> Register(Customer model)
        {
            if (ModelState.IsValid)
            {
                // 1. Kiểm tra trùng Email
                var isEmailExisted = _context.Customers.Any(c => c.Email == model.Email);
                if (isEmailExisted)
                {
                    ModelState.AddModelError("Email", "Email này đã được sử dụng.");
                }

                // 2. Kiểm tra trùng Tên giao dịch
                var isContactExisted = _context.Customers.Any(c => c.ContactName == model.ContactName);
                if (isContactExisted)
                {
                    ModelState.AddModelError("ContactName", "Tên giao dịch này đã tồn tại.");
                }

                // Nếu có lỗi thì trả về View ngay
                if (ModelState.ErrorCount > 0)
                {
                    return View(model);
                }

                // 3. Lưu vào Database
                _context.Customers.Add(model);
                await _context.SaveChangesAsync();

                // Đăng ký xong chuyển sang trang Đăng nhập
                return RedirectToAction("Login");
            }

            return View(model);
        }

        #endregion

        #region 2. ĐĂNG NHẬP (LOGIN)

        /// <summary>
        /// Hiển thị giao diện trang Đăng nhập.
        /// </summary>
        [HttpGet]
        public IActionResult Login() => View();

        /// <summary>
        /// Xử lý đăng nhập bằng Cookie Authentication.
        /// Kiểm tra thông tin xác thực, trạng thái khóa tài khoản và thiết lập các Claims cho người dùng.
        /// </summary>
        /// <param name="email">Email đăng nhập.</param>
        /// <param name="password">Mật khẩu (dạng thuần).</param>
        [HttpPost]
        public async Task<IActionResult> Login(string email, string password)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                ModelState.AddModelError("", "Vui lòng nhập đầy đủ thông tin.");
                return View();
            }

            // Kiểm tra trong database
            var user = _context.Customers.FirstOrDefault(c => c.Email == email && c.Password == password);

            if (user != null)
            {
                // 1. Tạo danh sách các thông tin lưu vào Cookie (Claims)
                var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, user.CustomerName),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim("CustomerID", user.CustomerID.ToString()),
            new Claim(ClaimTypes.Role, "Customer") // Quyền truy cập
        };

                // 2. Tạo Identity
                var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

                // 3. Cấu hình thuộc tính Cookie (Ghi nhớ đăng nhập)
                var authProperties = new AuthenticationProperties
                {
                    IsPersistent = true, // Giữ đăng nhập kể cả khi đóng trình duyệt
                    ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(60)
                };

                // 4. Thực hiện đăng nhập (Ghi Cookie xuống máy khách)
                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    new ClaimsPrincipal(claimsIdentity),
                    authProperties);

                return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError("", "Email hoặc mật khẩu không chính xác.");
            return View();
        }

        #endregion

        #region 3. THÔNG TIN CÁ NHÂN (PROFILE)

        /// <summary>
        /// Hiển thị thông tin hồ sơ chi tiết của khách hàng đang đăng nhập.
        /// </summary>
        [Microsoft.AspNetCore.Authorization.Authorize]
        public IActionResult Profile()
        {
            var email = User.FindFirstValue(ClaimTypes.Email);
            var user = _context.Customers.FirstOrDefault(u => u.Email == email);

            if (user == null) return RedirectToAction("Login");

            return View(user);
        }

        #endregion

        #region 4. ĐĂNG XUẤT (LOGOUT)

        /// <summary>
        /// Xử lý đăng xuất: Xóa Cookie xác thực và làm sạch Session (bao gồm giỏ hàng).
        /// </summary>
        // Hàm Đăng xuất để xóa Cookie
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        #endregion

        #region 5. CHỈNH SỬA THÔNG TIN (EDIT PROFILE)

        /// <summary>
        /// Hiển thị giao diện chỉnh sửa thông tin cá nhân.
        /// </summary>
        [HttpGet]
        [Microsoft.AspNetCore.Authorization.Authorize]
        public IActionResult EditProfile()
        {
            var email = User.FindFirstValue(ClaimTypes.Email);
            var user = _context.Customers.FirstOrDefault(u => u.Email == email);
            return View(user);
        }

        /// <summary>
        /// Cập nhật thông tin khách hàng vào cơ sở dữ liệu.
        /// </summary>
        /// <param name="model">Dữ liệu khách hàng đã chỉnh sửa.</param>
        [HttpPost]
        [Microsoft.AspNetCore.Authorization.Authorize]
        public async Task<IActionResult> EditProfile(Customer model)
        {
            var user = _context.Customers.FirstOrDefault(u => u.CustomerID == model.CustomerID);
            if (user != null)
            {
                user.CustomerName = model.CustomerName;
                user.ContactName = model.ContactName;
                user.Phone = model.Phone;
                user.Address = model.Address;
                user.Province = model.Province;

                _context.Customers.Update(user);
                await _context.SaveChangesAsync();
                return RedirectToAction("Profile");
            }
            return View(model);
        }

        #endregion

        #region 6. ĐỔI MẬT KHẨU (CHANGE PASSWORD)

        /// <summary>
        /// Hiển thị giao diện trang đổi mật khẩu.
        /// </summary>
        [HttpGet]
        [Microsoft.AspNetCore.Authorization.Authorize]
        public IActionResult ChangePassword() => View();

        /// <summary>
        /// Xử lý logic đổi mật khẩu: Kiểm tra mật khẩu cũ và xác nhận mật khẩu mới.
        /// </summary>
        /// <param name="oldPassword">Mật khẩu hiện tại.</param>
        /// <param name="newPassword">Mật khẩu mới muốn thay đổi.</param>
        /// <param name="confirmPassword">Nhập lại mật khẩu mới.</param>
        [HttpPost]
        [Microsoft.AspNetCore.Authorization.Authorize]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            var email = User.FindFirstValue(ClaimTypes.Email);
            var user = _context.Customers.FirstOrDefault(u => u.Email == email);

            if (user.Password != oldPassword)
            {
                ViewBag.Error = "Mật khẩu cũ không chính xác!";
                return View();
            }
            if (newPassword != confirmPassword)
            {
                ViewBag.Error = "Mật khẩu mới không khớp!";
                return View();
            }

            user.Password = newPassword;
            _context.Customers.Update(user);
            await _context.SaveChangesAsync();

            ViewBag.Success = "Đổi mật khẩu thành công!";
            return View();
        }

        #endregion
    }
}