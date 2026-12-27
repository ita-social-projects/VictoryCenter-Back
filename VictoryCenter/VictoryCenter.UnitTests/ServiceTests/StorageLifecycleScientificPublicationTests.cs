using Microsoft.EntityFrameworkCore;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Enums;

namespace VictoryCenter.UnitTests.ServiceTests;

public partial class StorageLifecycleTests
{
    [Fact]
    public async Task ScientificPublication_SavingWithReservedPdf_CompletesTheUploadReservation()
    {
        await using var context = CreateContext();
        var reservation = Operation("reserved.pdf", StorageOperationKind.UploadCleanup);
        reservation.FileKind = StorageFileKind.Pdf;
        context.StorageOperations.Add(reservation);
        await context.SaveChangesAsync();

        context.ScientificPublications.Add(NewPublication(pdf: "reserved.pdf"));
        await context.SaveChangesAsync();

        var saved = await context.StorageOperations.SingleAsync();
        Assert.Equal(StorageOperationStatus.Completed, saved.Status);
    }

    [Fact]
    public async Task ScientificPublication_ReplacingPdf_QueuesCleanupOfThePreviousFile()
    {
        await using var context = CreateContext();
        var publication = NewPublication(pdf: "old.pdf");
        context.ScientificPublications.Add(publication);
        await context.SaveChangesAsync();

        publication.PdfBlobName = "new.pdf";
        await context.SaveChangesAsync();

        var operation = Assert.Single(await context.StorageOperations.ToListAsync());
        Assert.Equal(StorageFileKind.Pdf, operation.FileKind);
        Assert.Equal(StorageOperationKind.Delete, operation.Kind);
        Assert.Equal("old.pdf", operation.FileName);
    }

    [Fact]
    public async Task ScientificPublication_RemovingPdf_QueuesCleanupOfThePreviousFile()
    {
        await using var context = CreateContext();
        var publication = NewPublication(pdf: "removed.pdf", url: "https://example.com");
        context.ScientificPublications.Add(publication);
        await context.SaveChangesAsync();

        publication.PdfBlobName = null;
        await context.SaveChangesAsync();

        Assert.Equal("removed.pdf", Assert.Single(await context.StorageOperations.ToListAsync()).FileName);
    }

    [Fact]
    public async Task ScientificPublication_DeletingPublication_QueuesCleanupOfItsPdf()
    {
        await using var context = CreateContext();
        var publication = NewPublication(pdf: "deleted.pdf");
        context.ScientificPublications.Add(publication);
        await context.SaveChangesAsync();

        context.ScientificPublications.Remove(publication);
        await context.SaveChangesAsync();

        var operation = Assert.Single(await context.StorageOperations.ToListAsync());
        Assert.Equal("deleted.pdf", operation.FileName);
        Assert.Equal(StorageFileKind.Pdf, operation.FileKind);
    }

    [Fact]
    public async Task ScientificPublication_ChangesWithoutPdfChange_QueueNothing()
    {
        await using var context = CreateContext();
        var withUrlOnly = NewPublication(url: "https://example.com");
        var withPdf = NewPublication(pdf: "stable.pdf");
        context.ScientificPublications.AddRange(withUrlOnly, withPdf);
        await context.SaveChangesAsync();

        withUrlOnly.Title = "Changed";
        withPdf.Title = "Changed";
        await context.SaveChangesAsync();
        context.ScientificPublications.Remove(withUrlOnly);
        await context.SaveChangesAsync();

        Assert.Empty(await context.StorageOperations.ToListAsync());
    }

    [Fact]
    public async Task Processor_DoesNotDeletePdfReferencedByScientificPublication()
    {
        await using var context = CreateContext();
        context.ScientificPublications.Add(NewPublication(pdf: "live.pdf"));
        var operation = Operation("live.pdf");
        operation.FileKind = StorageFileKind.Pdf;
        context.StorageOperations.Add(operation);
        await context.SaveChangesAsync();
        var path = Files().GetPath(StorageFileKind.Pdf, "live.pdf");
        await File.WriteAllTextAsync(path, "keep pdf");

        await Processor(context).ProcessBatchAsync(CancellationToken.None);

        Assert.Equal("keep pdf", await File.ReadAllTextAsync(path));
        Assert.Equal("FileStillReferenced", (await context.StorageOperations.SingleAsync()).LastErrorCode);
    }

    [Fact]
    public async Task Processor_DeletesPdfOnceNoPublicationReferencesIt()
    {
        await using var context = CreateContext();
        var operation = Operation("gone.pdf");
        operation.FileKind = StorageFileKind.Pdf;
        context.StorageOperations.Add(operation);
        await context.SaveChangesAsync();
        var path = Files().GetPath(StorageFileKind.Pdf, "gone.pdf");
        await File.WriteAllTextAsync(path, "obsolete");

        await Processor(context).ProcessBatchAsync(CancellationToken.None);

        Assert.False(File.Exists(path));
    }

    [Fact]
    public async Task Reconciliation_ReportsPdfMissingForScientificPublication()
    {
        await using var context = CreateContext();
        context.ScientificPublications.Add(NewPublication(pdf: "missing-publication.pdf"));
        await context.SaveChangesAsync();

        Assert.Equal(1, await Reconciliation(context).ScanAsync(CancellationToken.None));

        var finding = await context.StorageReconciliationFindings.SingleAsync();
        Assert.Equal(StorageFindingKind.Missing, finding.Kind);
        Assert.Equal("missing-publication.pdf", finding.FileName);
    }

    [Fact]
    public async Task Reconciliation_DoesNotTreatPublicationPdfAsOrphan()
    {
        await using var context = CreateContext();
        context.ScientificPublications.Add(NewPublication(pdf: "stored.pdf"));
        await context.SaveChangesAsync();
        await File.WriteAllTextAsync(Files().GetPath(StorageFileKind.Pdf, "stored.pdf"), "content");

        Assert.Equal(0, await Reconciliation(context).ScanAsync(CancellationToken.None));

        Assert.Empty(await context.StorageReconciliationFindings.ToListAsync());
    }

    [Fact]
    public async Task Reconciliation_ReportsMissingFilesOfReportsAndPublicationsWithTheSameId()
    {
        await using var context = CreateContext();
        context.PdfReports.Add(new PdfReport { Id = 1, Name = "Report", BlobName = "missing-report.pdf" });
        context.ScientificPublications.Add(NewPublication(pdf: "missing-publication.pdf"));
        await context.SaveChangesAsync();
        Assert.Equal(1, await context.ScientificPublications.Select(p => p.Id).SingleAsync());

        Assert.Equal(2, await Reconciliation(context).ScanAsync(CancellationToken.None));

        var names = (await context.StorageReconciliationFindings.ToListAsync()).Select(f => f.FileName);
        Assert.Contains("missing-report.pdf", names);
        Assert.Contains("missing-publication.pdf", names);
    }

    private ScientificPublication NewPublication(string? pdf = null, string? url = null) => new()
    {
        Title = "Title",
        Description = "Description",
        PdfBlobName = pdf,
        PdfFileName = pdf,
        PdfFileSizeBytes = pdf is null ? null : 10,
        ExternalUrl = url,
        Priority = 1,
        Status = Status.Draft,
        CreatedAt = _now,
        UpdatedAt = _now
    };
}
