using SampleApp_Bluetooth.Services;
using SampleApp_Bluetooth.Models;
using System.Collections.ObjectModel;
using System;
using System.Collections.Generic;
using Microsoft.Maui.Controls;

namespace SampleApp_Bluetooth
{
    public partial class MultiLocatePage : ContentPage
    {
        private IRfidService _rfidService;
        private bool _isLocating = false;
        private IDispatcherTimer? _decayTimer;
        
        public ObservableCollection<TargetTag> TargetTags { get; set; } = new ObservableCollection<TargetTag>();

        public MultiLocatePage(List<string> selectedTagIds, IRfidService rfidService)
        {
            InitializeComponent();
            BindingContext = this;
            _rfidService = rfidService;

            // Mock dữ liệu sản phẩm để xem trước giao diện trong danh sách
            int count = 1;
            foreach (var id in selectedTagIds)
            {
                TargetTags.Add(new TargetTag 
                { 
                    TagId = id, 
                    Progress = 0,
                    ProductName = $"Máy tính HP {count++}", // dữ liệu mẫu
                    Quantity = 1 // dữ liệu mẫu
                });
            }

            colTargetTags.ItemsSource = TargetTags;
        }


        protected override void OnAppearing()
        {
            base.OnAppearing();
            if (_rfidService != null)
            {
                // Dọn dẹp trạng thái bị rò rỉ từ màn hình trước (nếu có)
                _rfidService.StopInventory();
                _rfidService.StopLocate();
                _isLocating = false;

                _rfidService.TagProximityEvent += RfidService_TagProximityEvent;
                _rfidService.LocationInfoEvent += RfidService_LocationInfoEvent;
                _rfidService.TriggerPressedEvent += RfidService_TriggerPressedEvent;
                _rfidService.TriggerReleasedEvent += RfidService_TriggerReleasedEvent;
            }
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            
            if (_rfidService != null)
            {
                _rfidService.TagProximityEvent -= RfidService_TagProximityEvent;
                _rfidService.LocationInfoEvent -= RfidService_LocationInfoEvent;
                _rfidService.TriggerPressedEvent -= RfidService_TriggerPressedEvent;
                _rfidService.TriggerReleasedEvent -= RfidService_TriggerReleasedEvent;
                
                if (_isLocating)
                {
                    if (TargetTags.Count == 1)
                        _rfidService.StopLocate();
                    else
                        _rfidService.StopInventory();
                    _isLocating = false;
                }
            }
        }

        private void RfidService_TriggerPressedEvent(object? sender, EventArgs e)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                StartLocating();
            });
        }

        private void RfidService_TriggerReleasedEvent(object? sender, EventArgs e)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                StopLocating();
            });
        }

        /// Cập nhật progress bar khi dùng Inventory (nhiều thẻ) - dựa trên RSSI.
        private void RfidService_TagProximityEvent(object? sender, (string TagId, short Rssi) e)
        {
            if (!_isLocating) return;
            
            var target = TargetTags.FirstOrDefault(t => t.TagId == e.TagId);
            if (target != null)
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    double progress = (e.Rssi + 80) / 50.0;
                    
                    if (progress < 0) progress = 0;
                    if (progress > 1) progress = 1;

                    target.Progress = progress;
                    target.LastSeenTime = DateTime.Now;
                });
            }
        }

        /// Cập nhật progress bar khi dùng TagLocationing (1 thẻ) - dựa trên RelativeDistance (0-100).
        private void RfidService_LocationInfoEvent(object? sender, short relativeDistance)
        {
            if (!_isLocating || TargetTags.Count != 1) return;

            MainThread.BeginInvokeOnMainThread(() =>
            {
                double progress = relativeDistance / 100.0;
                if (progress < 0) progress = 0;
                if (progress > 1) progress = 1;

                TargetTags[0].Progress = progress;
                TargetTags[0].LastSeenTime = DateTime.Now;
            });
        }

        private void OnAddManualTagClicked(object sender, EventArgs e)
        {
            string? tagId = entManualTag.Text?.Trim().ToUpper();
            if (!string.IsNullOrEmpty(tagId))
            {
                if (!TargetTags.Any(t => t.TagId == tagId))
                {
                    bool wasLocating = _isLocating;
                    if (wasLocating) StopLocating();

                    TargetTags.Add(new TargetTag { TagId = tagId, Progress = 0 });

                    if (wasLocating) StartLocating();
                }
                entManualTag.Text = string.Empty;
            }
        }

        private void OnLocateClicked(object sender, EventArgs e)
        {
            if (_isLocating)
            {
                StopLocating();
            }
            else
            {
                StartLocating();
            }
        }

        private void StartLocating()
        {
            if (_rfidService != null && !_isLocating)
            {
                if (TargetTags.Count == 1)
                {
                    // Dùng TagLocationing API (chỉ dò 1 thẻ) - Hỗ trợ phần cứng tự kêu bíp
                    _rfidService.StartLocate(TargetTags[0].TagId);
                }
                else
                {
                    // Dùng Inventory API để dò nhiều thẻ
                    _rfidService.StartInventory(); 
                }
                _isLocating = true;
                btnLocate.Text = "Dừng dò";
                btnLocate.BackgroundColor = Colors.Red;

                foreach (var target in TargetTags)
                {
                    target.Progress = 0; // RESET thanh khoảng cách về 0 khi bắt đầu mẻ quét mới
                    target.LastSeenTime = DateTime.Now;
                }

                if (_decayTimer == null)
                {
                    _decayTimer = Dispatcher.CreateTimer();
                    _decayTimer.Interval = TimeSpan.FromMilliseconds(500);
                    _decayTimer.Tick += (s, e) =>
                    {
                        if (!_isLocating) return;
                        var now = DateTime.Now;
                        foreach (var t in TargetTags)
                        {
                            // Rút ngắn thời gian rớt thanh xuống 1.5s để nhạy hơn
                            if (t.Progress > 0 && (now - t.LastSeenTime).TotalMilliseconds > 1500)
                            {
                                t.Progress = 0;
                            }
                        }
                    };
                }
                _decayTimer.Start();
            }
        }

        private void StopLocating()
        {
            if (_rfidService != null && _isLocating)
            {
                if (TargetTags.Count == 1)
                {
                    _rfidService.StopLocate();
                }
                else
                {
                    _rfidService.StopInventory();
                }
                _isLocating = false;
                btnLocate.Text = "Bắt đầu dò (hoặc bóp cò)";
                btnLocate.BackgroundColor = Color.FromArgb("#2196F3");

                _decayTimer?.Stop();
            }
        }
    }
}
