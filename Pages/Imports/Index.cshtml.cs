using ClinicFlow.Data;
using ClinicFlow.Imports;
using ClinicFlow.Models;
using System.Data;
using System.Security.Claims;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ClinicFlow.Pages.Imports;

[RequestSizeLimit(128 * 1024)]
public class IndexModel(
    ClinicFlowDbContext db,
    IMemoryCache cache,
    ILogger<IndexModel> logger) : PageModel
{
    [BindProperty]
    public IFormFile? Upload { get; set; }

    public sealed record PreviewRow(EncounterRow Encounter, int ServiceId, string Service, decimal UnitPrice)
    {
        public decimal Amount => UnitPrice * Encounter.Quantity;
    }

    public List<PreviewRow> Rows { get; } = new();
    public string? PreviewId { get; private set; }
    [TempData] public string? Receipt { get; set; }

    private string CacheKey(string id) => $"emr:{User.FindFirstValue(ClaimTypes.NameIdentifier)}:{id}";

    private void RememberPreview()
    {
        PreviewId = Guid.NewGuid().ToString("N");
        cache.Set(CacheKey(PreviewId), Rows.ToArray(), TimeSpan.FromMinutes(10));
    }

    public async Task OnPostAsync(CancellationToken cancellationToken)
    {
        if (Upload is null || Upload.Length is 0 or > 65536 ||
            !string.Equals(Path.GetExtension(Upload.FileName), ".csv", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(Upload), "Choose a nonempty CSV file up to 64 KiB.");
            return;
        }

        IReadOnlyList<EncounterRow> encounters;
        try
        {
            using var reader = new StreamReader(Upload.OpenReadStream());
            encounters = EmrCsvReader.Read(reader);
        }
        catch (FormatException ex)
        {
            ModelState.AddModelError(nameof(Upload), ex.Message);
            return;
        }

        await LoadRowsAsync(encounters, cancellationToken);
        if (Rows.Count > 0)
            RememberPreview();
    }

    private async Task LoadRowsAsync(IReadOnlyList<EncounterRow> encounters, CancellationToken cancellationToken)
    {
        var codes = encounters.Select(e => e.ServiceCode).Distinct().ToArray();
        var services = await db.ServiceCatalogItems.AsNoTracking()
            .Where(s => s.IsActive && codes.Contains(s.Code))
            .Select(s => new { s.Id, s.Code, s.Name, s.UnitPrice })
            .ToDictionaryAsync(s => s.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);

        foreach (var encounter in encounters)
        {
            if (!services.TryGetValue(encounter.ServiceCode, out var service))
            {
                Rows.Clear();
                ModelState.AddModelError(nameof(Upload),
                    $"Encounter {encounter.EncounterReference}: service {encounter.ServiceCode} is unknown or inactive.");
                return;
            }
            Rows.Add(new PreviewRow(encounter, service.Id, service.Name, service.UnitPrice));
        }
    }

    public async Task<IActionResult> OnPostConfirmAsync(string previewId, CancellationToken cancellationToken)
    {
        if (!Guid.TryParseExact(previewId, "N", out _) ||
            !cache.TryGetValue<PreviewRow[]>(CacheKey(previewId), out var previous) || previous is null)
        {
            ModelState.AddModelError(nameof(Upload), "Choose the CSV again to start a fresh preview.");
            return Page();
        }

        var encounters = previous.Select(r => r.Encounter).ToArray();
        var references = encounters.Select(e => e.EncounterReference).ToArray();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellationToken);
        var duplicate = await db.ImportedEncounters.Where(e => references.Contains(e.EncounterReference))
            .Select(e => e.EncounterReference).FirstOrDefaultAsync(cancellationToken);
        if (duplicate is not null)
        {
            logger.LogWarning("Rejected an EMR import because an encounter was already imported.");
            ModelState.AddModelError(nameof(Upload), $"Encounter {duplicate} was already imported. No invoices were created.");
            return Page();
        }

        await LoadRowsAsync(encounters, cancellationToken);
        if (Rows.Count == 0)
            return Page();
        if (!Rows.SequenceEqual(previous))
        {
            RememberPreview();
            ModelState.AddModelError(nameof(Upload), "The catalog changed. Review the updated preview before confirming.");
            return Page();
        }

        var batch = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var importedInvoices = new List<Invoice>();
        foreach (var row in Rows)
        {
            var e = row.Encounter;
            var invoice = new Invoice
            {
                // Use a temporary unique value until the database assigns this invoice its ID.
                InvoiceNumber = Guid.NewGuid().ToString("N"),
                IssuedOn = e.ServiceDate,
                ClientReference = e.ClientReference,
                Lines = { new InvoiceLine
                {
                    ServiceCatalogItemId = row.ServiceId, ServiceCodeAtSale = e.ServiceCode,
                    ServiceNameAtSale = row.Service, UnitPriceAtSale = row.UnitPrice, Quantity = e.Quantity
                } }
            };
            importedInvoices.Add(invoice);
            db.ImportedEncounters.Add(new ImportedEncounter
            {
                EncounterReference = e.EncounterReference,
                BatchId = batch,
                ImportedAt = now,
                ImportedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!,
                Invoice = invoice
            });
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            foreach (var invoice in importedInvoices)
                invoice.InvoiceNumber = $"INV-{invoice.IssuedOn:yyyyMMdd}-{invoice.Id:D6}";
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 or 1205 })
        {
            logger.LogWarning(ex, "EMR import batch {BatchId} conflicted with another database update.", batch);
            Rows.Clear();
            ModelState.AddModelError(nameof(Upload), "The import conflicted with another update. No invoices from this attempt were saved. Preview the file again.");
            return Page();
        }

        cache.Remove(CacheKey(previewId));
        logger.LogInformation("Confirmed EMR import batch {BatchId} with {InvoiceCount} invoices.", batch, Rows.Count);
        Receipt = $"Created {Rows.Count} invoices. Batch {batch}.";
        return RedirectToPage();
    }
}
