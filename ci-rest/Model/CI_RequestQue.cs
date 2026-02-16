using System.ComponentModel.DataAnnotations;

//namespace MyApi.Models
namespace MyApi.Model
{
    public class CI_RequestQue
    {
        [Key]
        public int ID { get; set; }
        public string? ReqID { get; set; }
        public string? POSID { get; set; }
        public string? MachineID { get; set; }
        public string? Request { get; set; }
        public DateTime DateTimeReq { get; set; }
        public bool Cancel_Request { get; set; }
        public decimal? Amount { get; set; }
        public decimal? Cashin { get; set; }
        public decimal? Change { get; set; }
        public string? Denom { get; set; }
        public string? StatusCoin { get; set; }
        public string? StatusNote { get; set; }
        public string? ErrorURL { get; set; }
        public string? Status { get; set; }
        public DateTime? DateTimeFinish { get; set; }
    }
}