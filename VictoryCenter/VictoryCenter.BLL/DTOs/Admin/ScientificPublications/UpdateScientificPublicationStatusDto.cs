using VictoryCenter.DAL.Enums;

namespace VictoryCenter.BLL.DTOs.Admin.ScientificPublications;

public record UpdateScientificPublicationStatusDto
{
    public Status Status { get; init; }
}
