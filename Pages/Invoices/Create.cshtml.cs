using System.ComponentModel.DataAnnotations;
using ClinicFlow.Data;
using ClinicFlow.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ClinicFlow.Pages.Invoices;

public class CreateModel : PageModel
{
    private readonly ClinicFlowDbContext _dbContext;
    private readonly ILogger<CreateModel> _logger;

    public List<ServiceCatalogItem> ActiveServices { get; private set; } = new();

    [BindProperty]
    [Required]
    [StringLength(32)]
    public string ClientReference { get; set; } = string.Empty;

    [BindProperty]
    public DateOnly IssuedOn { get; set; } =
        DateOnly.FromDateTime(DateTime.Today);

    [BindProperty]
    [Range(1, int.MaxValue)]
    public int ServiceCatalogItemId { get; set; }

    [BindProperty]
    [Range(1, 10000)]
    public int Quantity { get; set; } = 1;

    public CreateModel(ClinicFlowDbContext dbContext, ILogger<CreateModel> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task OnGetAsync()
    {
        await LoadActiveServicesAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await LoadActiveServicesAsync();

        ClientReference = ClientReference.Trim();

        var service = await _dbContext.ServiceCatalogItems
            .SingleOrDefaultAsync(item =>
                item.Id == ServiceCatalogItemId && item.IsActive);

        if (service is null)
        {
            ModelState.AddModelError(
                nameof(ServiceCatalogItemId),
                "Select an active service from the list.");
        }

        if (!ModelState.IsValid || service is null)
        {
            return Page();
        }

        var invoice = new Invoice
        {
            // Assign a temporary unique value until the database generates the invoice ID.
            InvoiceNumber = Guid.NewGuid().ToString("N"),
            ClientReference = ClientReference,
            IssuedOn = IssuedOn,
            Lines =
            {
                new InvoiceLine
                {
                    ServiceCatalogItemId = service.Id,
                    ServiceCodeAtSale = service.Code,
                    ServiceNameAtSale = service.Name,
                    UnitPriceAtSale = service.UnitPrice,
                    Quantity = Quantity
                }
            }
        };

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();
        _dbContext.Invoices.Add(invoice);
        await _dbContext.SaveChangesAsync();
        invoice.InvoiceNumber = $"INV-{invoice.IssuedOn:yyyyMMdd}-{invoice.Id:D6}";
        await _dbContext.SaveChangesAsync();
        await transaction.CommitAsync();
        _logger.LogInformation("Created invoice {InvoiceNumber} with database ID {InvoiceId}.", invoice.InvoiceNumber, invoice.Id);

        return RedirectToPage("./Index");
    }

    private async Task LoadActiveServicesAsync()
    {
        ActiveServices = await _dbContext.ServiceCatalogItems
            .AsNoTracking()
            .Where(item => item.IsActive)
            .OrderBy(item => item.Code)
            .ToListAsync();
    }
}
