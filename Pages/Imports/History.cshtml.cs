using ClinicFlow.Data;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ClinicFlow.Pages.Imports;

public class HistoryModel(ClinicFlowDbContext db) : PageModel
{
    public sealed record Batch(Guid Id, DateTimeOffset ImportedAt, string Staff, int InvoiceCount);

    public List<Batch> Batches { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Batches = await (
            from encounter in db.ImportedEncounters
            join user in db.Users on encounter.ImportedByUserId equals user.Id
            group encounter by new { encounter.BatchId, encounter.ImportedByUserId, user.UserName } into batch
            orderby batch.Max(row => row.ImportedAt) descending, batch.Key.BatchId
            select new Batch(batch.Key.BatchId, batch.Max(row => row.ImportedAt),
                batch.Key.UserName ?? batch.Key.ImportedByUserId, batch.Count())
        ).Take(50).ToListAsync(cancellationToken);
    }
}
