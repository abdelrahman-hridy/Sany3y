using System.ComponentModel.DataAnnotations;
namespace Sany3y.Api.dtos;

public record UserSignup(
    [Required]string FirstName,
    [Required]String LastName,
    [Required]bool Type,
    [Required]String Email,
    [Required]String Password
);
