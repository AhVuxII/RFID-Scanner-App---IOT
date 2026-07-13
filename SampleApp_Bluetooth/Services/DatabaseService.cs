using SQLite;
using SampleApp_Bluetooth.Models.DbModels;

namespace SampleApp_Bluetooth.Services
{
    public class DatabaseService
    {
        private SQLiteAsyncConnection? _database;

        // Lưu thông tin user đang đăng nhập (trong phiên hiện tại)
        public UserProfile? CurrentUser { get; set; }

        // =============================================
        // KHỞI TẠO DATABASE
        // =============================================
        private async Task InitAsync()
        {
            if (_database != null) return;

            _database = new SQLiteAsyncConnection(Constants.DatabasePath,
                SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache);

            // Tạo tất cả các bảng nếu chưa tồn tại
            await _database.CreateTableAsync<UserProfile>();
            await _database.CreateTableAsync<MaintenanceTask>();
            await _database.CreateTableAsync<TaskItem>();
            await _database.CreateTableAsync<ScanResult>();
            await _database.CreateTableAsync<ScanReport>();

            // Seed dữ liệu mẫu nếu database trống
            await SeedDataIfEmptyAsync();
        }

        // =============================================
        // SEED DỮ LIỆU MẪU
        // =============================================
        private async Task SeedDataIfEmptyAsync()
        {
            if (_database == null) return;

            // --- Seed Users ---
            var userCount = await _database.Table<UserProfile>().CountAsync();
            if (userCount == 0)
            {
                var users = new List<UserProfile>
                {
                    new UserProfile
                    {
                        Username = "nhanvien1",
                        Password = "nhanvien1",
                        EmployeeName = "Nhân viên 1",
                        EmployeeId = "NV001",
                        Role = "NhanVien"
                    },
                    new UserProfile
                    {
                        Username = "nhanvien2",
                        Password = "nhanvien2",
                        EmployeeName = "Nhân viên 2",
                        EmployeeId = "NV002",
                        Role = "NhanVien"
                    },
                    new UserProfile
                    {
                        Username = "quanly",
                        Password = "quanly",
                        EmployeeName = "Quản lý",
                        EmployeeId = "QL001",
                        Role = "QuanLy"
                    }
                };
                await _database.InsertAllAsync(users);
            }

            // --- Seed Tasks ---
            var taskCount = await _database.Table<MaintenanceTask>().CountAsync();
            if (taskCount == 0)
            {
                // Nhiệm vụ 1: Kiểm kê kho
                var task1 = new MaintenanceTask
                {
                    TaskName = "Kiểm kê kho thiết bị CNTT",
                    TaskType = "KiemKe",
                    AssignedTo = "nhanvien1",
                    Description = "Kiểm kê toàn bộ thiết bị máy tính trong kho A",
                    CreatedAt = DateTime.Now,
                    Status = "Pending",
                    IsSynced = false,
                    ServerTaskId = "ODOO-TASK-001"
                };
                await _database.InsertAsync(task1);

                // Nhiệm vụ 2: Bảo trì
                var task2 = new MaintenanceTask
                {
                    TaskName = "Bảo trì máy in tầng 3",
                    TaskType = "BaoTri",
                    AssignedTo = "nhanvien2",
                    Description = "Kiểm tra và bảo trì các máy in laser tầng 3",
                    CreatedAt = DateTime.Now,
                    Status = "Pending",
                    IsSynced = false,
                    ServerTaskId = "ODOO-TASK-002"
                };
                await _database.InsertAsync(task2);

                // --- Seed TaskItems (Expected tags) cho Nhiệm vụ 1 ---
                var taskItems = new List<TaskItem>
                {
                    new TaskItem
                    {
                        TaskId = task1.Id,
                        TagId = "E28068940000500C0FE1FCF0",
                        ProductName = "Máy tính HP ProDesk 400",
                        ScanStatus = "Expected"
                    },
                    new TaskItem
                    {
                        TaskId = task1.Id,
                        TagId = "E280691500004013B63692C4",
                        ProductName = "Màn hình Dell P2422H",
                        ScanStatus = "Expected"
                    },
                    new TaskItem
                    {
                        TaskId = task1.Id,
                        TagId = "E2801191A503006579CAE89C",
                        ProductName = "Bàn phím Logitech K380",
                        ScanStatus = "Expected"
                    },
                    new TaskItem
                    {
                        TaskId = task1.Id,
                        TagId = "E28068940000500C0FA5A443",
                        ProductName = "Chuột Logitech M590",
                        ScanStatus = "Expected"
                    }
                };
                await _database.InsertAllAsync(taskItems);

                // --- Seed TaskItems cho Nhiệm vụ 2 ---
                var taskItems2 = new List<TaskItem>
                {
                    new TaskItem
                    {
                        TaskId = task2.Id,
                        TagId = "E28068940000500C0FE1FCF0",
                        ProductName = "Máy in HP LaserJet Pro",
                        ScanStatus = "Expected"
                    },
                    new TaskItem
                    {
                        TaskId = task2.Id,
                        TagId = "E280691500004013B63692C4",
                        ProductName = "Máy in Canon LBP6030",
                        ScanStatus = "Expected"
                    }
                };
                await _database.InsertAllAsync(taskItems2);
            }
        }

