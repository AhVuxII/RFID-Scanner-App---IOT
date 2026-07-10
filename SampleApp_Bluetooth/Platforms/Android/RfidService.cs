#if ANDROID
// =============================================================================
// RFID Service cho Android - Kết nối qua BLUETOOTH
// =============================================================================

using System;
using System.Threading.Tasks;
using Com.Zebra.Rfid.Api3;
using SampleApp_Bluetooth.Services;
using Microsoft.Maui.ApplicationModel;

namespace SampleApp_Bluetooth.Platforms.Android
{
    public class RfidService : Java.Lang.Object, IRfidService, IRfidEventsListener
    {
        private Readers readers;
        private RFIDReader rfidReader;

        public event EventHandler<string> TagReadEvent;
        public event EventHandler InventoryStartedEvent;
        public event EventHandler InventoryStoppedEvent;
        public event EventHandler TriggerPressedEvent;
        public event EventHandler TriggerReleasedEvent;
        public event EventHandler<short> LocationInfoEvent;
        public event EventHandler<(string TagId, short Rssi)> TagProximityEvent;

        public RfidService()
        {
            // Trì hoãn khởi tạo Readers cho đến khi có quyền Bluetooth
        }

        
        /// Kết nối máy quét qua Bluetooth.
        /// Quy trình: Lấy danh sách → Kết nối → Đăng ký event
        
        public async Task<bool> ConnectAsync()
        {
            TaskCompletionSource<bool> tcs = new TaskCompletionSource<bool>();

            var mainActivity = Platform.CurrentActivity as MainActivity;
            if (mainActivity != null)
            {
                // Xin quyền bluetooth
                mainActivity.CheckBTPermission(granted =>
                {
                    if (granted)
                    {
                        try
                        {
                            if (readers == null)
                            {
                                readers = new Readers(global::Android.App.Application.Context, ENUM_TRANSPORT.Bluetooth);
                            }

                            var availableReaders = readers.AvailableRFIDReaderList;
                            if (availableReaders != null && availableReaders.Count > 0)
                            {
                                rfidReader = availableReaders[0].RFIDReader;
                                rfidReader.Connect();

                                rfidReader.Events.AddEventsListener(this);
                                rfidReader.Events.SetInventoryStartEvent(true);
                                rfidReader.Events.SetInventoryStopEvent(true);
                                rfidReader.Events.SetTagReadEvent(true);
                                rfidReader.Events.SetReaderDisconnectEvent(true);
                                rfidReader.Events.SetHandheldEvent(true); // Nhận sự kiện bấm cò (Trigger)

                                tcs.SetResult(rfidReader.IsConnected);
                            }
                            else
                            {
                                tcs.SetResult(false);
                            }
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine("Connect Error: " + ex.Message);
                            tcs.SetResult(false);
                        }
                    }
                    else
                    {
                        tcs.SetResult(false);
                    }
                });
            }
            else
            {
                tcs.SetResult(false);
            }

            return await tcs.Task;
        }

        
        /// Ngắt kết nối.
        
        public void Disconnect()
        {
            if (rfidReader != null && rfidReader.IsConnected)
            {
                rfidReader.Disconnect();
            }
        }

        
        /// Bắt đầu quét (Inventory).
        
        public void StartInventory()
        {
            if (rfidReader != null && rfidReader.IsConnected)
            {
                rfidReader.Actions.Inventory.Perform();
                InventoryStartedEvent?.Invoke(this, EventArgs.Empty);
            }
        }

        
        /// Dừng quét.
        public void StopInventory()
        {
            if (rfidReader != null && rfidReader.IsConnected)
            {
                rfidReader.Actions.Inventory.Stop();
                InventoryStoppedEvent?.Invoke(this, EventArgs.Empty);
            }
        }

        
        /// Bắt đầu dò vị trí thẻ (Tag Locationing).
        
        public void StartLocate(string tagId)
        {
            if (rfidReader != null && rfidReader.IsConnected)
            {
                rfidReader.Actions.TagLocationing.Perform(tagId, null, null);
                InventoryStartedEvent?.Invoke(this, EventArgs.Empty);
            }
        }

        /// Dừng dò vị trí thẻ.
        
        public void StopLocate()
        {
            if (rfidReader != null && rfidReader.IsConnected)
            {
                rfidReader.Actions.TagLocationing.Stop();
                InventoryStoppedEvent?.Invoke(this, EventArgs.Empty);
            }
        }

        
        /// Event handler khi có tag được đọc.
        /// - Lấy tags từ buffer: rfidReader.Actions.GetReadTags(100)
        /// - Lấy TagID từ mỗi tag và đẩy lên UI
        
        public void EventReadNotify(RfidReadEvents e)
        {
            var tags = rfidReader.Actions.GetReadTags(100);
            if (tags != null)
            {
                foreach (var tag in tags)
                {
                    if (tag.LocationInfo != null)
                    {
                        LocationInfoEvent?.Invoke(this, tag.LocationInfo.RelativeDistance);
                    }
                    TagProximityEvent?.Invoke(this, (tag.TagID, tag.PeakRSSI));
                    TagReadEvent?.Invoke(this, tag.TagID);
                }
            }
        }

        
        /// Event handler cho các sự kiện trạng thái (pin, nhiệt độ, trigger, v.v.).
        public void EventStatusNotify(RfidStatusEvents e)
        {
            System.Diagnostics.Debug.WriteLine("Status Event: " + e.StatusEventData.StatusEventType);

            // Xử lý sự kiện bóp cò súng (Trigger)
            if (e.StatusEventData.StatusEventType == STATUS_EVENT_TYPE.HandheldTriggerEvent)
            {
                if (e.StatusEventData.HandheldTriggerEventData.HandheldEvent == HANDHELD_TRIGGER_EVENT_TYPE.HandheldTriggerPressed)
                {
                    System.Diagnostics.Debug.WriteLine("Trigger Pressed");
                    TriggerPressedEvent?.Invoke(this, EventArgs.Empty);
                }
                else if (e.StatusEventData.HandheldTriggerEventData.HandheldEvent == HANDHELD_TRIGGER_EVENT_TYPE.HandheldTriggerReleased)
                {
                    System.Diagnostics.Debug.WriteLine("Trigger Released");
                    TriggerReleasedEvent?.Invoke(this, EventArgs.Empty);
                }
            }
        }
    }
}
#endif
