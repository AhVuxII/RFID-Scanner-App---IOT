using SQLite;

namespace SampleApp_Bluetooth.Models.DbModels
{
    [Table("TaskItems")]
    public class TaskItem
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [Indexed]
        public int TaskId { get; set; }                             // FK → MaintenanceTask.Id

        public string TagId { get; set; } = string.Empty;          // Mã RFID Expected (VD: E28068940000500C0FE1FCF0)
        public string ProductName { get; set; } = string.Empty;    // Tên sản phẩm

        public string ScanStatus { get; set; } = "Expected";       // "Expected", "Found"
        public DateTime? ScannedAt { get; set; }                    // Thời điểm quét được
        public string ScannedBy { get; set; } = string.Empty;      // Nhân viên quét
    }
}
