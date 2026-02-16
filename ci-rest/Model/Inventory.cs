using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace MyApi.Model
{
    [Table("Inventory")]
    public class Inventory
    {
        [Key]
        [MaxLength(50)]
        [JsonPropertyName("denom")]
        public required string Denom { get; set; }

        [JsonPropertyName("value")]
        public double Value { get; set; }

        [JsonPropertyName("stackerMin")]
        public int? Stacker_Min { get; set; }

        [JsonPropertyName("refillPoint")]
        public int? Refill_Point { get; set; }

        [Column("Inventory")]
        [JsonPropertyName("inventoryQty")]
        public int InventoryQty { get; set; }

        [JsonPropertyName("inStacker")]
        public int In_Stacker { get; set; }

        [JsonPropertyName("inCasset")]
        public int In_Casset { get; set; }
    }
}