using SQLite;

namespace SampleApp_Bluetooth.Models.DbModels
{
    [Table("UserProfiles")]
    public class UserProfile
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        public string Username { get; set; } = string.Empty;       // Tên đăng nhập
        public string Password { get; set; } = string.Empty;       // Mật khẩu (plain text cho mock, sau này hash)
        public string EmployeeName { get; set; } = string.Empty;   // Tên hiển thị
        public string EmployeeId { get; set; } = string.Empty;     // Mã nhân viên (từ Odoo)
        public string Role { get; set; } = "NhanVien";             // "NhanVien", "QuanLy"
    }
}
