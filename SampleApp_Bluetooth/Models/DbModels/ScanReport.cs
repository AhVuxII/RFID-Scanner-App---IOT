using SQLite;

namespace SampleApp_Bluetooth.Models.DbModels
{
    [Table("ScanReports")]
    public class ScanReport
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [Indexed]
        public int TaskId { get; set; }                             // FK → MaintenanceTask.Id

        public string ReportedBy { get; set; } = string.Empty;     // Nhân viên báo cáo
        public DateTime ReportedAt { get; set; }                    // Thời gian báo cáo

        public int TotalExpected { get; set; }                      // Tổng số Expected
        public int TotalFound { get; set; }                         // Đã tìm thấy
        public int TotalNotExpected { get; set; }                   // Mã lạ

        public string Summary { get; set; } = string.Empty;        // Tóm tắt / ghi chú
        public bool IsSynced { get; set; }                          // Đã đồng bộ lên Odoo chưa?
    }
}
