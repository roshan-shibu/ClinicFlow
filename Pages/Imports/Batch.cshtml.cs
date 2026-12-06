using ClinicFlow.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ClinicFlow.Pages.Imports;

public class BatchModel(ClinicFlowDbContext db) : PageModel
{
    public sealed record Entry(string Encounter, string Client, int InvoiceId, string InvoiceNumber);
    public Guid BatchId { get; private set; }
    public List<Entry> Entries { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        BatchId = id;
        Entries = await db.ImportedEncounters
            .Where(e => e.BatchId == id)
            .OrderBy(e => e.EncounterReference)
            .Select(e => new Entry(e.EncounterReference, e.Invoice.ClientReference,
                e.InvoiceId, e.Invoice.InvoiceNumber))
            .ToListAsync(cancellationToken);

        if (Entries.Count == 0)
            return NotFound();

        return Page();
    }
}
