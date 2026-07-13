// =============================================================================
// Tham khảo: AppMain.cs dòng 446-508 (Inventory_TagDataReceived)
//            - Cách nhận tag data và đẩy lên UI
// Tham khảo: AppMain.cs dòng 978-1064 (StartConnect)
//            - Quy trình kết nối: RegisterEvents → Connect → UpdateUI
// =============================================================================

using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Linq;
using SampleApp_Bluetooth.Models;
using SampleApp_Bluetooth.Services;

namespace SampleApp_Bluetooth
{
    public partial class MainPage : ContentPage
    {
        private IRfidService? _rfidService;
        private DatabaseService _dbService;
        private OdooApiService _odooService;
        public ObservableCollection<SelectableTag> ScannedTags { get; set; } = new ObservableCollection<SelectableTag>();
        private ConcurrentDictionary<string, SelectableTag> _tagMap = new ConcurrentDictionary<string, SelectableTag>();

        public MainPage(IRfidService rfidService, DatabaseService dbService, OdooApiService odooService)
        {
            InitializeComponent();
            _rfidService = rfidService;
            _dbService = dbService;
            _odooService = odooService;
            
            colTags.ItemsSource = ScannedTags;

            // Hiển thị tên nhân viên đang đăng nhập
            if (_dbService.CurrentUser != null)
            {
                lblWelcome.Text = $"Xin chào, {_dbService.CurrentUser.EmployeeName} ({_dbService.CurrentUser.Role})";
            }
        }


        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            if (_rfidService != null)
            {
                _rfidService.TagReadEvent -= RfidService_TagReadEvent;
                _rfidService.TagProximityEvent -= RfidService_TagProximityEvent;
                _rfidService.InventoryStartedEvent -= RfidService_InventoryStartedEvent;
                _rfidService.InventoryStoppedEvent -= RfidService_InventoryStoppedEvent;
                _rfidService.TriggerPressedEvent -= RfidService_TriggerPressedEvent;
                _rfidService.TriggerReleasedEvent -= RfidService_TriggerReleasedEvent;
            }
        }

        private void RfidService_TriggerPressedEvent(object? sender, EventArgs e)
        {
            if (_rfidService == null) return;
            _rfidService.StartInventory();
        }

        private void RfidService_TriggerReleasedEvent(object? sender, EventArgs e)
        {
            if (_rfidService == null) return;
            _rfidService.StopInventory();
        }

