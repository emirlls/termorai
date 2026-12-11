using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.Dtos.Holidays;
using Termorai.Dtos.Obligations;
using Termorai.Enums;
using Termorai.Extraction;
using Termorai.LiveUpdates;
using Termorai.Security;
using Termorai.Services.Holidays;
using Termorai.Services.Obligations;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace Termorai.Obligations;

/// <summary>Relative dates, business days, several assignees and evidence files.</summary>
public class ObligationScheduleTests : TermoraiApplicationTestBase
{
    private IObligationAppService ObligationAppService => GetRequiredService<IObligationAppService>();
    private IHolidayAppService HolidayAppService => GetRequiredService<IHolidayAppService>();

    /// <summary>A contract ending on a fixed Wednesday, far enough ahead that nothing is overdue.</summary>
    private static readonly DateOnly EndDate = new(2099, 6, 30);

    private async Task<Guid> ContractAsync()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.ContractManager);
        await JoinAsync(WorkspaceA, TestUsers.Mehmet, WorkspaceRole.Reviewer);
        ExtractionProvider.Values[ContractFieldCatalog.Keys.EndDate] = (EndDate.ToString("yyyy-MM-dd"), 1);
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);
        var collection = await CreateCollectionAsync();
        await CollectionAppService.SetMembersAsync(collection.Id, new Dtos.Collections.CollectionMembersUpdateDto([TestUsers.Mehmet.Id]));
        var uploaded = await UploadAsync(collection.Id);
        await ProcessAllAsync();
        return uploaded.Document.Id;
    }

    private static ObligationCreateDto Relative(Guid documentId, int offset, ObligationOffsetUnit unit, BusinessDayRule rule = BusinessDayRule.None) =>
        new(documentId, "Teslim tutanağını gönder", null, null, ObligationAnchor.EndDate, offset, unit, rule, ObligationRecurrence.None, 7,
            [TestUsers.Ayse.Id, TestUsers.Mehmet.Id]);

    [Fact]
    public async Task A_relative_obligation_is_counted_from_the_contract_and_follows_a_corrected_end_date_once_accepted()
    {
        var documentId = await ContractAsync();
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);

        var created = await ObligationAppService.CreateAsync(Relative(documentId, -10, ObligationOffsetUnit.BusinessDays));
        created.DueDate.ShouldBe(new DateOnly(2099, 6, 16));
        created.AssigneeUserIds.ShouldBe([TestUsers.Ayse.Id, TestUsers.Mehmet.Id], ignoreOrder: true);

        var field = (await ExtractionAppService.GetAsync(documentId, null)).Fields.Single(f => f.FieldKey == ContractFieldCatalog.Keys.EndDate);
        await ExtractionAppService.ReviewFieldAsync(field.Id, new Dtos.Extraction.FieldReviewDto(FieldReviewAction.Correct, "2099-07-31", "Ek protokol"));

        var waiting = (await ObligationAppService.GetByDocumentAsync(documentId)).Single(o => o.Id == created.Id);
        waiting.DueDate.ShouldBe(new DateOnly(2099, 6, 16));
        waiting.PendingChange!.ScheduledDate.ShouldBe(new DateOnly(2099, 7, 17));

        var moved = (await ObligationAppService.AcceptChangeAsync(created.Id)).Obligation!;
        moved.DueDate.ShouldBe(new DateOnly(2099, 7, 17));
        moved.Anchor.ShouldBe(ObligationAnchor.EndDate);
        moved.OffsetValue.ShouldBe(-10);
    }

    [Fact]
    public async Task A_relative_obligation_needs_the_contract_date()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.ContractManager);
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);
        ExtractionProvider.Values[ContractFieldCatalog.Keys.StartDate] = ("imza tarihinde", 1);
        var uploaded = await UploadAsync((await CreateCollectionAsync()).Id);
        await ProcessAllAsync();

        var input = new ObligationCreateDto(uploaded.Document.Id, "Kabul tutanağı", null, null, ObligationAnchor.StartDate, 5,
            ObligationOffsetUnit.Days, BusinessDayRule.None, ObligationRecurrence.None, 7, null);
        (await Should.ThrowAsync<BusinessException>(ObligationAppService.CreateAsync(input))).Code.ShouldBe(ExceptionCodes.Obligation.AnchorMissing);
    }

    [Fact]
    public async Task Holidays_move_obligations_kept_to_business_days()
    {
        var documentId = await ContractAsync();
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);

        // 2099-10-29 is a Thursday; the day before is a plain Wednesday.
        var fixedDate = new DateOnly(2099, 10, 29);
        var created = await ObligationAppService.CreateAsync(new ObligationCreateDto(documentId, "Ödeme", null, fixedDate, ObligationAnchor.FixedDate, 0,
            ObligationOffsetUnit.Days, BusinessDayRule.PreviousBusinessDay, ObligationRecurrence.None, 7, null));
        created.DueDate.ShouldBe(fixedDate);

        var added = await HolidayAppService.AddNationalAsync(2099);
        added.Select(h => h.Date).ShouldContain(fixedDate);
        (await HolidayAppService.AddNationalAsync(2099)).ShouldBeEmpty();
        (await Should.ThrowAsync<BusinessException>(HolidayAppService.CreateAsync(new HolidayCreateDto(fixedDate, "Tekrar"))))
            .Code.ShouldBe(ExceptionCodes.Holiday.DateTaken);

        var moved = (await ObligationAppService.GetByDocumentAsync(documentId)).Single(o => o.Id == created.Id);
        moved.DueDate.ShouldBe(new DateOnly(2099, 10, 28));
        moved.ScheduledDate.ShouldBe(fixedDate);

        await HolidayAppService.DeleteAsync(added.Single(h => h.Date == fixedDate).Id);
        (await ObligationAppService.GetByDocumentAsync(documentId)).Single(o => o.Id == created.Id).DueDate.ShouldBe(fixedDate);
    }

    [Fact]
    public async Task Every_assignee_is_reminded()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.ContractManager);
        await JoinAsync(WorkspaceA, TestUsers.Mehmet, WorkspaceRole.Reviewer);
        using var tenant = InWorkspace(WorkspaceA);
        using var user = LoginAs(TestUsers.Ayse);
        var uploaded = await UploadAsync((await CreateCollectionAsync()).Id);
        await ProcessAllAsync();
        var today = DateOnly.FromDateTime(Clock.Now);
        await ObligationAppService.CreateAsync(new ObligationCreateDto(uploaded.Document.Id, "Sigorta poliçesini yenile", null, today.AddDays(2),
            ObligationAnchor.FixedDate, 0, ObligationOffsetUnit.Days, BusinessDayRule.None, ObligationRecurrence.None, 7,
            [TestUsers.Ayse.Id, TestUsers.Mehmet.Id]));

        var events = GetRequiredService<WorkFinishedRecorder>();
        var sent = await WithUnitOfWorkAsync(() => GetRequiredService<ObligationReminder>().SendDueAsync());

        // The derived deadlines of the sample contract go to its owner; the manual one to both assignees.
        sent.ShouldBeGreaterThanOrEqualTo(2);
        events.Events.Count(e => e.Kind == LiveEventKind.ObligationDue && e.UserId == TestUsers.Mehmet.Id).ShouldBe(1);
        events.Events.ShouldContain(e => e.Kind == LiveEventKind.ObligationDue && e.UserId == TestUsers.Ayse.Id);
    }

    [Fact]
    public async Task Evidence_is_checked_kept_and_removed_by_its_uploader()
    {
        var documentId = await ContractAsync();
        using var tenant = InWorkspace(WorkspaceA);

        Guid obligationId;
        using (LoginAs(TestUsers.Ayse))
        {
            obligationId = (await ObligationAppService.CreateAsync(Relative(documentId, -1, ObligationOffsetUnit.Months))).Id;
        }

        using (LoginAs(TestUsers.Mehmet))
        {
            var evidence = await ObligationAppService.AddEvidenceAsync(obligationId, new ObligationEvidenceUploadDto
            {
                File = File("bildirim.pdf", ContractDocumentConstants.PdfContentType, TestDocuments.Pdf)
            });
            evidence.FileName.ShouldBe("bildirim.pdf");
            evidence.UploadedByUserId.ShouldBe(TestUsers.Mehmet.Id);

            (await Should.ThrowAsync<BusinessException>(ObligationAppService.AddEvidenceAsync(obligationId, new ObligationEvidenceUploadDto
            {
                File = File("makbuz.pdf", ContractDocumentConstants.PdfContentType, Encoding.UTF8.GetBytes("MZ not a pdf"))
            }))).Code.ShouldBe(ExceptionCodes.Obligation.EvidenceUnsupported);

            var file = await ObligationAppService.GetEvidenceFileAsync(obligationId, evidence.Id);
            using var reader = new MemoryStream();
            await file.GetStream().CopyToAsync(reader);
            reader.ToArray().ShouldBe(TestDocuments.Pdf);

            (await ObligationAppService.GetByDocumentAsync(documentId)).Single(o => o.Id == obligationId).Evidence.Select(e => e.Id)
                .ShouldBe([evidence.Id]);
            await ObligationAppService.DeleteEvidenceAsync(obligationId, evidence.Id);
            (await ObligationAppService.GetByDocumentAsync(documentId)).Single(o => o.Id == obligationId).Evidence.ShouldBeEmpty();
        }

        using (LoginAs(TestUsers.Ayse))
        {
            await ObligationAppService.AddEvidenceAsync(obligationId, new ObligationEvidenceUploadDto
            {
                File = File("rapor.pdf", ContractDocumentConstants.PdfContentType, TestDocuments.Pdf)
            });
            await ObligationAppService.DeleteAsync(obligationId);
        }
    }
}
