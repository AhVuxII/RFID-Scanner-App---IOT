#if ANDROID
// =============================================================================
// RFID Service cho Android - Kết nối qua BLUETOOTH
// =============================================================================
// Nguồn gốc code tham khảo:
//   1. AppMain.cs dòng 802-832 (DiscoverBTDevices)
//      → Khởi tạo Readers với ENUM_TRANSPORT.Bluetooth
//   2. RFIDLibraryUtility.cs dòng InitReaderList
//      → Dò tìm danh sách máy quét: readers.AvailableRFIDReaderList
//   3. RFIDLibraryUtility.cs dòng Connect/Disconnect
//      → Kết nối: rfidReader.Connect() / rfidReader.Disconnect()
//   4. AppMain.cs dòng 1097-1123 (RegisterEvents)
//      → Đăng ký event: AddEventsListener, SetTagReadEvent, v.v.
//   5. AppMain.cs dòng 446-508 (Inventory_TagDataReceived)
//      → Đọc tag: rfidReader.Actions.GetReadTags(100)
//   6. RFIDLibraryUtility.cs dòng InventoryPerform/StopInventory
//      → Quét: rfidReader.Actions.Inventory.Perform() / .Stop()
//
// Thay đổi so với code USB gốc:
//   - ENUM_TRANSPORT.Usb → ENUM_TRANSPORT.Bluetooth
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
        /// Tham khảo: RFIDLibraryUtility.cs - InitReaderList() + Connect()
        /// Tham khảo: AppMain.cs dòng 978-1064 (StartConnect)
        /// Quy trình: Lấy danh sách → Kết nối → Đăng ký event
        
        public async Task<bool> ConnectAsync()
        {
            TaskCompletionSource<bool> tcs = new TaskCompletionSource<bool>();

            var mainActivity = Platform.CurrentActivity as MainActivity;
            if (mainActivity != null)
            {
                // Tham khảo: ReaderModel.cs - CheckBTPermission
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

        /// <summary>
        /// Ngắt kết nối.
        /// Tham khảo: RFIDLibraryUtility.cs - Disconnect() → reader.Disconnect()
        /// </summary>
        public void Disconnect()
        {
            if (rfidReader != null && rfidReader.IsConnected)
            {
                rfidReader.Disconnect();
            }
        }

        /// <summary>
        /// Bắt đầu quét (Inventory).
        /// Tham khảo: RFIDLibraryUtility.cs - InventoryPerform() → reader.Inventory.Perform()
        /// </summary>
        public void StartInventory()
        {
            if (rfidReader != null && rfidReader.IsConnected)
            {
                rfidReader.Actions.Inventory.Perform();
                InventoryStartedEvent?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// Dừng quét.
        /// Tham khảo: RFIDLibraryUtility.cs - StopInventory() → reader.Inventory.Stop()
        /// </summary>
        public void StopInventory()
        {
            if (rfidReader != null && rfidReader.IsConnected)
            {
                rfidReader.Actions.Inventory.Stop();
                InventoryStoppedEvent?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// Bắt đầu dò vị trí thẻ (Tag Locationing).
        /// </summary>
        public void StartLocate(string tagId)
        {
            if (rfidReader != null && rfidReader.IsConnected)
            {
                rfidReader.Actions.TagLocationing.Perform(tagId, null, null);
                InventoryStartedEvent?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// Dừng dò vị trí thẻ.
        /// </summary>
        public void StopLocate()
        {
            if (rfidReader != null && rfidReader.IsConnected)
            {
                rfidReader.Actions.TagLocationing.Stop();
                InventoryStoppedEvent?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// Event handler khi có tag được đọc.
        /// Tham khảo: AppMain.cs dòng 446-508 (Inventory_TagDataReceived)
        /// - Lấy tags từ buffer: rfidReader.Actions.GetReadTags(100)
        /// - Lấy TagID từ mỗi tag và đẩy lên UI
        /// </summary>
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

        /// <summary>
        /// Event handler cho các sự kiện trạng thái (pin, nhiệt độ, trigger, v.v.).
        /// Tham khảo: AppMain.cs dòng 1097-1123 (RegisterEvents)
        /// </summary>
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