        private void OnTagsSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateLocateButtonVisibility();
        }

        private void OnCheckBoxCheckedChanged(object sender, CheckedChangedEventArgs e)
        {
            UpdateLocateButtonVisibility();
        }

        private void UpdateLocateButtonVisibility()
        {
            // Kiểm tra xem có thẻ nào được chọn không (qua Checkbox hoặc Selection)
            bool hasSelection = ScannedTags.Any(t => t.IsSelected);
            gridActionButtons.IsVisible = hasSelection;
        }

        private async void OnLocateSelectedClicked(object sender, EventArgs e)
        {
            var selectedTagIds = ScannedTags.Where(t => t.IsSelected).Select(t => t.TagId).ToList();
            if (selectedTagIds.Count > 0 && _rfidService != null)
            {
                // Dừng quét nếu đang quét
                _rfidService.StopInventory();

                // Unsubscribe from trigger events so they don't fire here while on LocatePage
                _rfidService.TriggerPressedEvent -= RfidService_TriggerPressedEvent;
                _rfidService.TriggerReleasedEvent -= RfidService_TriggerReleasedEvent;
                
                await Navigation.PushAsync(new MultiLocatePage(selectedTagIds, _rfidService));
            }
        }


        private async void OnGoToLocateClicked(object sender, EventArgs e)
        {
            if (_rfidService != null)
            {
                // Dừng quét nếu đang quét
                _rfidService.StopInventory();

                // Unsubscribe from trigger events so they don't fire here while on LocatePage
                _rfidService.TriggerPressedEvent -= RfidService_TriggerPressedEvent;
                _rfidService.TriggerReleasedEvent -= RfidService_TriggerReleasedEvent;
                
                await Navigation.PushAsync(new MultiLocatePage(new List<string>(), _rfidService));
            }
        }

        private async void OnGoToInventoryClicked(object sender, EventArgs e)
        {
            if (_rfidService != null)
            {
                // Dừng quét nếu đang quét
                _rfidService.StopInventory();

                // Unsubscribe from trigger events so they don't fire here while on InventoryPage
                _rfidService.TriggerPressedEvent -= RfidService_TriggerPressedEvent;
                _rfidService.TriggerReleasedEvent -= RfidService_TriggerReleasedEvent;

                await Navigation.PushAsync(new InventoryPage(_rfidService, _dbService));
            }
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            if (_rfidService != null)
            {
                // Unsubscribe first to ensure no duplicates
                _rfidService.TagReadEvent -= RfidService_TagReadEvent;
                _rfidService.TagProximityEvent -= RfidService_TagProximityEvent;
                _rfidService.InventoryStartedEvent -= RfidService_InventoryStartedEvent;
                _rfidService.InventoryStoppedEvent -= RfidService_InventoryStoppedEvent;
                _rfidService.TriggerPressedEvent -= RfidService_TriggerPressedEvent;
                _rfidService.TriggerReleasedEvent -= RfidService_TriggerReleasedEvent;
                
                // Re-subscribe
                _rfidService.TagReadEvent += RfidService_TagReadEvent;
                _rfidService.TagProximityEvent += RfidService_TagProximityEvent;
                _rfidService.InventoryStartedEvent += RfidService_InventoryStartedEvent;
                _rfidService.InventoryStoppedEvent += RfidService_InventoryStoppedEvent;
                _rfidService.TriggerPressedEvent += RfidService_TriggerPressedEvent;
                _rfidService.TriggerReleasedEvent += RfidService_TriggerReleasedEvent;
            }
        }

        private void RfidService_InventoryStartedEvent(object? sender, EventArgs e)
        {
            _tagMap.Clear();
            MainThread.BeginInvokeOnMainThread(() =>
            {
                ScannedTags.Clear();
                btnStart.IsEnabled = false;
                btnStop.IsEnabled = true;
            });
        }

        private void RfidService_InventoryStoppedEvent(object? sender, EventArgs e)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                btnStart.IsEnabled = true;
                btnStop.IsEnabled = false;
            });
        }

        /// Kết nối máy quét qua Bluetooth.
        /// Tham khảo: AppMain.cs dòng 978-1064 (StartConnect)
        /// Quy trình: Dò tìm → Kết nối → Đăng ký event → Cập nhật UI
        private async void OnConnectClicked(object? sender, EventArgs e)
        {
            if (_rfidService == null) return;
            
            btnConnect.IsEnabled = false;
            lblStatus.Text = "Đang kết nối qua Bluetooth...";
            
            bool isConnected = await _rfidService.ConnectAsync();
            
            if (isConnected)
            {
                lblStatus.Text = "Đã kết nối";
                lblStatus.TextColor = Colors.Green;
                btnStart.IsEnabled = true;
                btnConnect.Text = "Ngắt kết nối";
                btnConnect.Clicked -= OnConnectClicked;
                btnConnect.Clicked += OnDisconnectClicked;
            }
            else
            {
                lblStatus.Text = "Kết nối thất bại";
                lblStatus.TextColor = Colors.Red;
            }
            btnConnect.IsEnabled = true;
        }

        /// Ngắt kết nối.
        /// Tham khảo: RFIDLibraryUtility.cs - Disconnect()
        private void OnDisconnectClicked(object? sender, EventArgs e)
        {
            if (_rfidService == null) return;
            
            // Ép buộc dừng quét trước khi ngắt kết nối
            _rfidService.StopInventory();
            
            _rfidService.Disconnect();
            
            lblStatus.Text = "Đã ngắt kết nối";
            lblStatus.TextColor = Colors.Red;
            btnStart.IsEnabled = false;
            btnStop.IsEnabled = false;
            
            btnConnect.Text = "Kết nối máy quét";
            btnConnect.Clicked -= OnDisconnectClicked;
            btnConnect.Clicked += OnConnectClicked;
        }

        /// Bắt đầu quét (Inventory).
        /// Tham khảo: RFIDLibraryUtility.cs - InventoryPerform() → reader.Inventory.Perform()
        private void OnStartClicked(object? sender, EventArgs e)
        {
            if (_rfidService == null) return;
            _rfidService.StartInventory();
        }

        /// Dừng quét.
        /// Tham khảo: RFIDLibraryUtility.cs - StopInventory() → reader.Inventory.Stop()
        private void OnStopClicked(object? sender, EventArgs e)
        {
            if (_rfidService == null) return;
            _rfidService.StopInventory();
        }

        /// Nhận dữ liệu tag và hiển thị lên danh sách.
        /// - Lấy TagID từ event args, đẩy lên UI qua Invoke()
        private void RfidService_TagReadEvent(object? sender, string tagId)
        {
            if (!_tagMap.ContainsKey(tagId))
            {
                var newTag = new SelectableTag { TagId = tagId, IsSelected = false, Rssi = -100, Count = 1 };
                if (_tagMap.TryAdd(tagId, newTag))
                {
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        ScannedTags.Add(newTag);
                    });
                }
            }
        }

        private void RfidService_TagProximityEvent(object? sender, (string TagId, short Rssi) e)
        {
            if (_tagMap.TryGetValue(e.TagId, out var existingTag))
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    existingTag.Rssi = e.Rssi;
                    existingTag.Count++;
                });
            }
        }
        private void OnLogoutClicked(object sender, EventArgs e)
        {
            // Dừng quét nếu đang quét
            _rfidService?.StopInventory();
            
            // Ngắt kết nối RFID nếu đang kết nối
            _rfidService?.Disconnect();
            
            // Đăng xuất
            _dbService.Logout();

            // Quay lại màn hình đăng nhập
            var loginPage = new LoginPage(_dbService);
            Application.Current!.Windows[0].Page = new NavigationPage(loginPage);
        }

        private async void OnTestOdooClicked(object sender, EventArgs e)
        {
            try
            {
                lblStatus.Text = "Đang lấy Token Odoo...";
                lblStatus.TextColor = Colors.Orange;
                
                string token = await _odooService.AuthenticateAsync();
                
                lblStatus.Text = "Odoo Token OK!";
                lblStatus.TextColor = Colors.Green;
                
                await DisplayAlert("Test Odoo", $"Lấy Token thành công!\n{token.Substring(0, Math.Min(token.Length, 20))}...", "OK");
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Lỗi kết nối Odoo";
                lblStatus.TextColor = Colors.Red;
                await DisplayAlert("Lỗi Odoo", ex.Message, "OK");
            }
        }
    }
}
