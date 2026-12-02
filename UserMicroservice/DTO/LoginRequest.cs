using System.ComponentModel.DataAnnotations;

namespace UserMicroservice.DTO;

public record LoginRequest(
    [Required] string Password,
    [Required] string Email);