using FluentResults;
using MediatR;
using VictoryCenter.BLL.DTOs.Public.CompanyProfile;

namespace VictoryCenter.BLL.Queries.Public.CompanyProfile.Get;

public record GetPublicCompanyProfileQuery : IRequest<Result<PublicCompanyProfileDto>>;
