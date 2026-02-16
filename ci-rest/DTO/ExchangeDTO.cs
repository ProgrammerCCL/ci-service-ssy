using System.ComponentModel.DataAnnotations;

namespace MyApi.DTO
{
    public class CreateExchangeDTO
    {
        [Required]
        public required string ReqId { get; set; }
        
        [Required]
        public required string PosId { get; set; }
        
        [Required]
        public required string MachineId { get; set; }
        
        [Required]
        public double Amount { get; set; }

        [Required]
        public required DenominationDTO[] Denominations {get;set;}

        public bool? PrintReceipt { get; set; } = true;
    }

}
