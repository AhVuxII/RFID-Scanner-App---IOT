using SampleApp_Bluetooth.Services;
using SampleApp_Bluetooth.Models;
using System.Collections.ObjectModel;
using System.Collections.Concurrent;

namespace SampleApp_Bluetooth
{
    public partial class InventoryPage : ContentPage
    {
        private IRfidService _rfidService;
        private bool _isScanning = false;

        // Danh sách Expected gốc (mock data, sau này lấy từ Odoo)
        private List<string> _expectedTagIds = new List<string>();

        // Toàn bộ items (cả 3 loại)
        private ObservableCollection<InventoryItem> _allItems = new ObservableCollection<InventoryItem>();

        // Danh sách hiển thị (đã lọc theo tab)
        public ObservableCollection<InventoryItem> DisplayItems { get; set; } = new ObservableCollection<InventoryItem>();

        // Theo dõi mã đã quét (tránh trùng lặp)
        private ConcurrentDictionary<string, bool> _scannedTagMap = new ConcurrentDictionary<string, bool>();

        // Tab hiện tại
        private InventoryStatus _currentTab = InventoryStatus.Expected;

        public InventoryPage(IRfidService rfidService)
        {
            InitializeComponent();
            _rfidService = rfidService;

            colInventoryItems.ItemsSource = DisplayItems;

            // ===== MOCK DATA: 4 mã thẻ Expected thực =====
            // Sau này sẽ lấy từ Odoo qua API/Push Notification
            _expectedTagIds = new List<string>
            {
                "E28068940000500C0FE1FCF0",
                "E280691500004013B63692C4",
                "E2801191A503006579CAE89C",
                "E28068940000500C0FA5A443"
            };

            // Normalize tất cả mã Expected về IN HOA để so sánh chính xác
            _expectedTagIds = _expectedTagIds.Select(t => t.ToUpperInvariant()).ToList();

            // Tạo danh sách Expected ban đầu
            foreach (var tagId in _expectedTagIds)
            {
                _allItems.Add(new InventoryItem
                {
                    TagId = tagId,
                    Status = InventoryStatus.Expected
                });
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
        /// - Nếu mã có trong Expected → chuyển sang Found
        /// - Nếu mã không có trong Expected → thêm vào Not Expected
        private void RfidService_TagReadEvent(object? sender, string tagId)
        {
            // Normalize mã thẻ về IN HOA để tránh sai lệch do chữ hoa/thường
            tagId = tagId.ToUpperInvariant();

            // Bỏ qua nếu đã quét rồi
            if (!_scannedTagMap.TryAdd(tagId, true)) return;

            MainThread.BeginInvokeOnMainThread(() =>
            {
                // So sánh không phân biệt mã chữ hoa/thường
                var expectedItem = _allItems.FirstOrDefault(
                    i => string.Equals(i.TagId, tagId, StringComparison.OrdinalIgnoreCase)
                         && i.Status == InventoryStatus.Expected);

                if (expectedItem != null)
                {
                    // Tìm thấy → chuyển sang Found
                    expectedItem.Status = InventoryStatus.Found;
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
