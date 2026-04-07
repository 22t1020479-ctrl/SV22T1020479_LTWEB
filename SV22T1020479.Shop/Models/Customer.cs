using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SV22T1020479.Shop.Models
{
    [Table("Customers")]
    public class Customer
    {
        [Key]
        public int CustomerID { get; set; }

        [Required(ErrorMessage = "Tên khách hàng không được để trống")]
        [StringLength(50, ErrorMessage = "Tên khách hàng không quá 50 ký tự")]
        public string CustomerName { get; set; } = "";

        [Required(ErrorMessage = "Tên giao dịch không được để trống")]
        public string ContactName { get; set; } = "";

        [Required(ErrorMessage = "Email không được để trống")]
        [EmailAddress(ErrorMessage = "Định dạng Email không hợp lệ")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Số điện thoại không được để trống")]
        [RegularExpression(@"^0\d{9,10}$", ErrorMessage = "Số điện thoại phải từ 10-11 số và bắt đầu bằng số 0")]
        public string? Phone { get; set; }

        [Required(ErrorMessage = "Mật khẩu không được để trống")]
        [MinLength(6, ErrorMessage = "Mật khẩu phải có ít nhất 6 ký tự")]
        public string Password { get; set; } = "";

        [NotMapped] // Không lưu cột này vào Database
        [Compare("Password", ErrorMessage = "Mật khẩu xác nhận không khớp")]
        public string? ConfirmPassword { get; set; }

        public string? Address { get; set; }
        public string? Province { get; set; }
        public bool IsLocked { get; set; } = false;
    }
}