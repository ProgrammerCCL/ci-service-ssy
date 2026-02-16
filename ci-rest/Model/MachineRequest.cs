using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Numerics;
using System.Text.Json.Serialization;

namespace MyApi.Model
{
    [Table("MachineRequests")]
    public class MachineRequest
    {
        public MachineRequest()
        {
            DateTimeReq = DateTime.Now; // Set the default value here
            DateTimeFinish = null;
            Cancel_Request = false;
            Status = "WIP";
            PrintReceipt=true;
            Denom="[]";
            Amount=0;
            Cashin=0;
            Change=0;
            InvBefore=0;
        }

        [Key]
        public long ID { get; set; } // Changed from BigInteger to long

        [JsonPropertyName("reqID")]
        public required string ReqID { get; set; }

        [JsonPropertyName("clientReqID")]
        public required string ClientReqID { get; set; }

        [JsonPropertyName("posID")]
        public required string POSID { get; set; }

        [JsonPropertyName("machineID")]
        public required string MachineID { get; set; }

        [JsonPropertyName("request")]
        public required string Request { get; set; }

        [JsonPropertyName("dateTimeReq")]
        [Column(TypeName = "datetime")] // for MSSQL2005
        public DateTime DateTimeReq { get; set; }

        [JsonPropertyName("cancelRequest")]
        public bool Cancel_Request { get; set; }

        [JsonPropertyName("amount")]
        public double? Amount { get; set; }

        [JsonPropertyName("cashin")]
        public double? Cashin { get; set; }

        [JsonPropertyName("change")]
        public double? Change { get; set; }

        [JsonPropertyName("denom")]
        public string? Denom { get; set; }

        [JsonPropertyName("statusCoin")]
        public string? StatusCoin { get; set; }

        [JsonPropertyName("statusNote")]
        public string? StatusNote { get; set; }

        [JsonPropertyName("errorURL")]
        public string? ErrorURL { get; set; }

        [JsonPropertyName("status")]
        public string? Status { get; set; }

        [JsonPropertyName("dateTimeFinish")]
        [Column(TypeName = "datetime")] // for MSSQL2005
        public DateTime? DateTimeFinish { get; set; }

        [JsonPropertyName("syncStatus")]
        public bool SyncStatus { get; set; }

        [JsonPropertyName("printReceipt")]
        public bool PrintReceipt { get; set; }

        [JsonPropertyName("invBefore")]
        public double? InvBefore { get; set; }

        internal IEnumerable<object> EnumerateObject()
        {
            throw new NotImplementedException();
        }
    }
}