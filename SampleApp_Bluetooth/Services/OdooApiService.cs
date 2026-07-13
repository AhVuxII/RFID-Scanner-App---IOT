using System.Net.Http.Headers;
using System.Text.Json;
using SampleApp_Bluetooth.Models;
using System.Text;

namespace SampleApp_Bluetooth.Services
{
    public class OdooApiService
    {
        private readonly HttpClient _httpClient;
        private string _accessToken = string.Empty;
        
        // Cấu hình từ kết quả phân tích Odoo Core API
        private const string OdooIpAddress = "192.168.1.33";
        private const string BaseUrl = $"http://{OdooIpAddress}:8069"; 
        private const string DatabaseName = "Coffe-shop";
        private const string ClientId = "app_012414378b38034de0edc0eb001cd7f9";
        private const string ClientSecret = "HAc3dzQ-c966_JeyYveahNR37oevLKU55IShO1loy0c";

        public OdooApiService()
        {
            _httpClient = new HttpClient();
        }

        // =============================================
        // 1. GET ACCESS TOKEN (POST /auth/token)
        // =============================================
        public async Task<string> AuthenticateAsync()
        {
            // API Token URL: http://192.168.1.33:8069/auth/token?db=Coffe-shop
            string tokenUrl = $"{BaseUrl}/auth/token?db={DatabaseName}";

            var requestBody = new OdooTokenRequest
            {
                GrantType = "client_credentials",
                ClientId = ClientId,
                ClientSecret = ClientSecret
            };

            string jsonBody = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

            // Tạo Request với Header đặc biệt
            var request = new HttpRequestMessage(HttpMethod.Post, tokenUrl);
            request.Headers.Add("X-Odoo-Database", DatabaseName);
            request.Content = content;

            var response = await _httpClient.SendAsync(request);
            
            if (response.IsSuccessStatusCode)
            {
                var jsonResult = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<OdooTokenResponse>(jsonResult);
                
                if (result != null && !string.IsNullOrEmpty(result.ApiToken))
                {
                    _accessToken = result.ApiToken;
                    return _accessToken;
                }
                throw new Exception("Odoo trả về thành công nhưng không có api_token.");
            }
            
            string error = await response.Content.ReadAsStringAsync();
            throw new Exception($"Lỗi xác thực Odoo ({response.StatusCode}): {error}");
        }

        // =============================================
        // HELPER: Tạo Request có sẵn Token & Database Header
        // =============================================
        private async Task<HttpRequestMessage> CreateAuthorizedRequestAsync(HttpMethod method, string path)
        {
            if (string.IsNullOrEmpty(_accessToken))
            {
                await AuthenticateAsync();
            }

            // Path phải bao gồm /rfid_mobile/v1 và query ?db=Coffe-shop theo chuẩn Odoo
            string url = $"{BaseUrl}/rfid_mobile/v1{path}?db={DatabaseName}";
            
            var request = new HttpRequestMessage(method, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
            request.Headers.Add("X-Odoo-Database", DatabaseName);
            
            return request;
        }

        // =============================================
        // 2. GET NEXT TASK (GET /api/tasks/next)
        // =============================================
        public async Task<OdooTaskResponse?> GetNextTaskAsync()
        {
            var request = await CreateAuthorizedRequestAsync(HttpMethod.Get, "/api/tasks/next");
            
            var response = await _httpClient.SendAsync(request);
            if (response.IsSuccessStatusCode)
            {
                var jsonResult = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<OdooTaskResponse>(jsonResult);
                return result;
            }
            return null;
        }

        // =============================================
        // 3. START TASK (POST /api/tasks/{id}/start)
        // =============================================
        public async Task<bool> StartTaskAsync(int taskId)
        {
            var request = await CreateAuthorizedRequestAsync(HttpMethod.Post, $"/api/tasks/{taskId}/start");
            var response = await _httpClient.SendAsync(request);
            return response.IsSuccessStatusCode;
        }

        // =============================================
        // 4. GET TASK STATUS (GET /api/tasks/{id})
        // =============================================
        public async Task<OdooTaskStatusResponse?> GetTaskStatusAsync(int taskId)
        {
            var request = await CreateAuthorizedRequestAsync(HttpMethod.Get, $"/api/tasks/{taskId}");
            var response = await _httpClient.SendAsync(request);
            if (response.IsSuccessStatusCode)
            {
                var jsonResult = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<OdooTaskStatusResponse>(jsonResult);
            }
            return null;
        }

        // =============================================
        // 5. REPORT FOUND (POST /api/tasks/{id}/found)
        // =============================================
        public async Task<bool> ReportFoundAsync(int taskId, string epc, short rssi, string reader = "Mobile_PDA")
        {
            var request = await CreateAuthorizedRequestAsync(HttpMethod.Post, $"/api/tasks/{taskId}/found");
            
            var body = new OdooReportFoundRequest
            {
                Epc = epc,
                Reader = reader,
                Rssi = rssi
            };
            request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

            var response = await _httpClient.SendAsync(request);
            return response.IsSuccessStatusCode;
        }

        // =============================================
        // 6. REPORT NOT FOUND (POST /api/tasks/{id}/not_found)
        // =============================================
        // Cập nhật URL thành /not_found (dựa vào hình 1: /api/tasks/{id}/not_found)
        // Hình 2 ghi là /not-found, ta dùng /not_found theo danh sách API v1
        public async Task<bool> ReportNotFoundAsync(int taskId, string reason = "timeout")
        {
            var request = await CreateAuthorizedRequestAsync(HttpMethod.Post, $"/api/tasks/{taskId}/not_found");
            
            var body = new OdooReportNotFoundRequest
            {
                Reason = reason
            };
            request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

            var response = await _httpClient.SendAsync(request);
            return response.IsSuccessStatusCode;
        }

        // =============================================
        // 7. CANCEL TASK (POST /api/tasks/{id}/cancel) 
        // Note: Hình 1 ghi Allowed Methods là GET. Hình 2 ghi POST. 
        // Tạm theo hình 2 (POST) vì hành động làm thay đổi state.
        // =============================================
        public async Task<bool> CancelTaskAsync(int taskId)
        {
            var request = await CreateAuthorizedRequestAsync(HttpMethod.Post, $"/api/tasks/{taskId}/cancel");
            var response = await _httpClient.SendAsync(request);
            return response.IsSuccessStatusCode;
        }
    }
}
