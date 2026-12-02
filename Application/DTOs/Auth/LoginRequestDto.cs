using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Auth;

public sealed record LoginRequestDto(
    [Required] [EmailAddress] [MaxLength(200)] string Email,
    [Required] [MaxLength(200)] string Password);
