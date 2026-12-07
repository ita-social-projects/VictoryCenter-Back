using System.Data;
using AutoMapper;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore.Storage;
using Moq;
using VictoryCenter.BLL.Commands.Admin.HippotherapyPrograms.Update;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.HippotherapyPrograms;
using VictoryCenter.BLL.DTOs.Admin.HippotherapyProgramSection;
using VictoryCenter.BLL.Interfaces.SlugService;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Entities.HippotherapyProgramContents;
using VictoryCenter.DAL.Entities.Localization;
using VictoryCenter.DAL.Enums;
using VictoryCenter.DAL.Repositories.Interfaces.Base;
using VictoryCenter.DAL.Repositories.Options;

namespace VictoryCenter.UnitTests.MediatRHandlersTests.HippotherapyPrograms;

public class UpdateHippotherapyProgramTests
{
    private readonly Mock<IMapper> _mapper = new();
    private readonly Mock<IRepositoryWrapper> _repo = new();
    private readonly Mock<IValidator<UpdateHippotherapyProgramCommand>> _validator = new();
    private readonly Mock<ISlugService> _slugService = new();
    private readonly Mock<IDbContextTransaction> _transactionMock = new();

    private static readonly List<HippotherapyProgramCategory> Categories =
    [
        new() { Id = 1, Name = "C1" },
        new() { Id = 2, Name = "C2" }
    ];

    private static readonly List<Image> Images =
    [
        new() { Id = 1, BlobName = "B1", MimeType = "image/png" },
        new() { Id = 2, BlobName = "B2", MimeType = "image/png" }
    ];

    [Fact]
    public async Task Handle_ValidRequest_UpdatesProgramName()
    {
        var program = Program();
        var sut = CreateSut(program: program, saveChanges: 1);

        await sut.Handle(Command(id: 1, dto: Dto(name: "NewName")), CancellationToken.None);

        Assert.Equal("NewName", program.Name);
    }

    [Fact]
    public async Task Handle_ValidRequest_ReplacesCategories()
    {
        var program = Program(categories: [new HippotherapyProgramCategory { Id = 99, Name = "Old" }]);
        var sut = CreateSut(program: program, saveChanges: 1);

        await sut.Handle(Command(id: 1, dto: Dto(categoryIds: [1, 2])), CancellationToken.None);

        Assert.Equal(2, program.Categories.Count);
    }

    [Fact]
    public async Task Handle_ValidRequest_ReplacesSections()
    {
        var program = Program(sections: [new HippotherapyProgramSection { Id = 1, Template = default, Order = 99, CreatedAt = DateTimeOffset.UtcNow, Contents = [] }]);
        var sut = CreateSut(program: program, saveChanges: 1);

        await sut.Handle(
            Command(id: 1, dto: Dto(sections:
            [
                CreateSection(0, CreateImageContent(0, 1)),
                CreateSection(1, CreateImageContent(0, 2))
            ])),
            CancellationToken.None);

        Assert.Equal(2, program.Sections.Count);
    }

