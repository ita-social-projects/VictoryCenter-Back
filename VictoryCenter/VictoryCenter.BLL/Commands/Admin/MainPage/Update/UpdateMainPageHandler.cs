using System.Data;
using AutoMapper;
using FluentResults;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.ImpactStatistics;
using VictoryCenter.BLL.DTOs.Admin.ImpactStatistics.Metrics;
using VictoryCenter.BLL.DTOs.Admin.Localization.MainPage;
using VictoryCenter.BLL.DTOs.Admin.Localization.MainPage.Metrics;
using VictoryCenter.BLL.DTOs.Admin.MainPages;
using VictoryCenter.BLL.Errors;
using VictoryCenter.BLL.Notifications.ReportFunds;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;
using ImpactStatisticsEntity = VictoryCenter.DAL.Entities.ImpactStatistics;
using MainPageEntity = VictoryCenter.DAL.Entities.MainPage;

namespace VictoryCenter.BLL.Commands.Admin.MainPage.Update;

public class UpdateMainPageHandler : IRequestHandler<UpdateMainPageCommand, Result<MainPageDto>>
{
    private readonly IRepositoryWrapper _repositoryWrapper;
    private readonly IMapper _mapper;
    private readonly IMediator _mediator;
    private readonly IValidator<UpdateMainPageCommand> _validator;

    public UpdateMainPageHandler(
        IRepositoryWrapper repositoryWrapper,
        IMapper mapper,
        IMediator mediator,
        IValidator<UpdateMainPageCommand> validator)
    {
        _repositoryWrapper = repositoryWrapper;
        _mapper = mapper;
        _mediator = mediator;
        _validator = validator;
    }

