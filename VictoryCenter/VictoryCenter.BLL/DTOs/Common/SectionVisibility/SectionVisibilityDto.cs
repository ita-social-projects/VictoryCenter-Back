using System.Text.Json.Serialization;
using VictoryCenter.DAL.Enums;

namespace VictoryCenter.BLL.DTOs.Common.SectionVisibility;

public class SectionVisibilityDto
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public PublicSection Section { get; set; }

    public bool IsHidden { get; set; }
}
