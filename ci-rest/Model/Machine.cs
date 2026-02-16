using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace MyApi.Model
{
    [Table("Machines")]
    public class Machine
    {
        [Key]
        [MaxLength(64)]
        [JsonPropertyName("id")]
        public required string Id { get; set; }

        [MaxLength(64)]
        [JsonPropertyName("shopId")]
        public required string ShopId { get; set; }

        [MaxLength(255)]
        [JsonPropertyName("name")]
        public string Name { get; set; } = "";

        [MaxLength(50)]
        [JsonPropertyName("code")]
        public string Code { get; set; } = "";

        [MaxLength(24)]
        [JsonPropertyName("mcType")]
        public required string McType { get; set; }

        [MaxLength(50)]
        [JsonPropertyName("model")]
        public required string Model { get; set; }

        [MaxLength(50)]
        [JsonPropertyName("serialNumber")]
        public required string SerialNumber { get; set; }

        [MaxLength(50)]
        [JsonPropertyName("setCode")]
        public required string SetCode { get; set; }

        [MaxLength(50)]
        [JsonPropertyName("ipAddress")]
        public required string IpAddress { get; set; }

        [MaxLength(50)]
        [JsonPropertyName("allowPosIp")]
        public required string AllowPosIp { get; set; }

        [JsonPropertyName("collectionCapacity")]
        public int? CollectionCapacity { get; set; }

        [JsonPropertyName("collectionCurrentInventory")]
        public int? CollectionCurrentInventory { get; set; }

        [JsonPropertyName("createdAt")]
        public DateTime? CreatedAt { get; set; }

        [JsonPropertyName("updatedAt")]
        public DateTime? UpdatedAt { get; set; }

        [JsonPropertyName("version")]
        public int? Version { get; set; }
    }
}
