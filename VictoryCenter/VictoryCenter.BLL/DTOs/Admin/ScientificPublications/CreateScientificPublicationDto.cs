using Microsoft.AspNetCore.Http;
using VictoryCenter.DAL.Enums;

namespace VictoryCenter.BLL.DTOs.Admin.ScientificPublications;

public record CreateScientificPublicationDto
{
    public string Title { get; init; } = null!;
    public string Description { get; init; } = null!;
    public string? ExternalUrl { get; init; }
    public Status Status { get; init; }
    public IFormFile? File { get; init; }
}
