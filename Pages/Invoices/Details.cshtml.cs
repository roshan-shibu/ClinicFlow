using System.ComponentModel.DataAnnotations;
using ClinicFlow.Data;
using ClinicFlow.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ClinicFlow.Pages.Invoices;

public class DetailsModel : PageModel
{
    private readonly ClinicFlowDbContext _dbContext;
    private readonly ILogger<DetailsModel> _logger;

    public Invoice? Invoice { get; private set; }

    [BindProperty]
    [Required]
    [StringLength(32)]
    public string PaymentReference { get; set; } = string.Empty;

    [BindProperty]
    [Range(typeof(decimal), "0.01", "99999999.99")]
    public decimal Amount { get; set; }

    [BindProperty]
    public DateOnly ReceivedOn { get; set; } =
        DateOnly.FromDateTime(DateTime.Today);

    public DetailsModel(ClinicFlowDbContext dbContext, ILogger<DetailsModel> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        Invoice = await GetInvoiceQuery()
            .AsNoTracking()
            .SingleOrDefaultAsync(invoice => invoice.Id == id);

        if (Invoice is null)
        {
            return NotFound();
        }

        return Page();
    }

    public async Task<IActionResult> OnPostRecordPaymentAsync(int id)
    {
        Invoice = await GetInvoiceQuery()
            .SingleOrDefaultAsync(invoice => invoice.Id == id);

        if (Invoice is null)
        {
            return NotFound();
        }

        PaymentReference = PaymentReference?.Trim().ToUpperInvariant()
            ?? string.Empty;

        if (await _dbContext.Payments.AnyAsync(
                payment => payment.PaymentReference == PaymentReference))
        {
            ModelState.AddModelError(
                nameof(PaymentReference),
                "That payment reference is already in use.");
        }

        if (Amount > 0 && Amount > Invoice.BalanceDue)
        {
            ModelState.AddModelError(
                nameof(Amount),
                $"Payment cannot exceed the balance due of {Invoice.BalanceDue:C}.");
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var payment = new Payment
        {
            InvoiceId = Invoice.Id,
            PaymentReference = PaymentReference,
            Amount = Amount,
            ReceivedOn = ReceivedOn
        };

        _dbContext.Payments.Add(payment);
        await _dbContext.SaveChangesAsync();
        _logger.LogInformation("Recorded fictional payment {PaymentId} for invoice {InvoiceId}.", payment.Id, Invoice.Id);

        return RedirectToPage("./Details", new { id = Invoice.Id });
    }

    private IQueryable<Invoice> GetInvoiceQuery()
    {
        return _dbContext.Invoices
            .AsSplitQuery()
            .Include(invoice => invoice.Lines)
            .Include(invoice => invoice.Payments);
    }
}
