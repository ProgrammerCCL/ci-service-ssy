using System.ComponentModel.DataAnnotations;

namespace MyApi.DTO
{
    public class EmployeeAuthDTO
    {
        [Required]
        public required string Username { get; set; } = string.Empty;

        [Required]
        public required string Pin { get; set; } = string.Empty;
        
    }

    public class CreateEmployeeDTO
    {
        [Required]
        public required string Username { get; set; }

        [Required]
        public required string Pin { get; set; }

        [Required]
        public required string DisplayName { get; set; }

        public bool IsManager { get; set; } = false;

        [Required]
        public required string[] Permissions { get; set; } = [];
    }

    public class UpdateEmployeeDTO{
        [Required]
        public required string DisplayName { get; set; }

        public bool IsManager { get; set; } = false;

        [Required]
        public required string[] Permissions { get; set; } = [];
    }


}

