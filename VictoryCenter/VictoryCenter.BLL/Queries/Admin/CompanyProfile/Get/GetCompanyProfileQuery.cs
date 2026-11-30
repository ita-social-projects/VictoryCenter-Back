using FluentResults;
using MediatR;
using VictoryCenter.BLL.DTOs.Admin.CompanyProfiles;

namespace VictoryCenter.BLL.Queries.Admin.CompanyProfile.Get;

public record GetCompanyProfileQuery : IRequest<Result<CompanyProfileDto>>;
