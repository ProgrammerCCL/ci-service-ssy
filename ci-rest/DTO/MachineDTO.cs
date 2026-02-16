using System.ComponentModel.DataAnnotations;

namespace MyApi.DTO
{
    public class CreateResetDTO {
        [Required]
        public required string ReqId { get; set; }
        
        [Required]
        public required string PosId { get; set; }
    }
}