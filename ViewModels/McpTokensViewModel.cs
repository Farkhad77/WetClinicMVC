using System.ComponentModel.DataAnnotations;
using WetClinicMVC.Services.Dtos;

namespace WetClinicMVC.ViewModels;

public class McpTokensViewModel
{
    public IReadOnlyList<McpTokenDto> Tokens { get; set; } = Array.Empty<McpTokenDto>();

    /// <summary>Set only on the page shown right after creating a token.</summary>
    public string? NewToken { get; set; }
    public string? NewTokenName { get; set; }

    [Required(ErrorMessage = "Give the token a name."), StringLength(80)]
    [Display(Name = "Token name")]
    public string Name { get; set; } = string.Empty;
}