    public async Task<Result<MainPageDto>> Handle(UpdateMainPageCommand request, CancellationToken cancellationToken)
    {
        try
        {
            await using var transaction = await _repositoryWrapper.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);

            await _validator.ValidateAndThrowAsync(request, cancellationToken);

            var entity = await GetMainPageAggregateAsync();
            if (entity is null)
            {
                return Result.Fail<MainPageDto>(NotFoundErrors.NotFound());
            }

            var imageValidationResult = await ValidateImagesExistAsync(request.UpdateMainPageDto);
            if (imageValidationResult.IsFailed)
            {
                return Result.Fail<MainPageDto>(imageValidationResult.Errors);
            }

            var isNewImpactStatistics = entity.ImpactStatistics is null && request.UpdateMainPageDto.ImpactStatistics is not null;

            UpdateBaseFields(entity, request.UpdateMainPageDto);
            UpdateSections(entity, request.UpdateMainPageDto);
            SyncImpactStatistics(entity, request.UpdateMainPageDto.ImpactStatistics);

            await _repositoryWrapper.SaveChangesAsync();

            await SyncLocalizationsAsync(entity, request.UpdateMainPageDto.ImpactStatistics, isNewImpactStatistics);

            if (ShouldSyncRaisedFunds(entity, request.UpdateMainPageDto.ImpactStatistics))
            {
                await _mediator.Publish(new ReportFundsChangedNotification(), CancellationToken.None);
            }

            var resultEntity = await GetMainPageAggregateAsync(entity.Id);
            if (resultEntity is null)
            {
                return Result.Fail<MainPageDto>(ErrorMessagesConstants.FailedToUpdateEntityInDatabase(typeof(MainPageEntity)));
            }

            var result = _mapper.Map<MainPageEntity, MainPageDto>(resultEntity);
            await transaction.CommitAsync(cancellationToken);

            return Result.Ok(result);
        }
        catch (ValidationException vex)
        {
            return Result.Fail<MainPageDto>(vex.Errors.Select(e => (IError)new ValidationError(e.PropertyName, e.ErrorMessage)));
        }
        catch (DbUpdateException)
        {
            return Result.Fail<MainPageDto>(ErrorMessagesConstants.FailedToUpdateEntityInDatabase(typeof(MainPageEntity)));
        }
    }

    private async Task<MainPageEntity?> GetMainPageAggregateAsync(long? id = null)
    {
        var options = new QueryOptions<MainPageEntity>
        {
            AsNoTracking = false,
            Include = q => q
                .Include(e => e.Image)
                .Include(e => e.Localizations).ThenInclude(l => l.Language)
                .Include(e => e.MainAboutUs).ThenInclude(a => a!.Localizations).ThenInclude(l => l.Language)
                .Include(e => e.MainPartners).ThenInclude(p => p!.Localizations).ThenInclude(l => l.Language)
                .Include(e => e.MainDonations).ThenInclude(d => d!.Image)
                .Include(e => e.MainDonations).ThenInclude(d => d!.Localizations).ThenInclude(l => l.Language)
                .Include(e => e.ImpactStatistics).ThenInclude(s => s!.Image)
                .Include(e => e.ImpactStatistics).ThenInclude(s => s!.Localizations)
                .Include(e => e.ImpactStatistics).ThenInclude(s => s!.Metrics).ThenInclude(m => m.Localizations),
        };

        if (id.HasValue)
        {
            options.Filter = e => e.Id == id.Value;
        }

        return await _repositoryWrapper.MainPageRepository.GetFirstOrDefaultAsync(options);
    }

    private async Task<Result> ValidateImagesExistAsync(UpdateMainPageDto requestDto)
    {
        var requestedImageIds = new HashSet<long>();

        if (requestDto.ImageId.HasValue)
        {
            requestedImageIds.Add(requestDto.ImageId.Value);
        }

        if (requestDto.ImpactStatistics?.ImageId.HasValue == true)
        {
            requestedImageIds.Add(requestDto.ImpactStatistics.ImageId!.Value);
        }

        if (requestDto.MainDonations?.ImageId.HasValue == true)
        {
            requestedImageIds.Add(requestDto.MainDonations.ImageId!.Value);
        }

        if (requestedImageIds.Count == 0)
        {
            return Result.Ok();
        }

        var existingImageIds = (await _repositoryWrapper.ImageRepository.GetAllAsync(new QueryOptions<Image>
        {
            Filter = i => requestedImageIds.Contains(i.Id),
        }))
        .Select(i => i.Id)
        .ToHashSet();

        var nonExistingImageIds = requestedImageIds.Except(existingImageIds).ToList();
        if (nonExistingImageIds.Count > 0)
        {
            return Result.Fail(NotFoundErrors.NotFound(nonExistingImageIds, typeof(Image)));
        }

        return Result.Ok();
    }

    private void UpdateBaseFields(MainPageEntity entity, UpdateMainPageDto dto)
    {
        if (IsChanged(entity.Title, dto.Title) || IsChanged(entity.Description, dto.Description))
        {
            SetLocalizationsToOutdated<MainPageEntity>(entity.Localizations);
        }

        entity.Title = dto.Title;
        entity.Description = dto.Description;
        entity.ImageId = dto.ImageId;
    }

    private void UpdateSections(MainPageEntity entity, UpdateMainPageDto dto)
    {
        if (dto.MainAboutUs is not null)
        {
            if (entity.MainAboutUs is null)
            {
                entity.MainAboutUs = _mapper.Map<DAL.Entities.MainAboutUs>(dto.MainAboutUs);
            }
            else
            {
                if (IsChanged(entity.MainAboutUs.Title, dto.MainAboutUs.Title) ||
                    IsChanged(entity.MainAboutUs.Description, dto.MainAboutUs.Description))
                {
                    SetLocalizationsToOutdated<DAL.Entities.MainAboutUs>(entity.MainAboutUs.Localizations);
                }

                _mapper.Map(dto.MainAboutUs, entity.MainAboutUs);
            }
        }

        if (dto.MainPartners is not null)
        {
            if (entity.MainPartners is null)
            {
                entity.MainPartners = _mapper.Map<DAL.Entities.MainPartners>(dto.MainPartners);
            }
            else
            {
                if (IsChanged(entity.MainPartners.Title, dto.MainPartners.Title) ||
                    IsChanged(entity.MainPartners.Description, dto.MainPartners.Description))
                {
                    SetLocalizationsToOutdated<DAL.Entities.MainPartners>(entity.MainPartners.Localizations);
                }

                _mapper.Map(dto.MainPartners, entity.MainPartners);
            }
        }

        if (dto.MainDonations is not null)
        {
            if (entity.MainDonations is null)
            {
                entity.MainDonations = _mapper.Map<DAL.Entities.MainDonations>(dto.MainDonations);
            }
            else
            {
                if (IsChanged(entity.MainDonations.Title, dto.MainDonations.Title) ||
                    IsChanged(entity.MainDonations.Description, dto.MainDonations.Description))
                {
                    SetLocalizationsToOutdated<DAL.Entities.MainDonations>(entity.MainDonations.Localizations);
                }

                _mapper.Map(dto.MainDonations, entity.MainDonations);
            }
        }
    }

    private void SyncImpactStatistics(MainPageEntity entity, UpdateImpactStatisticDto? statDto)
    {
        if (statDto is null)
        {
            return;
        }

        if (entity.ImpactStatistics is null)
        {
            entity.ImpactStatistics = _mapper.Map<ImpactStatisticsEntity>(statDto);
            entity.ImpactStatistics.MainPageId = entity.Id;
            return;
        }

        if (IsChanged(entity.ImpactStatistics.Title, statDto.Title))
        {
            SetLocalizationsToOutdated<ImpactStatisticsEntity>(entity.ImpactStatistics.Localizations);
        }

        entity.ImpactStatistics.Title = statDto.Title;
        entity.ImpactStatistics.ImageId = statDto.ImageId;

        SyncMetrics(entity.ImpactStatistics, statDto.Metrics);
    }

    private static bool ShouldSyncRaisedFunds(MainPageEntity entity, UpdateImpactStatisticDto? statDto)
    {
        return statDto is not null
            && entity.ImpactStatistics?.Metrics.Any(metric => metric.Kind == MetricKind.RaisedFunds && metric.IsAutoSynced) == true;
    }

    private static void SyncMetrics(ImpactStatisticsEntity stat, ICollection<UpdateMetricDto> metricsDto)
    {
        var existingMetricsById = stat.Metrics.ToDictionary(m => m.Id);

        foreach (var metricDto in metricsDto)
        {
            if (!metricDto.Id.HasValue || !existingMetricsById.TryGetValue(metricDto.Id.Value, out var existingMetric))
            {
                continue;
            }

            if (IsChanged(existingMetric.Name, metricDto.Name) || existingMetric.Value != metricDto.Value)
            {
                SetLocalizationsToOutdated<Metric>(existingMetric.Localizations);
            }

            existingMetric.Value = metricDto.Value;
            existingMetric.Name = metricDto.Name;
            existingMetric.Prefix = metricDto.Prefix;
            existingMetric.IsAutoSynced = metricDto.IsAutoSynced;
        }
    }

    private static IEnumerable<(UpdateMetricDto Dto, Metric Entity)> PairMetricsWithEntities(
        ImpactStatisticsEntity impactEntity,
        ICollection<UpdateMetricDto> metricsDto,
        bool isNewImpactStatistics)
    {
        if (isNewImpactStatistics)
        {
            // The block was just mapped from this request, so its metrics are in request order.
            return metricsDto.Zip(impactEntity.Metrics, (dto, metric) => (dto, metric));
        }

        var metricsById = impactEntity.Metrics.ToDictionary(m => m.Id);

        return metricsDto
            .Where(dto => dto.Id.HasValue && metricsById.ContainsKey(dto.Id.Value))
            .Select(dto => (dto, metricsById[dto.Id!.Value]));
    }

    private async Task SyncLocalizationsAsync(
        MainPageEntity entity,
        UpdateImpactStatisticDto? statDto,
        bool isNewImpactStatistics)
    {
        var impactEntity = entity.ImpactStatistics;
        if (impactEntity is null || statDto is null)
        {
            return;
        }

        bool hasChanges = false;

        if (statDto.Localization is not null)
        {
            await SyncImpactStatisticsLocalizationAsync(impactEntity, statDto.Localization);
            hasChanges = true;
        }

        foreach (var (metricDto, metricEntity) in PairMetricsWithEntities(impactEntity, statDto.Metrics, isNewImpactStatistics))
        {
            if (metricDto.Localization is null)
            {
                continue;
            }

            await SyncMetricLocalizationAsync(metricEntity, metricDto.Localization);
            hasChanges = true;
        }

        if (hasChanges)
        {
            await _repositoryWrapper.SaveChangesAsync();
        }
    }

    private async Task SyncImpactStatisticsLocalizationAsync(
        ImpactStatisticsEntity impactEntity,
        UpdateImpactStatisticLocalizationDto localizationDto)
    {
        var existingLoc = impactEntity.Localizations
            .FirstOrDefault(l => l.LanguageId == localizationDto.LanguageId);

        if (existingLoc is null)
        {
            await _repositoryWrapper.ImpactStatisticsLocalizationsRepository.CreateAsync(
                new ImpactStatisticsLocalization
                {
                    EntityId = impactEntity.Id,
                    LanguageId = localizationDto.LanguageId,
                    Title = localizationDto.Title,
                });
            return;
        }

        var localizationChanged = IsChanged(existingLoc.Title, localizationDto.Title);

        existingLoc.Title = localizationDto.Title;

        if (localizationChanged)
        {
            existingLoc.TranslationStatus = TranslationStatus.Relevant;
        }
    }

    private async Task SyncMetricLocalizationAsync(Metric metricEntity, UpdateMetricLocalizationDto localizationDto)
    {
        var existingLoc = metricEntity.Localizations
            .FirstOrDefault(l => l.LanguageId == localizationDto.LanguageId);

        if (existingLoc is null)
        {
            await _repositoryWrapper.MetricLocalizationsRepository.CreateAsync(
                new MetricLocalization
                {
                    EntityId = metricEntity.Id,
                    LanguageId = localizationDto.LanguageId,
                    Value = localizationDto.Value,
                    Name = localizationDto.Name,
                });
            return;
        }

        var localizationChanged = IsChanged(existingLoc.Value, localizationDto.Value) ||
            IsChanged(existingLoc.Name, localizationDto.Name);

        existingLoc.Value = localizationDto.Value;
        existingLoc.Name = localizationDto.Name;

        if (localizationChanged)
        {
            existingLoc.TranslationStatus = TranslationStatus.Relevant;
        }
    }

    private static bool IsChanged(string? currentValue, string? newValue)
    {
        return !string.Equals(currentValue, newValue);
    }

    private static void SetLocalizationsToOutdated<TEntity>(IEnumerable<LocalizationBase<TEntity>> localizations)
        where TEntity : class
    {
        foreach (var localization in localizations)
        {
            localization.TranslationStatus = TranslationStatus.Outdated;
        }
    }
}
