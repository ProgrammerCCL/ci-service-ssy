using System.ComponentModel.DataAnnotations;

namespace MyApi.DTO
{
    public class DenomToPatch 
    {
        [Required]
        public required string Denom { get; set; }

        public int? StackerMin { get; set; }

        public int? RefillPoint { get; set; }
    }

    public class PatchInvDTO 
    {
        [Required]
        public required string ReqId { get; set; }
        
        public DenomToPatch[]? Denominations { get; set; }
    }
}
