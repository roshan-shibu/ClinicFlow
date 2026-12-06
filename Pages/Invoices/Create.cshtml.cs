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

    public List<ServiceCatalogItem> ActiveServices { get; private set; } = new();

    [BindProperty]
    [Required]
    [StringLength(32)]
    public string InvoiceNumber { get; set; } = string.Empty;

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

    public CreateModel(ClinicFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task OnGetAsync()
    {
        await LoadActiveServicesAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await LoadActiveServicesAsync();

        InvoiceNumber = InvoiceNumber.Trim().ToUpperInvariant();
        ClientReference = ClientReference.Trim();

        if (await _dbContext.Invoices.AnyAsync(
                invoice => invoice.InvoiceNumber == InvoiceNumber))
        {
            ModelState.AddModelError(
                nameof(InvoiceNumber),
                "That invoice number is already in use.");
        }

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
            InvoiceNumber = InvoiceNumber,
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

        _dbContext.Invoices.Add(invoice);
        await _dbContext.SaveChangesAsync();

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