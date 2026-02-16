
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace MyApi.Model
{
    [Table("Shops")]
    public class Shop
    {
        [Key]
        [MaxLength(64)]
        [JsonPropertyName("id")]
        public required string Id { get; set; }

        [MaxLength(255)]
        [JsonPropertyName("name")]
        public required string Name { get; set; }

        [MaxLength(50)]
        [JsonPropertyName("code")]
        public required string Code { get; set; }

        [MaxLength(255)]
        [JsonPropertyName("address")]
        public required string Address { get; set; }

        [MaxLength(64)]
        [JsonPropertyName("organizationId")]
        public required string OrganizationId { get; set; }

        [MaxLength(255)]
        [JsonPropertyName("organizationName")]
        public required string OrganizationName { get; set; }

        [MaxLength(64)]
        [JsonPropertyName("ownerId")]
        public required string OwnerId { get; set; }

        [MaxLength(255)]
        [JsonPropertyName("ownerDisplayName")]
        public required string OwnerDisplayName { get; set; }

        [MaxLength(255)]
        [JsonPropertyName("billerName")]
        public required string BillerName { get; set; }

        [MaxLength(50)]
        [JsonPropertyName("billerTaxId")]
        public required string BillerTaxId { get; set; }

        [MaxLength(10)]
        [JsonPropertyName("postCode")]
        public required string PostCode { get; set; }

        [JsonPropertyName("lastSignIn")]
        public DateTime? LastSignIn { get; set; }

        [JsonPropertyName("version")]
        public int? Version { get; set; }
    }
}
