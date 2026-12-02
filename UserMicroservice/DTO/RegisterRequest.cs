using System.ComponentModel.DataAnnotations;

namespace UserMicroservice.DTO;

public record RegisterRequest(
    [Required] string Name,
    [Required] string Password,
    [Required] string Email);