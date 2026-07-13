using System.Text.Json.Serialization;

namespace SampleApp_Bluetooth.Models
{
    public class OdooTokenRequest
    {
        [JsonPropertyName("grant_type")]
        public string GrantType { get; set; } = "client_credentials";

        [JsonPropertyName("client_id")]
        public string ClientId { get; set; } = string.Empty;

        [JsonPropertyName("client_secret")]
        public string ClientSecret { get; set; } = string.Empty;
    }

    public class OdooTokenResponse
    {
        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;

        [JsonPropertyName("api_token")]
        public string ApiToken { get; set; } = string.Empty;

        [JsonPropertyName("refresh_token")]
        public string RefreshToken { get; set; } = string.Empty;
    }

    public class OdooTaskResponse
    {
        [JsonPropertyName("has_task")]
        public bool HasTask { get; set; }

        [JsonPropertyName("task_id")]
        public int TaskId { get; set; }

        [JsonPropertyName("product_name")]
        public string ProductName { get; set; } = string.Empty;

        [JsonPropertyName("epc")]
        public string Epc { get; set; } = string.Empty;
    }

    public class OdooTaskStatusResponse
    {
        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;
    }

    public class OdooReportFoundRequest
    {
        [JsonPropertyName("epc")]
        public string Epc { get; set; } = string.Empty;

        [JsonPropertyName("reader")]
        public string Reader { get; set; } = string.Empty;

        [JsonPropertyName("rssi")]
        public short Rssi { get; set; }
    }

    public class OdooReportNotFoundRequest
    {
        [JsonPropertyName("reason")]
        public string Reason { get; set; } = string.Empty;
    }
}
