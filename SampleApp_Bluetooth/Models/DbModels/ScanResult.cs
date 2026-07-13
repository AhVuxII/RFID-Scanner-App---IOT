using SQLite;

namespace SampleApp_Bluetooth.Models.DbModels
{
    [Table("ScanResults")]
    public class ScanResult
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [Indexed]
        public int TaskId { get; set; }                             // FK → MaintenanceTask.Id

        public string TagId { get; set; } = string.Empty;          // Mã RFID đã quét được
        public string ResultType { get; set; } = string.Empty;     // "Found", "NotExpected"

        public DateTime ScannedAt { get; set; }                     // Thời gian quét
        public string ScannedBy { get; set; } = string.Empty;      // Ai quét
        public string Notes { get; set; } = string.Empty;          // Ghi chú thêm

        public bool IsSynced { get; set; }                          // Đã đồng bộ lên Odoo chưa?
    }
}
