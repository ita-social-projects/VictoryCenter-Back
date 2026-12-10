using MediatR;
using VictoryCenter.DAL.Enums;

namespace VictoryCenter.BLL.Queries.Public.SectionVisibility.IsHidden;

public record IsSectionHiddenQuery(PublicSection Section) : IRequest<bool>;
