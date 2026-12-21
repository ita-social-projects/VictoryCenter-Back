using AutoMapper;
using VictoryCenter.BLL.DTOs.Admin.BlockTitles;
using VictoryCenter.BLL.DTOs.Public.BlockTitles;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Entities.Localization;

namespace VictoryCenter.BLL.Mapping.BlockTitles;

public class BlockTitlesProfile : Profile
{
    public BlockTitlesProfile()
    {
        CreateMap<BlockTitle, BlockTitleDto>();
        CreateMap<BlockTitle, PublicBlockTitleDto>();
        CreateMap<BlockTitleLocalization, BlockTitleLocalizationDto>();
    }
}
