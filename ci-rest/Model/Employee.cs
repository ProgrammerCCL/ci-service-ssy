using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace MyApi.Model
{
    public class Employee
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("shopId")]
        public string ShopId { get; set; } = string.Empty;

        [JsonPropertyName("userName")]
        public string Username { get; set; } = string.Empty;

        [JsonPropertyName("pin")]
        public string Pin { get; set; } = string.Empty;

        [JsonPropertyName("displayName")]
        public string DisplayName { get; set; } = string.Empty;

        [JsonPropertyName("isManager")]
        public bool IsManager { get; set; }

        [JsonPropertyName("permissions")]
        public string Permissions { get; set; } = string.Empty;

        [JsonPropertyName("version")]
        public int Version { get; set; }
    }

}
