using System.ComponentModel.DataAnnotations;

namespace MyApi.DTO
{
    public class CreateEndOfDayDTO {
        [Required]
        public required string ReqId { get; set; }
        
        [Required]
        public required string PosId { get; set; }
        
        [Required]
        public required string MachineId { get; set; }

        public DenominationDTO[]? Denominations {get;set;}

        public bool? PrintReceipt { get; set; } = true;
    }

    public class CreateUnlockCassetteDTO{
        [Required]
        public required string ReqId { get; set; }
        
        [Required]
        public required string PosId { get; set; }
        
        [Required]
        public required string MachineId { get; set; }

        public bool? PrintReceipt { get; set; } = true;
    }

}