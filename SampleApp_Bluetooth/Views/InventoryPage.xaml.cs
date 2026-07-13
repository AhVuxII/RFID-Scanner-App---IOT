using SampleApp_Bluetooth.Services;
using SampleApp_Bluetooth.Models;
using SampleApp_Bluetooth.Models.DbModels;
using System.Collections.ObjectModel;
using System.Collections.Concurrent;

namespace SampleApp_Bluetooth
{
    public partial class InventoryPage : ContentPage
    {
        private IRfidService _rfidService;
        private DatabaseService _dbService;
        private bool _isScanning = false;
        private bool _canScan = false;

        // ID của nhiệm vụ hiện tại (sẽ được chọn bởi nhân viên)
        private int _currentTaskId = 0;
        private MaintenanceTask? _currentTask;

        // Danh sách Expected gốc (đọc từ SQLite)
        private List<string> _expectedTagIds = new List<string>();

        // Toàn bộ items (cả 3 loại)
        private ObservableCollection<InventoryItem> _allItems = new ObservableCollection<InventoryItem>();

        // Danh sách hiển thị (đã lọc theo tab)
        public ObservableCollection<InventoryItem> DisplayItems { get; set; } = new ObservableCollection<InventoryItem>();

        // Theo dõi mã đã quét (tránh trùng lặp)
        private ConcurrentDictionary<string, bool> _scannedTagMap = new ConcurrentDictionary<string, bool>();

        // Tab hiện tại
        private InventoryStatus _currentTab = InventoryStatus.Expected;

        public InventoryPage(IRfidService rfidService, DatabaseService dbService)
        {
            InitializeComponent();
            _rfidService = rfidService;
            _dbService = dbService;

            colInventoryItems.ItemsSource = DisplayItems;

            // Load danh sách nhiệm vụ từ SQLite
            LoadTasksAsync();
        }

        // =============================================
        // LOAD DỮ LIỆU TỪ SQLITE
        // =============================================
        private async void LoadTasksAsync()
        {
            try
            {
                var currentUser = _dbService.CurrentUser;
                List<MaintenanceTask> tasks;

                if (currentUser != null && currentUser.Role == "QuanLy")
                {
                    // Quản lý thấy tất cả nhiệm vụ
                    tasks = await _dbService.GetTasksAsync();
                }
                else if (currentUser != null)
                {
                    // Nhân viên chỉ thấy nhiệm vụ được giao
                    tasks = await _dbService.GetTasksForUserAsync(currentUser.Username);
                }
                else
                {
                    tasks = new List<MaintenanceTask>();
                }

                if (tasks.Count == 0)
                {
                    await DisplayAlert("Thông báo", "Không có nhiệm vụ nào được giao.", "OK");
                    return;
                }

                if (tasks.Count == 1)
                {
                    // Chỉ có 1 nhiệm vụ → tự động chọn
                    await LoadTaskItemsAsync(tasks[0]);
                }
                else
                {
                    // Nhiều nhiệm vụ → hiển thị dialog chọn
                    var taskNames = tasks.Select(t => $"{t.TaskName} ({t.TaskType})").ToArray();
                    var selectedName = await DisplayActionSheet("Chọn nhiệm vụ", "Hủy", null, taskNames);

                    if (!string.IsNullOrEmpty(selectedName) && selectedName != "Hủy")
                    {
                        var index = Array.IndexOf(taskNames, selectedName);
                        if (index >= 0)
                        {
                            await LoadTaskItemsAsync(tasks[index]);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Lỗi", $"Không thể tải nhiệm vụ: {ex.Message}", "OK");
            }
        }

        private async Task LoadTaskItemsAsync(MaintenanceTask task)
        {
            _currentTask = task;
            _currentTaskId = task.Id;

            // Cập nhật tiêu đề
            Title = $"Inventory - {task.TaskName}";

            // Đọc danh sách Expected từ SQLite
            var taskItems = await _dbService.GetTaskItemsAsync(task.Id);

            _expectedTagIds = taskItems.Select(i => i.TagId.ToUpperInvariant()).ToList();

            // Tạo danh sách InventoryItem cho UI
            _allItems.Clear();
            foreach (var taskItem in taskItems)
            {
                var status = taskItem.ScanStatus == "Found"
                    ? InventoryStatus.Found
                    : InventoryStatus.Expected;

                _allItems.Add(new InventoryItem
                {
                    TagId = taskItem.TagId.ToUpperInvariant(),
                    ProductName = taskItem.ProductName,
                    Status = status
                });

                // Nếu đã Found trước đó, đánh dấu vào scannedMap
                if (status == InventoryStatus.Found)
                {
                    _scannedTagMap.TryAdd(taskItem.TagId.ToUpperInvariant(), true);
                }
            }

            // Cập nhật trạng thái nhiệm vụ
            if (task.Status == "Pending")
            {
                task.Status = "InProgress";
                await _dbService.SaveTaskAsync(task);
            }

            // Phân quyền: Chỉ người được giao nhiệm vụ mới có quyền quét
            _canScan = (_dbService.CurrentUser?.Username == task.AssignedTo);
            
            // Ẩn/hiện các nút quét trên UI
            btnStartScan.IsVisible = _canScan;
            btnStopScan.IsVisible = _canScan;
            
            // Nếu không có quyền quét, hiển thị cảnh báo
            if (!_canScan)
            {
                await DisplayAlert("Chế độ xem", $"Bạn đang xem nhiệm vụ của {task.AssignedTo}. Bạn không thể quét thẻ ở chế độ này.", "OK");
            }

            // Mặc định hiển thị tab Expected
            _currentTab = InventoryStatus.Expected;
            RefreshDisplay();
        }

        // =============================================
        // NAVIGATION
        // =============================================
        private async void OnBackClicked(object sender, EventArgs e)
        {
            if (_isScanning) StopScanning();
            await Navigation.PopAsync();
        }

        // =============================================
        // QUÉT RFID (Inventory scan - không cần khoảng cách)
        // =============================================
        protected override void OnAppearing()
        {
            base.OnAppearing();
            if (_rfidService != null)
            {
                // Dọn dẹp trạng thái bị rò rỉ từ màn hình trước (nếu có)
                _rfidService.StopInventory();
                _isScanning = false;

                _rfidService.TagReadEvent += RfidService_TagReadEvent;
                _rfidService.InventoryStartedEvent += RfidService_InventoryStartedEvent;
                _rfidService.InventoryStoppedEvent += RfidService_InventoryStoppedEvent;
                _rfidService.TriggerPressedEvent += RfidService_TriggerPressedEvent;
                _rfidService.TriggerReleasedEvent += RfidService_TriggerReleasedEvent;
            }
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            if (_rfidService != null)
            {
                _rfidService.TagReadEvent -= RfidService_TagReadEvent;
                _rfidService.InventoryStartedEvent -= RfidService_InventoryStartedEvent;
                _rfidService.InventoryStoppedEvent -= RfidService_InventoryStoppedEvent;
                _rfidService.TriggerPressedEvent -= RfidService_TriggerPressedEvent;
                _rfidService.TriggerReleasedEvent -= RfidService_TriggerReleasedEvent;

                if (_isScanning)
                {
                    _rfidService.StopInventory();
                    _isScanning = false;
                }
            }
        }

        private void RfidService_TriggerPressedEvent(object? sender, EventArgs e)
        {
            MainThread.BeginInvokeOnMainThread(() => StartScanning());
        }

        private void RfidService_TriggerReleasedEvent(object? sender, EventArgs e)
        {
            MainThread.BeginInvokeOnMainThread(() => StopScanning());
        }

        private void RfidService_InventoryStartedEvent(object? sender, EventArgs e)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                btnStartScan.IsEnabled = false;
                btnStopScan.IsEnabled = true;
            });
        }

