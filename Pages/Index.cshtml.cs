using ClinicFlow.Data;
using ClinicFlow.Models;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ClinicFlow.Pages;

public class IndexModel : PageModel
{
    private readonly ClinicFlowDbContext _dbContext;

    public decimal OutstandingBalance { get; private set; }

    public decimal PaidThisMonth { get; private set; }

    public int OpenInvoiceCount { get; private set; }

    public int ActiveServiceCount { get; private set; }

    public List<Invoice> RecentInvoices { get; private set; } = new();

    public IndexModel(ClinicFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task OnGetAsync()
    {
        var invoiceBalances = await _dbContext.Invoices
            .AsNoTracking()
            .Select(invoice => new
            {
                Total = invoice.Lines
                    .Select(line => (decimal?)(line.UnitPriceAtSale * line.Quantity))
                    .Sum() ?? 0m,

                Paid = invoice.Payments
                    .Select(payment => (decimal?)payment.Amount)
                    .Sum() ?? 0m
            })
            .ToListAsync();

        OutstandingBalance = invoiceBalances.Sum(balance =>
            Math.Max(0m, balance.Total - balance.Paid));

        OpenInvoiceCount = invoiceBalances.Count(balance =>
            balance.Total > balance.Paid);

        var today = DateOnly.FromDateTime(DateTime.Today);
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var nextMonthStart = monthStart.AddMonths(1);

        var paidThisMonth = await _dbContext.Payments
            .Where(payment =>
                payment.ReceivedOn >= monthStart &&
                payment.ReceivedOn < nextMonthStart)
            .Select(payment => (decimal?)payment.Amount)
            .SumAsync();

        PaidThisMonth = paidThisMonth ?? 0m;

        ActiveServiceCount = await _dbContext.ServiceCatalogItems
            .CountAsync(item => item.IsActive);

        RecentInvoices = await _dbContext.Invoices
            .AsNoTracking()
            .AsSplitQuery()
            .Include(invoice => invoice.Lines)
            .Include(invoice => invoice.Payments)
            .OrderByDescending(invoice => invoice.IssuedOn)
            .ThenByDescending(invoice => invoice.Id)
            .Take(5)
            .ToListAsync();
    }
}