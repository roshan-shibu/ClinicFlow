using System.Globalization;
using System.Text;
using ClinicFlow.Data;
using ClinicFlow.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ClinicFlow.Pages.Invoices;

public class IndexModel : PageModel
{
    private readonly ClinicFlowDbContext _dbContext;

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Status { get; set; }

    public List<Invoice> Invoices { get; private set; } = new();
    public bool HasFilters => !string.IsNullOrWhiteSpace(Search) || !string.IsNullOrWhiteSpace(Status);

    public IndexModel(ClinicFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadInvoicesAsync(cancellationToken);
    }

    public async Task<IActionResult> OnGetExportAsync(CancellationToken cancellationToken)
    {
        await LoadInvoicesAsync(cancellationToken);

        var csv = new StringBuilder();
        csv.AppendLine("Invoice,Client reference,Issued,Total,Paid,Balance,Status");
        foreach (var invoice in Invoices)
        {
            csv.AppendLine(string.Join(',', new[]
            {
                CsvField(invoice.InvoiceNumber),
                CsvField(invoice.ClientReference),
                CsvField(invoice.IssuedOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                CsvField(invoice.TotalAmount.ToString("0.00", CultureInfo.InvariantCulture)),
                CsvField(invoice.AmountPaid.ToString("0.00", CultureInfo.InvariantCulture)),
                CsvField(invoice.BalanceDue.ToString("0.00", CultureInfo.InvariantCulture)),
                CsvField(GetStatus(invoice))
            }));
        }

        var content = Encoding.UTF8.GetPreamble()
            .Concat(Encoding.UTF8.GetBytes(csv.ToString()))
            .ToArray();
        return File(content, "text/csv; charset=utf-8", $"clinicflow-invoices-{DateTime.Today:yyyyMMdd}.csv");
    }

    private async Task LoadInvoicesAsync(CancellationToken cancellationToken)
    {
        Invoices = await _dbContext.Invoices
            .AsNoTracking()
            .AsSplitQuery()
            .Include(invoice => invoice.Lines)
            .Include(invoice => invoice.Payments)
            .OrderByDescending(invoice => invoice.IssuedOn)
            .ThenBy(invoice => invoice.InvoiceNumber)
            .ToListAsync(cancellationToken);

        var search = Search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            Invoices = Invoices.Where(invoice =>
                    invoice.InvoiceNumber.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    invoice.ClientReference.Contains(search, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        if (!string.IsNullOrWhiteSpace(Status))
            Invoices = Invoices.Where(invoice => GetStatus(invoice) == Status).ToList();
    }

    private static string CsvField(string value)
    {
        if (value.Length > 0 && value[0] is '=' or '+' or '-' or '@' or '\t' or '\r')
            value = $"'{value}";
        return $"\"{value.Replace("\"", "\"\"")}\"";
    }

    public string GetStatus(Invoice invoice)
    {
        if (invoice.BalanceDue <= 0)
            return "Paid";
        return invoice.AmountPaid > 0 ? "Partially paid" : "Outstanding";
    }
}