        // =============================================
        // USER / LOGIN
        // =============================================
        public async Task<UserProfile?> LoginAsync(string username, string password)
        {
            await InitAsync();
            var user = await _database!.Table<UserProfile>()
                .Where(u => u.Username == username && u.Password == password)
                .FirstOrDefaultAsync();

            if (user != null)
            {
                CurrentUser = user;
            }
            return user;
        }

        public void Logout()
        {
            CurrentUser = null;
        }

        // =============================================
        // MAINTENANCE TASKS
        // =============================================
        public async Task<List<MaintenanceTask>> GetTasksAsync()
        {
            await InitAsync();
            return await _database!.Table<MaintenanceTask>().ToListAsync();
        }

        public async Task<List<MaintenanceTask>> GetTasksForUserAsync(string username)
        {
            await InitAsync();
            return await _database!.Table<MaintenanceTask>()
                .Where(t => t.AssignedTo == username)
                .ToListAsync();
        }

        public async Task<MaintenanceTask?> GetTaskByIdAsync(int taskId)
        {
            await InitAsync();
            return await _database!.Table<MaintenanceTask>()
                .Where(t => t.Id == taskId)
                .FirstOrDefaultAsync();
        }

        public async Task<int> SaveTaskAsync(MaintenanceTask task)
        {
            await InitAsync();
            if (task.Id != 0)
                return await _database!.UpdateAsync(task);
            else
                return await _database!.InsertAsync(task);
        }

        // =============================================
        // TASK ITEMS (Expected tags)
        // =============================================
        public async Task<List<TaskItem>> GetTaskItemsAsync(int taskId)
        {
            await InitAsync();
            return await _database!.Table<TaskItem>()
                .Where(i => i.TaskId == taskId)
                .ToListAsync();
        }

        public async Task<int> UpdateTaskItemAsync(TaskItem item)
        {
            await InitAsync();
            return await _database!.UpdateAsync(item);
        }

        public async Task MarkTagAsFoundAsync(int taskId, string tagId, string scannedBy)
        {
            await InitAsync();
            var normalizedTagId = tagId.ToUpperInvariant();
            var item = await _database!.Table<TaskItem>()
                .Where(i => i.TaskId == taskId && i.TagId == normalizedTagId && i.ScanStatus == "Expected")
                .FirstOrDefaultAsync();

            if (item != null)
            {
                item.ScanStatus = "Found";
                item.ScannedAt = DateTime.Now;
                item.ScannedBy = scannedBy;
                await _database.UpdateAsync(item);
            }
        }

        // =============================================
        // SCAN RESULTS
        // =============================================
        public async Task<int> AddScanResultAsync(ScanResult result)
        {
            await InitAsync();
            return await _database!.InsertAsync(result);
        }

        public async Task<List<ScanResult>> GetScanResultsAsync(int taskId)
        {
            await InitAsync();
            return await _database!.Table<ScanResult>()
                .Where(r => r.TaskId == taskId)
                .ToListAsync();
        }

        // =============================================
        // SCAN REPORTS
        // =============================================
        public async Task<int> CreateReportAsync(ScanReport report)
        {
            await InitAsync();
            return await _database!.InsertAsync(report);
        }

        public async Task<List<ScanReport>> GetReportsAsync()
        {
            await InitAsync();
            return await _database!.Table<ScanReport>().ToListAsync();
        }

        public async Task<List<ScanReport>> GetReportsForTaskAsync(int taskId)
        {
            await InitAsync();
            return await _database!.Table<ScanReport>()
                .Where(r => r.TaskId == taskId)
                .ToListAsync();
        }

        // =============================================
        // SYNC HELPERS (chuẩn bị cho Odoo)
        // =============================================
        public async Task<List<ScanResult>> GetUnsyncedResultsAsync()
        {
            await InitAsync();
            return await _database!.Table<ScanResult>()
                .Where(r => !r.IsSynced)
                .ToListAsync();
        }

        public async Task<List<ScanReport>> GetUnsyncedReportsAsync()
        {
            await InitAsync();
            return await _database!.Table<ScanReport>()
                .Where(r => !r.IsSynced)
                .ToListAsync();
        }

        public async Task MarkResultSyncedAsync(int resultId)
        {
            await InitAsync();
            var result = await _database!.Table<ScanResult>()
                .Where(r => r.Id == resultId)
                .FirstOrDefaultAsync();
            if (result != null)
            {
                result.IsSynced = true;
                await _database.UpdateAsync(result);
            }
        }

        public async Task MarkReportSyncedAsync(int reportId)
        {
            await InitAsync();
            var report = await _database!.Table<ScanReport>()
                .Where(r => r.Id == reportId)
                .FirstOrDefaultAsync();
            if (report != null)
            {
                report.IsSynced = true;
                await _database.UpdateAsync(report);
            }
        }

        // =============================================
        // RESET DATABASE (cho dev/test)
        // =============================================
        public async Task ResetDatabaseAsync()
        {
            await InitAsync();
            await _database!.DropTableAsync<ScanReport>();
            await _database.DropTableAsync<ScanResult>();
            await _database.DropTableAsync<TaskItem>();
            await _database.DropTableAsync<MaintenanceTask>();
            await _database.DropTableAsync<UserProfile>();

            // Tạo lại bảng và seed data
            _database = null;
            await InitAsync();
        }
    }
}
