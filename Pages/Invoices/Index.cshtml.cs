using ClinicFlow.Data;
using ClinicFlow.Models;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ClinicFlow.Pages.Invoices;

public class IndexModel : PageModel
{
    private readonly ClinicFlowDbContext _dbContext;

    public List<Invoice> Invoices { get; private set; } = new();

    public IndexModel(ClinicFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task OnGetAsync()
    {
        Invoices = await _dbContext.Invoices
            .AsNoTracking()
            .AsSplitQuery()
            .Include(invoice => invoice.Lines)
            .Include(invoice => invoice.Payments)
            .OrderByDescending(invoice => invoice.IssuedOn)
            .ThenBy(invoice => invoice.InvoiceNumber)
            .ToListAsync();
    }
}