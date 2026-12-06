using ClinicFlow.Data;
using ClinicFlow.Imports;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ClinicFlow.Pages.Imports;

[RequestSizeLimit(128 * 1024)]
public class IndexModel(ClinicFlowDbContext db) : PageModel
{
    [BindProperty]
    public IFormFile? Upload { get; set; }

    public sealed record PreviewRow(EncounterRow Encounter, string Service, decimal UnitPrice)
    {
        public decimal Amount => UnitPrice * Encounter.Quantity;
    }

    public List<PreviewRow> Rows { get; } = new();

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

        var codes = encounters.Select(e => e.ServiceCode).Distinct().ToArray();
        var services = await db.ServiceCatalogItems.AsNoTracking()
            .Where(s => s.IsActive && codes.Contains(s.Code))
            .Select(s => new { s.Code, s.Name, s.UnitPrice })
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
            Rows.Add(new PreviewRow(encounter, service.Name, service.UnitPrice));
        }
    }
}