        private void RfidService_InventoryStoppedEvent(object? sender, EventArgs e)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                btnStartScan.IsEnabled = true;
                btnStopScan.IsEnabled = false;
            });
        }

        /// Khi quét được 1 tag:
        /// - Nếu mã có trong Expected → chuyển sang Found + lưu SQLite
        /// - Nếu mã không có trong Expected → thêm vào Not Expected + lưu SQLite
        private void RfidService_TagReadEvent(object? sender, string tagId)
        {
            // Chặn ngay lập tức nếu không có quyền quét (Dù phần cứng có lọt event lên)
            if (!_canScan) return;

            // Normalize mã thẻ về IN HOA để tránh sai lệch do chữ hoa/thường
            tagId = tagId.ToUpperInvariant();

            // Bỏ qua nếu đã quét rồi
            if (!_scannedTagMap.TryAdd(tagId, true)) return;

            MainThread.BeginInvokeOnMainThread(async () =>
            {
                // So sánh không phân biệt mã chữ hoa/thường
                var expectedItem = _allItems.FirstOrDefault(
                    i => string.Equals(i.TagId, tagId, StringComparison.OrdinalIgnoreCase)
                         && i.Status == InventoryStatus.Expected);

                string currentUser = _dbService.CurrentUser?.EmployeeName ?? "Unknown";

                if (expectedItem != null)
                {
                    // Tìm thấy → chuyển sang Found
                    expectedItem.Status = InventoryStatus.Found;

                    // Lưu vào SQLite: cập nhật TaskItem
                    await _dbService.MarkTagAsFoundAsync(_currentTaskId, tagId, currentUser);

                    // Ghi ScanResult
                    await _dbService.AddScanResultAsync(new ScanResult
                    {
                        TaskId = _currentTaskId,
                        TagId = tagId,
                        ResultType = "Found",
                        ScannedAt = DateTime.Now,
                        ScannedBy = currentUser,
                        IsSynced = false
                    });
                }
                else
                {
                    // Không có trong Expected → Not Expected (mã lạ)
                    var alreadyExists = _allItems.Any(
                        i => string.Equals(i.TagId, tagId, StringComparison.OrdinalIgnoreCase));
                    if (!alreadyExists)
                    {
                        _allItems.Add(new InventoryItem
                        {
                            TagId = tagId,
                            Status = InventoryStatus.NotExpected
                        });

                        // Ghi ScanResult cho mã lạ
                        await _dbService.AddScanResultAsync(new ScanResult
                        {
                            TaskId = _currentTaskId,
                            TagId = tagId,
                            ResultType = "NotExpected",
                            ScannedAt = DateTime.Now,
                            ScannedBy = currentUser,
                            IsSynced = false
                        });
                    }
                }

                RefreshDisplay();
            });
        }

        private void OnStartScanClicked(object sender, EventArgs e)
        {
            StartScanning();
        }

        private void OnStopScanClicked(object sender, EventArgs e)
        {
            StopScanning();
        }

        private void StartScanning()
        {
            if (!_canScan)
            {
                // Chặn luôn cả trường hợp bấm cò vật lý trên máy quét
                return;
            }

            if (_rfidService != null && !_isScanning)
            {
                _rfidService.StartInventory();
                _isScanning = true;
                btnStartScan.IsEnabled = false;
                btnStopScan.IsEnabled = true;
            }
        }

        private void StopScanning()
        {
            if (_rfidService != null && _isScanning)
            {
                _rfidService.StopInventory();
                _isScanning = false;
                btnStartScan.IsEnabled = true;
                btnStopScan.IsEnabled = false;
            }
        }

        // =============================================
        // TAB SWITCHING
        // =============================================
        private void OnTabExpectedClicked(object sender, EventArgs e)
        {
            _currentTab = InventoryStatus.Expected;
            RefreshDisplay();
        }

        private void OnTabFoundClicked(object sender, EventArgs e)
        {
            _currentTab = InventoryStatus.Found;
            RefreshDisplay();
        }

        private void OnTabNotExpectedClicked(object sender, EventArgs e)
        {
            _currentTab = InventoryStatus.NotExpected;
            RefreshDisplay();
        }

        // =============================================
        // HIỂN THỊ & CẬP NHẬT UI
        // =============================================
        private void RefreshDisplay()
        {
            // Đếm số lượng
            int totalExpected = _expectedTagIds.Count;
            int expectedCount = _allItems.Count(i => i.Status == InventoryStatus.Expected);
            int foundCount = _allItems.Count(i => i.Status == InventoryStatus.Found);
            int notExpectedCount = _allItems.Count(i => i.Status == InventoryStatus.NotExpected);

            // Cập nhật text trên tab
            btnTabExpected.Text = $"EXPECTED {expectedCount}/{totalExpected}";
            btnTabFound.Text = $"FOUND {foundCount}/{totalExpected}";
            btnTabNotExpected.Text = $"NOT EXPECTED {notExpectedCount}";

            // Highlight tab đang chọn
            btnTabExpected.BackgroundColor = _currentTab == InventoryStatus.Expected
                ? Color.FromArgb("#2196F3") : Color.FromArgb("#555555");
            btnTabFound.BackgroundColor = _currentTab == InventoryStatus.Found
                ? Color.FromArgb("#4CAF50") : Color.FromArgb("#555555");
            btnTabNotExpected.BackgroundColor = _currentTab == InventoryStatus.NotExpected
                ? Color.FromArgb("#FF9800") : Color.FromArgb("#555555");

            // Lọc danh sách theo tab
            DisplayItems.Clear();
            var filtered = _allItems.Where(i => i.Status == _currentTab);
            foreach (var item in filtered)
            {
                DisplayItems.Add(item);
            }

            // Cập nhật visibility nút dò khoảng cách
            UpdateLocateButtonVisibility();
        }

        // =============================================
        // CHECKBOX & DÒ KHOẢNG CÁCH
        // =============================================
        private void OnCheckBoxChanged(object sender, CheckedChangedEventArgs e)
        {
            UpdateLocateButtonVisibility();
        }

        private void UpdateLocateButtonVisibility()
        {
            bool hasSelection = _allItems.Any(i => i.IsSelected);
            btnLocateSelected.IsVisible = hasSelection;
        }

        private async void OnLocateSelectedClicked(object sender, EventArgs e)
        {
            var selectedTagIds = _allItems
                .Where(i => i.IsSelected)
                .Select(i => i.TagId)
                .ToList();

            if (selectedTagIds.Count > 0 && _rfidService != null)
            {
                // Dừng quét nếu đang quét
                if (_isScanning) StopScanning();

                // Unsubscribe trigger events
                _rfidService.TriggerPressedEvent -= RfidService_TriggerPressedEvent;
                _rfidService.TriggerReleasedEvent -= RfidService_TriggerReleasedEvent;

                await Navigation.PushAsync(new MultiLocatePage(selectedTagIds, _rfidService));
            }
        }
    }
}
