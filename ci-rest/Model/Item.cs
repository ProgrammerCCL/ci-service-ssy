using System.ComponentModel.DataAnnotations;

//namespace MyApi.Models
namespace MyApi.Model
{
    public class Item
    {
        [Key]
        public int Id { get; set; }
        public string? Name { get; set; }
    }
}