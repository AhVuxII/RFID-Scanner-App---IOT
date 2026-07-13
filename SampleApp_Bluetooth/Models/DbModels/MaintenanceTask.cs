using SQLite;

namespace SampleApp_Bluetooth.Models.DbModels
{
    [Table("MaintenanceTasks")]
    public class MaintenanceTask
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        public string TaskName { get; set; } = string.Empty;        // "Kiểm kê kho A", "Bảo trì máy X"
        public string TaskType { get; set; } = string.Empty;        // "BaoHanh", "BaoTri", "KiemKe", "KiemKeDinhKy"
        public string AssignedTo { get; set; } = string.Empty;      // Tên nhân viên được giao
        public string Description { get; set; } = string.Empty;     // Mô tả chi tiết

        public DateTime CreatedAt { get; set; }                     // Ngày tạo (từ Server)
        public DateTime? CompletedAt { get; set; }                  // Ngày hoàn thành

        public string Status { get; set; } = "Pending";            // "Pending", "InProgress", "Completed"
        public bool IsSynced { get; set; }                          // Đã đồng bộ lên Server chưa?

        public string ServerTaskId { get; set; } = string.Empty;   // ID gốc trên Odoo (để đồng bộ)
    }
}