    [Fact]
    public async Task Handle_ValidRequest_CallsUpdate()
    {
        var sut = CreateSut(program: Program(), saveChanges: 1);

        await sut.Handle(Command(id: 1, dto: Dto()), CancellationToken.None);

        _repo.Verify(r => r.HippotherapyProgramsRepository.Update(It.IsAny<HippotherapyProgram>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ValidRequest_CallsSaveChanges()
    {
        var sut = CreateSut(program: Program(), saveChanges: 1);

        await sut.Handle(Command(id: 1, dto: Dto()), CancellationToken.None);

        _repo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task Handle_ValidRequest_CallsSlugService()
    {
        var sut = CreateSut(program: Program(), saveChanges: 1);

        await sut.Handle(Command(id: 1, dto: Dto(name: "My Name")), CancellationToken.None);

        _slugService.Verify(
            s => s.GenerateUniqueHippotherapyProgramSlugAsync(1, "My Name", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_SaveChangesReturnsZero_ReturnsFailedToUpdateEntity()
    {
        var sut = CreateSut(program: Program(), saveChanges: 0);

        var result = await sut.Handle(Command(id: 1, dto: Dto()), CancellationToken.None);

        Assert.Contains(
            ErrorMessagesConstants.FailedToUpdateEntity(typeof(HippotherapyProgram)),
            result.Errors.Select(e => e.Message));
    }

    [Fact]
    public async Task Handle_ProgramNotFound_ReturnsNotFound()
    {
        var sut = CreateSut(program: null, saveChanges: 1);

        var result = await sut.Handle(Command(id: 1, dto: Dto()), CancellationToken.None);

        Assert.Contains(
            ErrorMessagesConstants.NotFound(1, typeof(HippotherapyProgram)),
            result.Errors.Select(e => e.Message));
    }

    [Fact]
    public async Task Handle_MissingCategory_ReturnsNotFoundError()
    {
        var sut = CreateSut(program: Program(), saveChanges: 1, categories: [Categories[0]]);

        var result = await sut.Handle(Command(id: 1, dto: Dto(categoryIds: [1, 2])), CancellationToken.None);

        Assert.Contains(
            ErrorMessagesConstants.NotFound([2], typeof(HippotherapyProgramCategory)),
            result.Errors.Select(e => e.Message));
    }

    [Fact]
    public async Task Handle_BackgroundImageNotFound_ReturnsNotFoundError()
    {
        var sut = CreateSut(program: Program(), saveChanges: 1);

        var result = await sut.Handle(Command(id: 1, dto: Dto(backgroundImageId: 999)), CancellationToken.None);

        Assert.Contains(
            ErrorMessagesConstants.NotFound(999, typeof(Image)),
            result.Errors.Select(e => e.Message));
    }

    [Fact]
    public async Task Handle_PreviewImageNotFound_ReturnsNotFoundError()
    {
        var sut = CreateSut(program: Program(), saveChanges: 1);

        var result = await sut.Handle(Command(id: 1, dto: Dto(previewImageId: 999)), CancellationToken.None);

        Assert.Contains(
            ErrorMessagesConstants.NotFound(999, typeof(Image)),
            result.Errors.Select(e => e.Message));
    }

    [Fact]
    public async Task Handle_SectionImageNotFound_ReturnsNotFoundError()
    {
        var sut = CreateSut(program: Program(), saveChanges: 1, images: [Images[0]]);

        var dto = Dto(
            status: Status.Draft,
            backgroundImageId: null,
            previewImageId: null,
            sections:
            [
                CreateSection(
                    0,
                    CreateImageContent(0, 1),
                    CreateImageContent(1, 2))]);

        var result = await sut.Handle(Command(id: 1, dto: dto), CancellationToken.None);

        Assert.Contains(result.Errors.Select(e => e.Message), m => m.Contains("Image") && m.Contains("'2'"));
    }

    [Fact]
    public async Task Handle_ImagesAreNull_ReturnsSuccess()
    {
        var sut = CreateSut(program: Program(), saveChanges: 1);

        var result = await sut.Handle(
            Command(id: 1, dto: Dto(status: Status.Draft, backgroundImageId: null, previewImageId: null)),
            CancellationToken.None);

        Assert.True(result.IsSuccess);

        _transactionMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ValidatorReturnsErrors_ReturnsFailed()
    {
        var sut = CreateSut(program: Program(), saveChanges: 1);
        SetUpValidatorToThrow("Name required");

        var result = await sut.Handle(Command(id: 1, dto: Dto()), CancellationToken.None);

        Assert.Contains(result.Errors.Select(e => e.Message), m => m.Contains("Name required"));
    }

    [Fact]
    public async Task Handle_NameDuplicate_SetsUniqueSlug()
    {
        var program = Program(slug: "old");
        var sut = CreateSut(program: program, saveChanges: 1);

        _slugService
            .Setup(s => s.GenerateUniqueHippotherapyProgramSlugAsync(program.Id, "New Program Name", It.IsAny<CancellationToken>()))
            .ReturnsAsync("new-program-name-1");

        await sut.Handle(Command(id: 1, dto: Dto(name: "New Program Name")), CancellationToken.None);

        Assert.Equal("new-program-name-1", program.Slug);
    }

    [Fact]
    public async Task Handle_SlugIsNull_RegeneratesSlug()
    {
        var program = Program(slug: null);
        var sut = CreateSut(program: program, saveChanges: 1);

        await sut.Handle(Command(id: 1, dto: Dto(name: "New Name")), CancellationToken.None);

        _slugService.Verify(
            s => s.GenerateUniqueHippotherapyProgramSlugAsync(program.Id, "New Name", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_ProgramFieldsChanged_MarksProgramLocalizationsOutdated()
    {
        var program = Program();
        program.Name = "SameName";
        program.Description = "SameDescription";
        program.Location = "Kyiv";
        program.ParticipantsCount = "10";
        program.MeetingsCount = "5";
        program.Localizations =
        [
            ProgramLocalization(1, TranslationStatus.Relevant),
            ProgramLocalization(2, TranslationStatus.Relevant)
        ];

        var dto = Dto(name: "SameName", description: "SameDescription", sections: []);
        dto.Location = "Lviv";
        dto.ParticipantsCount = "10";
        dto.MeetingsCount = "5";

        var sut = CreateSut(program: program, saveChanges: 1);

        await sut.Handle(Command(id: 1, dto: dto), CancellationToken.None);

        Assert.All(program.Localizations, l => Assert.Equal(TranslationStatus.Outdated, l.TranslationStatus));
    }

    [Fact]
    public async Task Handle_ProgramFieldsUnchanged_MarksProgramLocalizationsRelevant()
    {
        var program = Program();
        program.Name = "SameName";
        program.Description = "SameDescription";
        program.Location = "Kyiv";
        program.ParticipantsCount = "10";
        program.MeetingsCount = "5";
        program.Localizations =
        [
            ProgramLocalization(1, TranslationStatus.Relevant),
            ProgramLocalization(2, TranslationStatus.Relevant)
        ];

        var dto = Dto(name: "SameName", description: "SameDescription", sections: []);
        dto.Location = "Kyiv";
        dto.ParticipantsCount = "10";
        dto.MeetingsCount = "5";

        var sut = CreateSut(program: program, saveChanges: 1);

        await sut.Handle(Command(id: 1, dto: dto), CancellationToken.None);

        Assert.All(program.Localizations, l => Assert.Equal(TranslationStatus.Relevant, l.TranslationStatus));
    }

    [Fact]
    public async Task Handle_SameSectionStructureAndChangedTitle_MarksContentLocalizationsOutdated()
    {
        var content = new TitleProgramContent
        {
            Id = 1,
            ContentType = ContentType.Title,
            Order = 0,
            Title = "Old title",
            Localizations =
            [
                ContentLocalization(1, TranslationStatus.Relevant),
                ContentLocalization(2, TranslationStatus.Relevant)
            ]
        };

        var section = new HippotherapyProgramSection
        {
            Id = 1,
            Template = default,
            Order = 0,
            CreatedAt = DateTimeOffset.UtcNow,
            Contents = [content]
        };

        var program = Program(sections: [section]);
        var sut = CreateSut(program: program, saveChanges: 1);

        var dto = Dto(sections: [CreateSection(0, CreateTitleContent(0, "New title", id: 1), id: 1)]);

        await sut.Handle(Command(id: 1, dto: dto), CancellationToken.None);

        Assert.Equal("New title", ((TitleProgramContent)program.Sections.Single().Contents.Single()).Title);
        Assert.All(content.Localizations, l => Assert.Equal(TranslationStatus.Outdated, l.TranslationStatus));
    }

    [Fact]
    public async Task Handle_SameSectionStructureAndUnchangedTitle_KeepsExistingContentIdentity()
    {
        var content = new TitleProgramContent
        {
            Id = 1,
            ContentType = ContentType.Title,
            Order = 0,
            Title = "Same title",
            Localizations =
            [
                ContentLocalization(1, TranslationStatus.Relevant),
                ContentLocalization(2, TranslationStatus.Relevant)
            ]
        };

        var section = new HippotherapyProgramSection
        {
            Id = 1,
            Template = default,
            Order = 0,
            CreatedAt = DateTimeOffset.UtcNow,
            Contents = [content]
        };

        var program = Program(sections: [section]);
        var sut = CreateSut(program: program, saveChanges: 1);

        var dto = Dto(
            name: program.Name,
            description: program.Description,
            sections: [CreateSection(0, CreateTitleContent(0, "Same title", id: 1), id: 1)]);
        dto.Location = program.Location;
        dto.ParticipantsCount = program.ParticipantsCount;
        dto.MeetingsCount = program.MeetingsCount;

        await sut.Handle(Command(id: 1, dto: dto), CancellationToken.None);

        Assert.Same(content, program.Sections.Single().Contents.Single());
        Assert.All(content.Localizations, l => Assert.Equal(TranslationStatus.Relevant, l.TranslationStatus));
    }

    [Fact]
    public async Task Handle_NewSectionAdded_MarksProgramLocalizationsOutdatedWithoutClearingThem()
    {
        var content = new TitleProgramContent
        {
            Id = 1,
            ContentType = ContentType.Title,
            Order = 0,
            Title = "Same title",
            Localizations = [ContentLocalization(1, TranslationStatus.Relevant)]
        };
        var section = new HippotherapyProgramSection
        {
            Id = 1,
            Template = default,
            Order = 0,
            CreatedAt = DateTimeOffset.UtcNow,
            Contents = [content]
        };

        var program = Program(sections: [section]);
        program.Localizations =
        [
            ProgramLocalization(1, TranslationStatus.Relevant),
            ProgramLocalization(2, TranslationStatus.Relevant)
        ];

        var sut = CreateSut(program: program, saveChanges: 1);

        var dto = Dto(
            name: program.Name,
            description: program.Description,
            sections:
            [
                CreateSection(0, CreateTitleContent(0, "Same title", id: 1), id: 1),
                CreateSection(1, CreateImageContent(0, 2))
            ]);
        dto.Location = program.Location;
        dto.ParticipantsCount = program.ParticipantsCount;
        dto.MeetingsCount = program.MeetingsCount;

        await sut.Handle(Command(id: 1, dto: dto), CancellationToken.None);

        Assert.Equal(2, program.Sections.Count);
        Assert.All(program.Localizations, l => Assert.Equal(TranslationStatus.Outdated, l.TranslationStatus));
        Assert.Same(content, program.Sections.First().Contents.Single());
        Assert.All(content.Localizations, l => Assert.Equal(TranslationStatus.Relevant, l.TranslationStatus));
    }

    [Fact]
    public async Task Handle_SectionRemoved_RemovesOnlyThatSectionAndKeepsOtherLocalizations()
    {
        var keptContent = new TitleProgramContent
        {
            Id = 1,
            ContentType = ContentType.Title,
            Order = 0,
            Title = "Kept title",
            Localizations = [ContentLocalization(1, TranslationStatus.Relevant)]
        };
        var keptSection = new HippotherapyProgramSection
        {
            Id = 1,
            Template = default,
            Order = 0,
            CreatedAt = DateTimeOffset.UtcNow,
            Contents = [keptContent]
        };
        var removedSection = new HippotherapyProgramSection
        {
            Id = 2,
            Template = default,
            Order = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            Contents = []
        };

        var program = Program(sections: [keptSection, removedSection]);
        program.Localizations = [ProgramLocalization(1, TranslationStatus.Relevant)];

        var sut = CreateSut(program: program, saveChanges: 1);

        var dto = Dto(
            name: program.Name,
            description: program.Description,
            sections: [CreateSection(0, CreateTitleContent(0, "Kept title", id: 1), id: 1)]);
        dto.Location = program.Location;
        dto.ParticipantsCount = program.ParticipantsCount;
        dto.MeetingsCount = program.MeetingsCount;

        await sut.Handle(Command(id: 1, dto: dto), CancellationToken.None);

        Assert.Single(program.Sections);
        Assert.Same(keptSection, program.Sections.Single());
        Assert.All(program.Localizations, l => Assert.Equal(TranslationStatus.Relevant, l.TranslationStatus));
        Assert.All(keptContent.Localizations, l => Assert.Equal(TranslationStatus.Relevant, l.TranslationStatus));
    }

    [Fact]
    public async Task Handle_ExistingContentReordered_UpdatesOrderWithoutMarkingLocalizationsOutdated()
    {
        var content = new TitleProgramContent
        {
            Id = 1,
            ContentType = ContentType.Title,
            Order = 0,
            Title = "Same title",
            Localizations = [ContentLocalization(1, TranslationStatus.Relevant)]
        };
        var section = new HippotherapyProgramSection { Id = 1, Template = default, Order = 0, CreatedAt = DateTimeOffset.UtcNow, Contents = [content] };
        var program = Program(sections: [section]);
        var sut = CreateSut(program: program, saveChanges: 1);

        var dto = Dto(
            name: program.Name,
            description: program.Description,
            sections: [CreateSection(0, CreateTitleContent(3, "Same title", id: 1), id: 1)]);
        dto.Location = program.Location;
        dto.ParticipantsCount = program.ParticipantsCount;
        dto.MeetingsCount = program.MeetingsCount;

        await sut.Handle(Command(id: 1, dto: dto), CancellationToken.None);

        Assert.Equal(3, content.Order);
        Assert.All(content.Localizations, l => Assert.Equal(TranslationStatus.Relevant, l.TranslationStatus));
    }

    [Fact]
    public async Task Handle_NewContentAddedToExistingSection_MarksProgramLocalizationsOutdatedWithoutTouchingExistingContent()
    {
        var existingContent = new TitleProgramContent
        {
            Id = 1,
            ContentType = ContentType.Title,
            Order = 0,
            Title = "Same title",
            Localizations = [ContentLocalization(1, TranslationStatus.Relevant)]
        };
        var section = new HippotherapyProgramSection
        {
            Id = 1,
            Template = default,
            Order = 0,
            CreatedAt = DateTimeOffset.UtcNow,
            Contents = [existingContent]
        };

        var program = Program(sections: [section]);
        program.Localizations =
        [
            ProgramLocalization(1, TranslationStatus.Relevant),
            ProgramLocalization(2, TranslationStatus.Relevant)
        ];

        var sut = CreateSut(program: program, saveChanges: 1);

        var sectionWithNewContent = CreateSection(
            0,
            CreateTitleContent(0, "Same title", id: 1),
            id: 1);
        sectionWithNewContent.Contents!.Add(CreateDescriptionContent(1, "New pair description"));

        var dto = Dto(
            name: program.Name,
            description: program.Description,
            sections: [sectionWithNewContent]);
        dto.Location = program.Location;
        dto.ParticipantsCount = program.ParticipantsCount;
        dto.MeetingsCount = program.MeetingsCount;

        await sut.Handle(Command(id: 1, dto: dto), CancellationToken.None);

        Assert.Equal(2, program.Sections.Single().Contents.Count);
        Assert.All(program.Localizations, l => Assert.Equal(TranslationStatus.Outdated, l.TranslationStatus));
        Assert.Same(existingContent, program.Sections.Single().Contents.Single(c => c.Id == 1));
        Assert.All(existingContent.Localizations, l => Assert.Equal(TranslationStatus.Relevant, l.TranslationStatus));

        var addedContent = Assert.IsType<DescriptionProgramContent>(
            program.Sections.Single().Contents.Single(c => c.Id != 1));
        Assert.Equal("New pair description", addedContent.Description);
        Assert.Equal(1, addedContent.Order);
    }

    [Fact]
    public async Task Handle_ContentRemovedFromExistingSection_DoesNotChangeProgramLocalizationsStatus()
    {
        var keptContent = new TitleProgramContent
        {
            Id = 1,
            ContentType = ContentType.Title,
            Order = 0,
            Title = "Kept title",
            Localizations = [ContentLocalization(1, TranslationStatus.Relevant)]
        };
        var removedContent = new DescriptionProgramContent
        {
            Id = 2,
            ContentType = ContentType.Description,
            Order = 1,
            Description = "Removed description",
            Localizations = [ContentLocalization(1, TranslationStatus.Relevant)]
        };
        var section = new HippotherapyProgramSection
        {
            Id = 1,
            Template = default,
            Order = 0,
            CreatedAt = DateTimeOffset.UtcNow,
            Contents = [keptContent, removedContent]
        };

        var program = Program(sections: [section]);
        program.Localizations =
        [
            ProgramLocalization(1, TranslationStatus.Relevant),
            ProgramLocalization(2, TranslationStatus.Relevant)
        ];

        var sut = CreateSut(program: program, saveChanges: 1);

        var dto = Dto(
            name: program.Name,
            description: program.Description,
            sections: [CreateSection(0, CreateTitleContent(0, "Kept title", id: 1), id: 1)]);
        dto.Location = program.Location;
        dto.ParticipantsCount = program.ParticipantsCount;
        dto.MeetingsCount = program.MeetingsCount;

        await sut.Handle(Command(id: 1, dto: dto), CancellationToken.None);

        Assert.Single(program.Sections.Single().Contents);
        Assert.All(program.Localizations, l => Assert.Equal(TranslationStatus.Relevant, l.TranslationStatus));
        Assert.All(keptContent.Localizations, l => Assert.Equal(TranslationStatus.Relevant, l.TranslationStatus));
        Assert.Equal(0, program.Sections.Single().Contents.Single().Order);
        Assert.Same(keptContent, program.Sections.Single().Contents.Single());
    }

    [Fact]
    public async Task Handle_SameStructureAndChangedDescription_MarksContentLocalizationsOutdated()
    {
        var content = new DescriptionProgramContent
        {
            Id = 1,
            ContentType = ContentType.Description,
            Order = 0,
            Description = "Old description",
            Localizations = [ContentLocalization(1, TranslationStatus.Relevant)]
        };
        var section = new HippotherapyProgramSection { Id = 1, Template = default, Order = 0, CreatedAt = DateTimeOffset.UtcNow, Contents = [content] };
        var program = Program(sections: [section]);
        var sut = CreateSut(program: program, saveChanges: 1);

        await sut.Handle(Command(id: 1, dto: Dto(sections: [CreateSection(0, CreateDescriptionContent(0, "New description", id: 1), id: 1)])), CancellationToken.None);

        Assert.Equal(TranslationStatus.Outdated, content.Localizations.Single().TranslationStatus);
    }

    [Fact]
    public async Task Handle_SameStructureAndChangedAuthor_MarksContentLocalizationsOutdated()
    {
        var content = new AuthorProgramContent
        {
            Id = 1,
            ContentType = ContentType.Author,
            Order = 0,
            Name = "Old author",
            Localizations = [ContentLocalization(1, TranslationStatus.Relevant)]
        };
        var section = new HippotherapyProgramSection { Id = 1, Template = default, Order = 0, CreatedAt = DateTimeOffset.UtcNow, Contents = [content] };
        var program = Program(sections: [section]);
        var sut = CreateSut(program: program, saveChanges: 1);

        await sut.Handle(Command(id: 1, dto: Dto(sections: [CreateSection(0, CreateAuthorContent(0, "New author", id: 1), id: 1)])), CancellationToken.None);

        Assert.Equal(TranslationStatus.Outdated, content.Localizations.Single().TranslationStatus);
    }

    [Fact]
    public async Task Handle_SameStructureAndChangedFaqQuestion_MarksContentLocalizationsOutdated()
    {
        var faqQuestion = new FaqQuestion { Id = 10, QuestionText = "Old question", AnswerText = "Old answer" };
        var content = new FaqQuestionProgramContent
        {
            Id = 1,
            ContentType = ContentType.FaqQuestion,
            Order = 0,
            FaqQuestionId = 10,
            FaqQuestion = faqQuestion,
            Localizations = [ContentLocalization(1, TranslationStatus.Relevant)]
        };
        var section = new HippotherapyProgramSection { Id = 1, Template = default, Order = 0, CreatedAt = DateTimeOffset.UtcNow, Contents = [content] };
        var program = Program(sections: [section]);
        var sut = CreateSut(program: program, saveChanges: 1);

        var dto = Dto(sections: [CreateSection(0, CreateFaqQuestionContent(0, 10, "New question", "New answer", id: 1), id: 1)]);

        await sut.Handle(Command(id: 1, dto: dto), CancellationToken.None);

        Assert.Equal("New question", faqQuestion.QuestionText);
        Assert.Equal("New answer", faqQuestion.AnswerText);
        Assert.Equal(TranslationStatus.Outdated, content.Localizations.Single().TranslationStatus);
    }

    [Fact]
    public async Task Handle_SameStructureAndImageChanged_MarksContentLocalizationsOutdated()
    {
        var content = new ImageProgramContent
        {
            Id = 1,
            ContentType = ContentType.Image,
            Order = 0,
            ImageId = 1,
            Image = Images[0],
            Localizations = [ContentLocalization(1, TranslationStatus.Relevant)]
        };
        var section = new HippotherapyProgramSection { Id = 1, Template = default, Order = 0, CreatedAt = DateTimeOffset.UtcNow, Contents = [content] };
        var program = Program(sections: [section]);
        var sut = CreateSut(program: program, saveChanges: 1);

        await sut.Handle(Command(id: 1, dto: Dto(sections: [CreateSection(0, CreateImageContent(0, 2, id: 1), id: 1)])), CancellationToken.None);

        Assert.Equal(2, content.ImageId);
        Assert.Equal(TranslationStatus.Outdated, content.Localizations.Single().TranslationStatus);
    }

    [Fact]
    public async Task Handle_CategoriesUnchanged_KeepsExistingCategories()
    {
        var program = Program(categories: [new HippotherapyProgramCategory { Id = 1, Name = "C1" }, new HippotherapyProgramCategory { Id = 2, Name = "C2" }]);
        var sut = CreateSut(program: program, saveChanges: 1);

        await sut.Handle(Command(id: 1, dto: Dto(categoryIds: [1, 2])), CancellationToken.None);

        Assert.Equal(2, program.Categories.Count);
        Assert.Contains(program.Categories, c => c.Id == 1);
        Assert.Contains(program.Categories, c => c.Id == 2);
    }

    private UpdateHippotherapyProgramHandler CreateSut(
        HippotherapyProgram? program,
        int saveChanges,
        List<HippotherapyProgramCategory>? categories = null,
        List<Image>? images = null)
    {
        SetUpValidatorSuccess();
        SetUpMapper();
        SetUpRepositories(program, saveChanges, categories ?? Categories, images ?? Images);
        SetUpSlugService();

        return new UpdateHippotherapyProgramHandler(_mapper.Object, _repo.Object, _validator.Object, _slugService.Object);
    }

    private void SetUpValidatorSuccess()
    {
        _validator.Reset();

        var ok = new ValidationResult();

        _validator
            .Setup(v => v.ValidateAsync(It.IsAny<UpdateHippotherapyProgramCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ok);

        _validator
            .Setup(v => v.ValidateAsync(It.IsAny<ValidationContext<UpdateHippotherapyProgramCommand>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ok);
    }

    private void SetUpMapper()
    {
        _mapper.Reset();

        _mapper
            .Setup(m => m.Map(It.IsAny<UpdateHippotherapyProgramDto>(), It.IsAny<HippotherapyProgram>()))
            .Returns((UpdateHippotherapyProgramDto src, HippotherapyProgram dest) =>
            {
                dest.Name = src.Name;
                dest.Description = src.Description;
                dest.Status = src.Status;
                dest.Location = src.Location;
                dest.ParticipantsCount = src.ParticipantsCount;
                dest.MeetingsCount = src.MeetingsCount;
                dest.BackgroundImageId = src.BackgroundImageId;
                dest.PreviewImageId = src.PreviewImageId;
                return dest;
            });

        _mapper
            .Setup(m => m.Map<HippotherapyProgramDto>(It.IsAny<HippotherapyProgram>()))
            .Returns((HippotherapyProgram p) => new HippotherapyProgramDto
            {
                Id = p.Id,
                Name = p.Name,
                Description = p.Description,
                Status = p.Status,
                Location = p.Location,
                ParticipantsCount = p.ParticipantsCount,
                MeetingsCount = p.MeetingsCount,
                BackgroundImage = null,
                PreviewImage = null,
                Categories = [],
                Sections = []
            });
    }

    private void SetUpRepositories(
        HippotherapyProgram? program,
        int saveChanges,
        List<HippotherapyProgramCategory> categories,
        List<Image> images)
    {
        _repo.Reset();

        _repo
            .Setup(r => r.HippotherapyProgramsRepository.GetFirstOrDefaultAsync(It.IsAny<QueryOptions<HippotherapyProgram>>()))
            .ReturnsAsync(program);

        _repo
            .Setup(r => r.HippotherapyProgramCategoriesRepository.GetAllAsync(It.IsAny<QueryOptions<HippotherapyProgramCategory>>()))
            .ReturnsAsync((QueryOptions<HippotherapyProgramCategory> options) =>
            {
                var predicate = options.Filter?.Compile();
                return predicate is null ? categories : [.. categories.Where(predicate)];
            });

        _repo
            .Setup(r => r.ImageRepository.GetFirstOrDefaultAsync(It.IsAny<QueryOptions<Image>>()))
            .ReturnsAsync((QueryOptions<Image> options) =>
            {
                var predicate = options.Filter?.Compile();
                return predicate is null ? images.FirstOrDefault() : images.FirstOrDefault(predicate);
            });

        _repo
            .Setup(r => r.ImageRepository.GetAllAsync(It.IsAny<QueryOptions<Image>>()))
            .ReturnsAsync((QueryOptions<Image> options) =>
            {
                var predicate = options.Filter?.Compile();
                return predicate is null ? images : [.. images.Where(predicate)];
            });

        _repo
            .Setup(r => r.HippotherapyProgramsRepository.Update(It.IsAny<HippotherapyProgram>()));

        _repo
            .Setup(r => r.FaqQuestionsRepository.GetAllAsync(It.IsAny<QueryOptions<FaqQuestion>>()))
            .ReturnsAsync([]);

        _repo
            .Setup(r => r.SaveChangesAsync())
            .ReturnsAsync(saveChanges);

        _repo
            .Setup(r => r.BeginTransactionAsync(IsolationLevel.Serializable, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_transactionMock.Object);
    }

    private void SetUpValidatorToThrow(string message)
    {
        _validator.Reset();

        var failures = new List<ValidationFailure>
        {
            new("UpdateProgramDto.Name", message)
        };

        var ex = new ValidationException(failures);

        _validator
            .Setup(v => v.ValidateAsync(It.IsAny<UpdateHippotherapyProgramCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(ex);

        _validator
            .Setup(v => v.ValidateAsync(It.IsAny<ValidationContext<UpdateHippotherapyProgramCommand>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(ex);
    }

    private void SetUpSlugService()
    {
        _slugService
            .Setup(s => s.GenerateUniqueHippotherapyProgramSlugAsync(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((long _, string name, CancellationToken _) => name.ToLowerInvariant().Replace(" ", "-"));

        _slugService
            .Setup(s => s.GenerateSlug(It.IsAny<string>()))
            .Returns((string input) => input.ToLowerInvariant().Replace(" ", "-"));
    }

    private static UpdateHippotherapyProgramCommand Command(long id, UpdateHippotherapyProgramDto dto) => new(dto, id);

    private static UpdateHippotherapyProgramDto Dto(
        string name = "Name",
        string? description = "Description",
        Status status = Status.Published,
        long? backgroundImageId = 1,
        long? previewImageId = 2,
        List<long>? categoryIds = null,
        List<CreateHippotherapyProgramSectionDto>? sections = null)
    {
        return new UpdateHippotherapyProgramDto
        {
            Name = name,
            Description = description,
            Status = status,
            BackgroundImageId = backgroundImageId,
            PreviewImageId = previewImageId,
            CategoryIds = categoryIds ?? [1, 2],
            Sections = sections ?? []
        };
    }

    private static HippotherapyProgram Program(
        string? slug = "old",
        ICollection<HippotherapyProgramCategory>? categories = null,
        ICollection<HippotherapyProgramSection>? sections = null)
    {
        return new HippotherapyProgram
        {
            Id = 1,
            Name = "Old",
            Description = "OldDesc",
            Status = Status.Published,
            BackgroundImageId = 1,
            PreviewImageId = 2,
            Slug = slug,
            Categories = categories ?? [],
            Sections = sections ?? []
        };
    }

    private static CreateHippotherapyProgramSectionDto CreateSection(int order, params CreateProgramSectionContentDto[] contents)
    {
        return new CreateHippotherapyProgramSectionDto
        {
            Template = default,
            Order = order,
            Contents = [.. contents]
        };
    }

    private static CreateHippotherapyProgramSectionDto CreateSection(int order, CreateProgramSectionContentDto content, long id)
    {
        return new CreateHippotherapyProgramSectionDto
        {
            Id = id,
            Template = default,
            Order = order,
            Contents = [content]
        };
    }

    private static CreateProgramSectionContentDto CreateImageContent(int order, long imageId, long? id = null)
    {
        return new CreateProgramSectionContentDto
        {
            Id = id,
            ContentType = ContentType.Image,
            Order = order,
            ImageId = imageId
        };
    }

    private static CreateProgramSectionContentDto CreateTitleContent(int order, string title, long? id = null)
    {
        return new CreateProgramSectionContentDto
        {
            Id = id,
            ContentType = ContentType.Title,
            Order = order,
            Title = title
        };
    }

    private static CreateProgramSectionContentDto CreateDescriptionContent(int order, string description, long? id = null)
    {
        return new CreateProgramSectionContentDto
        {
            Id = id,
            ContentType = ContentType.Description,
            Order = order,
            Description = description
        };
    }

    private static CreateProgramSectionContentDto CreateAuthorContent(int order, string author, long? id = null)
    {
        return new CreateProgramSectionContentDto
        {
            Id = id,
            ContentType = ContentType.Author,
            Order = order,
            Author = author
        };
    }

    private static CreateProgramSectionContentDto CreateFaqQuestionContent(
        int order, long faqQuestionId, string questionText, string answerText, long? id = null)
    {
        return new CreateProgramSectionContentDto
        {
            Id = id,
            ContentType = ContentType.FaqQuestion,
            Order = order,
            FaqQuestion = new CreateFaqSectionQuestionDto { Id = faqQuestionId, QuestionText = questionText, AnswerText = answerText }
        };
    }

    private static HippotherapyProgramLocalization ProgramLocalization(long languageId, TranslationStatus status)
    {
        return new HippotherapyProgramLocalization
        {
            EntityId = 1,
            LanguageId = languageId,
            Name = "Program",
            TranslationStatus = status,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    private static ProgramSectionContentLocalization ContentLocalization(long languageId, TranslationStatus status)
    {
        return new ProgramSectionContentLocalization
        {
            EntityId = 1,
            LanguageId = languageId,
            TranslationStatus = status,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }
}
