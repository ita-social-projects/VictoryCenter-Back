using AutoMapper;
using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.BlockTitles;
using VictoryCenter.BLL.Errors;
using VictoryCenter.BLL.Helpers;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.BLL.Commands.Admin.BlockTitles.Update;

public class UpdateBlockTitleHandler : IRequestHandler<UpdateBlockTitleCommand, Result<BlockTitleDto>>
{
    private readonly IMapper _mapper;
    private readonly IRepositoryWrapper _repositoryWrapper;
    private readonly TimeProvider _timeProvider;

    public UpdateBlockTitleHandler(IMapper mapper, IRepositoryWrapper repositoryWrapper, TimeProvider timeProvider)
    {
        _mapper = mapper;
        _repositoryWrapper = repositoryWrapper;
        _timeProvider = timeProvider;
    }

    public async Task<Result<BlockTitleDto>> Handle(
        UpdateBlockTitleCommand request,
        CancellationToken cancellationToken)
    {
        if (!BlockTitleConstants.SupportedKeys.Contains(request.Key))
        {
            return Result.Fail<BlockTitleDto>(
                NotFoundErrors.NotFoundByIdentifier(request.Key, typeof(BlockTitle)));
        }

        var languageIds = request.BlockTitle.Localizations.Select(localization => localization.LanguageId).ToList();
        var languages = (await _repositoryWrapper.LocalizationLanguagesRepository.GetAllAsync(
            new QueryOptions<LocalizationLanguage>
            {
                Filter = language => languageIds.Contains(language.Id),
                AsNoTracking = false
            })).ToDictionary(language => language.Id);

        var missingLanguageIds = languageIds.Where(id => !languages.ContainsKey(id)).ToList();

        if (missingLanguageIds.Count > 0)
        {
            return Result.Fail<BlockTitleDto>(
                NotFoundErrors.NotFound(missingLanguageIds, typeof(LocalizationLanguage)));
        }

        var entity = await GetOrCreateAsync(request.Key);
        var addedLanguageIds = languageIds
            .Except(entity.Localizations.Select(localization => localization.LanguageId))
            .ToList();

        UpdateSourceTitle(entity, request.BlockTitle.Title.Trim());

        foreach (var localization in request.BlockTitle.Localizations)
        {
            UpsertLocalization(entity, languages[localization.LanguageId], localization.Title.Trim());
        }

        entity.Version = Guid.NewGuid();

        try
        {
            await _repositoryWrapper.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
            when (exception is DbUpdateConcurrencyException || exception.IsUniqueConstraintException())
        {
            return Result.Fail<BlockTitleDto>(new ConcurrencyConflictError(BlockTitleConstants.ConcurrencyConflict));
        }
        catch (DbUpdateException exception) when (exception.IsForeignKeyConstraintException())
        {
            return Result.Fail<BlockTitleDto>(
                NotFoundErrors.NotFound(addedLanguageIds, typeof(LocalizationLanguage)));
        }

        return Result.Ok(_mapper.Map<BlockTitleDto>(entity));
    }

    private static void UpdateSourceTitle(BlockTitle entity, string title)
    {
        if (string.Equals(entity.Title, title, StringComparison.Ordinal))
        {
            return;
        }

        entity.Title = title;

        foreach (var localization in entity.Localizations)
        {
            localization.TranslationStatus = TranslationStatus.Outdated;
        }
    }

    private async Task<BlockTitle> GetOrCreateAsync(string key)
    {
        var entity = await _repositoryWrapper.BlockTitlesRepository.GetFirstOrDefaultAsync(
            new QueryOptions<BlockTitle>
            {
                Filter = blockTitle => blockTitle.Key == key,
                Include = query => query
                    .Include(blockTitle => blockTitle.Localizations)
                        .ThenInclude(localization => localization.Language),
                AsNoTracking = false
            });

        if (entity is null)
        {
            entity = new BlockTitle { Key = key, CreatedAt = _timeProvider.GetUtcNow() };
            await _repositoryWrapper.BlockTitlesRepository.CreateAsync(entity);
        }

        return entity;
    }

    private void UpsertLocalization(BlockTitle entity, LocalizationLanguage language, string title)
    {
        var localization = entity.Localizations.FirstOrDefault(item => item.LanguageId == language.Id);

        if (localization is null)
        {
            localization = new BlockTitleLocalization
            {
                LanguageId = language.Id,
                Language = language,
                CreatedAt = _timeProvider.GetUtcNow()
            };
            entity.Localizations.Add(localization);
        }
        else if (string.Equals(localization.Title, title, StringComparison.Ordinal))
        {
            return;
        }

        localization.Title = title;
        localization.TranslationStatus = TranslationStatus.Relevant;
    }
}
