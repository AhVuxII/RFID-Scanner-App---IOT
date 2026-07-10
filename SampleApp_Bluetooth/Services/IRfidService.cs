using System;
using System.Threading.Tasks;

namespace SampleApp_Bluetooth.Services
{
    
    /// Interface chung cho dịch vụ RFID.
    /// Tham khảo code của hãng: RFIDLibraryUtility.cs - các hàm Connect, Disconnect, InventoryPerform, StopInventory
    public interface IRfidService
    {
        Task<bool> ConnectAsync();
        void Disconnect();
        void StartInventory();
        void StopInventory();
        void StartLocate(string tagId);
        void StopLocate();
        event EventHandler<string> TagReadEvent;
        event EventHandler InventoryStartedEvent;
        event EventHandler InventoryStoppedEvent;
        event EventHandler TriggerPressedEvent;
        event EventHandler TriggerReleasedEvent;
        event EventHandler<short> LocationInfoEvent;
        event EventHandler<(string TagId, short Rssi)> TagProximityEvent;
    }
}
