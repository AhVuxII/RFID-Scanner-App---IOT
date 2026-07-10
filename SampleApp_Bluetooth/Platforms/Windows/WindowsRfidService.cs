using System;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SampleApp_Bluetooth.Services;

namespace SampleApp_Bluetooth.Platforms.Windows
{
    public class WindowsRfidService : IRfidService
    {
        public event EventHandler<string> TagReadEvent;
        public event EventHandler InventoryStartedEvent;
        public event EventHandler InventoryStoppedEvent;

        // Giữ lại vì IRfidService yêu cầu, nhưng sẽ không bao giờ được fire trên Windows
        // với kiến trúc SPP/ZETI hiện tại (xem ghi chú ở đầu file).
        public event EventHandler TriggerPressedEvent;
        public event EventHandler TriggerReleasedEvent;
        public event EventHandler<short> LocationInfoEvent;
        public event EventHandler<(string TagId, short Rssi)> TagProximityEvent;

        private SerialPort _port;
        private CancellationTokenSource _cts;
        private string _lastSentCommand;

        /// Cổng COM "RFID Service" (Outgoing) xác định qua tab COM Ports trong
        /// Bluetooth Settings. Ví dụ "COM9".
        public string PreferredPortName { get; set; } = "COM10";

        public int BaudRate { get; set; } = 115200;

        public async Task<bool> ConnectAsync()
        {
            foreach (var portName in GetCandidatePorts())
            {
                if (await TryOpenPortAsync(portName))
                    return true;
            }
            return false;
        }

        private string[] GetCandidatePorts()
        {
            if (!string.IsNullOrWhiteSpace(PreferredPortName))
                return new[] { PreferredPortName };

            return SerialPort.GetPortNames();
        }

        private async Task<bool> TryOpenPortAsync(string portName)
        {
            SerialPort port = null;
            try
            {
                port = new SerialPort(portName)
                {
                    BaudRate = BaudRate,
                    DataBits = 8,
                    Parity = Parity.None,
                    StopBits = StopBits.One,
                    Handshake = Handshake.None,
                    ReadTimeout = 500,
                    WriteTimeout = 500,
                    NewLine = "\r"
                };

                port.Open();
                await Task.Delay(300);

                if (!port.IsOpen)
                {
                    port.Dispose();
                    return false;
                }

                _port = port;
                _cts = new CancellationTokenSource();

                _ = Task.Run(() => ReadLoopAsync(_cts.Token));

                // Bước bắt buộc theo giao thức ZETI: thiết lập phiên làm việc
                // trước khi gọi bất kỳ lệnh nào khác (gv, in, a...).
                await Task.Delay(200);
                SendCommand("cn");

                return true;
            }
            catch (UnauthorizedAccessException)
            {
                port?.Dispose();
                return false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Không mở được {portName}: {ex.Message}");
                port?.Dispose();
                return false;
            }
        }

        private void SendCommand(string command)
        {
            if (_port == null || !_port.IsOpen) return;

            try
            {
                _lastSentCommand = command;
                _port.WriteLine(command);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi gửi lệnh '{command}': {ex.Message}");
            }
        }

        private async Task ReadLoopAsync(CancellationToken token)
        {
            var buffer = new StringBuilder();

            while (!token.IsCancellationRequested && _port != null && _port.IsOpen)
            {
                try
                {
                    if (_port.BytesToRead > 0)
                    {
                        string rawChunk = _port.ReadExisting();

                        string hexDump = string.Join(" ",
                            Encoding.ASCII.GetBytes(rawChunk).Select(b => b.ToString("X2")));
                        System.Diagnostics.Debug.WriteLine(
                            $"[RAW] ascii=\"{rawChunk.Replace("\r", "\\r").Replace("\n", "\\n")}\" hex=[{hexDump}]");

                        buffer.Append(rawChunk);

                        string content = buffer.ToString();
                        int splitIndex;
                        while ((splitIndex = content.IndexOfAny(new[] { '\r', '\n' })) >= 0)
                        {
                            string line = content.Substring(0, splitIndex).Trim();
                            content = content.Substring(splitIndex + 1);

                            if (!string.IsNullOrWhiteSpace(line))
                                ProcessLine(line);
                        }

                        buffer.Clear();
                        buffer.Append(content);
                    }
                    else
                    {
                        await Task.Delay(30, token);
                    }
                }
                catch (TimeoutException) { }
                catch (OperationCanceledException) { break; }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Lỗi đọc dữ liệu serial: {ex.Message}");
                    break;
                }
            }
        }

        private void ProcessLine(string line)
        {
            if (line.StartsWith("Command:", StringComparison.OrdinalIgnoreCase))
            {
                System.Diagnostics.Debug.WriteLine($"[ZETI status] {line}");
                return;
            }

            if (!string.IsNullOrEmpty(_lastSentCommand) &&
                line.Equals(_lastSentCommand, StringComparison.OrdinalIgnoreCase))
            {
                _lastSentCommand = null;
                return;
            }

            var fields = line.Split(',');
            string epc = fields.FirstOrDefault(LooksLikeEpc);

            if (epc == null)
            {
                System.Diagnostics.Debug.WriteLine($"[ZETI unrecognized] {line}");
                return;
            }

            short rssi = 0;
            var rssiField = fields.LastOrDefault(f => f.StartsWith("-") && short.TryParse(f, out _));
            if (rssiField != null)
                short.TryParse(rssiField, out rssi);

            TagReadEvent?.Invoke(this, epc);
            TagProximityEvent?.Invoke(this, (epc, rssi));
        }

        private static bool LooksLikeEpc(string field)
        {
            if (string.IsNullOrEmpty(field) || field.Length < 8)
                return false;

            foreach (char c in field)
            {
                if (!Uri.IsHexDigit(c))
                    return false;
            }
            return true;
        }

        public void Disconnect()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;

            if (_port != null)
            {
                try
                {
                    if (_port.IsOpen)
                    {
                        // Đảm bảo dừng hẳn thao tác đang chạy trước khi đóng cổng,
                        // tránh để máy quét kẹt ở trạng thái đang đọc liên tục.
                        SendCommand("a");
                        System.Threading.Thread.Sleep(100);
                        _port.Close();
                    }
                }
                catch { /* ignore */ }

                _port.Dispose();
                _port = null;
            }
        }

        public void StartInventory()
        {
            SendCommand("in");
            InventoryStartedEvent?.Invoke(this, EventArgs.Empty);
        }

        public void StopInventory()
        {
            // Lệnh ZETI đúng để dừng quét là "a" (abort).
            SendCommand("a");
            InventoryStoppedEvent?.Invoke(this, EventArgs.Empty);
        }

        public void StartLocate(string tagId)
        {
            System.Diagnostics.Debug.WriteLine("StartLocate được gọi (cần tra thêm lệnh ZETI locate cụ thể, ví dụ 'lo').");
        }

        public void StopLocate()
        {
            SendCommand("a");
        }
    }
}
