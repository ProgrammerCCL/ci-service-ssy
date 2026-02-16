using System.ComponentModel.DataAnnotations;

namespace MyApi.DTO
{
    public class DenominationDTO {
        [Required]
        public required string Denom {get;set;}

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be greater than zero.")]
        public int Qty {get;set;}
    }

    public class PosCreateSaleDTO
    {
        [Required]
        public required string ReqId { get; set; }
        
        [Required]
        public required string PosId { get; set; }
        
        [Required]
        public required string MachineId { get; set; }
        
        [Required]
        public double Amount { get; set; }

        public bool? PrintReceipt { get; set; } = true;
    }

    public class PosCreateDispenseDTO
    {
        [Required]
        public required string ReqId { get; set; }
        
        [Required]
        public required string PosId { get; set; }
        
        [Required]
        public required string MachineId { get; set; }
        
        [Required]
        public double Amount { get; set; }

        public DenominationDTO[]? Denominations {get;set;}

        public bool? PrintReceipt { get; set; } = true;
    }

    public class PosCreateRefillDTO
    {
        [Required]
        public required string ReqId { get; set; }
        
        [Required]
        public required string PosId { get; set; }
        
        [Required]
        public required string MachineId { get; set; }   

        public bool? PrintReceipt { get; set; } = true;
    }

    public class PosPatchCancelDTO{
        [Required]
        public required string ReqId { get; set; }

        [Required]
        public bool CancelRequest { get; set; }

        public bool? Force {get;set;}
    }
}
