using System.Text.Json.Serialization;
using Newtonsoft.Json;

namespace MyApi.CwtModel
{
    public class CwtShopData
    {
        [JsonProperty("_id")]
        public required string Id { get; set; }
        
        [JsonProperty("name")]
        public required string Name { get; set; }
        
        [JsonProperty("code")]
        public required string Code { get; set; }
        
        [JsonProperty("address")]
        public string? Address { get; set; }
        
        [JsonProperty("organization")]
        public required CwtOrganization Organization { get; set; }
        
        [JsonProperty("owner")]
        public required CwtOwner Owner { get; set; }
        
        [JsonProperty("employees")]
        public List<CwtEmployee> Employees { get; set; } = [];
        
        [JsonProperty("machines")]
        public List<CwtMachine> Machines { get; set; } = [];
        
        [JsonProperty("billerName")]
        public string? BillerName { get; set; }
        
        [JsonProperty("billerTaxId")]
        public string? BillerTaxId { get; set; }
        
        [JsonProperty("postCode")]
        public string? PostCode { get; set; }
        
        [JsonProperty("lastSignIn")]
        public DateTime LastSignIn { get; set; }
    }

    public class CwtOrganization
    {
        [JsonProperty("_id")]
        public required string Id { get; set; }
        
        [JsonProperty("name")]
        public required string Name { get; set; }
    }

    public class CwtOwner
    {
        [JsonProperty("_id")]
        public required string Id { get; set; }
        
        [JsonProperty("displayName")]
        public required string DisplayName { get; set; }
    }

    public class CwtEmployee
    {
        [JsonProperty("_id")]
        public required string Id { get; set; }
        
        [JsonProperty("username")]
        public required string Username { get; set; }
        
        [JsonProperty("pin")]
        public required string Pin { get; set; }
        
        [JsonProperty("displayName")]
        public required string DisplayName { get; set; }
        
        [JsonProperty("isManager")]
        public bool IsManager { get; set; }
        
        [JsonProperty("permissions")]
        public List<string> Permissions { get; set; } = [];
    }

    public class CwtMachine
    {
        [JsonProperty("_id")]
        public required string Id { get; set; }
        
        [JsonProperty("mcName")]
        public string McName { get; set; } = "-";
        
        [JsonProperty("mcCode")]
        public string McCode { get; set; } = "-";
        
        [JsonProperty("mcModel")]
        public required string McModel { get; set; }
        
        [JsonProperty("mcType")]
        public required string McType { get; set; }
        
        [JsonProperty("serialNumber")]
        public required string SerialNumber { get; set; }
        
        [JsonProperty("mcSetCode")]
        public required string McSetCode { get; set; }
        
        [JsonProperty("ipAddress")]
        public required string IpAddress { get; set; }
        
        [JsonProperty("allowPosIp")]
        public required string AllowPosIp { get; set; }
        
        [JsonProperty("recycleModules")]
        public List<CwtRecycleModule> RecycleModules { get; set; } = [];
        
        [JsonProperty("collectionCassette")]
        public CwtCollectionCassette? CollectionCassette { get; set; }
        
        [JsonProperty("createdAt")]
        public DateTime CreatedAt { get; set; }
        
        [JsonProperty("updatedAt")]
        public DateTime UpdatedAt { get; set; }
    }

    public class CwtRecycleModule
    {
        [JsonProperty("denomination")]
        public double Denomination { get; set; }
        
        [JsonProperty("capacity")]
        public int Capacity { get; set; }
        
        [JsonProperty("refillPoint")]
        public int RefillPoint { get; set; }
        
        [JsonProperty("currentInventory")]
        public int CurrentInventory { get; set; }
    }

    public class CwtCollectionCassette
    {
        [JsonProperty("capacity")]
        public int Capacity { get; set; }
        
        [JsonProperty("currentInventory")]
        public int CurrentInventory { get; set; }
        
        [JsonProperty("details")]
        public List<CwtDenomQty> Details { get; set; } = [];
    }

    public class CwtDenomQty
    {
        [JsonProperty("denomination")]
        public double Denomination { get; set; }
        
        [JsonProperty("capacity")]
        public int Capacity { get; set; }
    }

    public class ShopInfoResponse
    {
        [JsonProperty("success")]
        public bool Success { get; set; }
        
        [JsonProperty("data")]
        public CwtShopData? Data { get; set; }
    }
}
