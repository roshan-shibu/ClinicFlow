using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ClinicFlow.Models;

public class InvoiceLine
{
    public int Id { get; set; }

    public int InvoiceId { get; set; }

    public Invoice Invoice { get; set; } = null!;

    public int ServiceCatalogItemId { get; set; }

    public ServiceCatalogItem ServiceCatalogItem { get; set; } = null!;

    [Required]
    [StringLength(32)]
    public string ServiceCodeAtSale { get; set; } = string.Empty;

    [Required]
    [StringLength(120)]
    public string ServiceNameAtSale { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "99999999.99")]
    public decimal UnitPriceAtSale { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; } = 1;

    [NotMapped]
    public decimal LineTotal => UnitPriceAtSale * Quantity;
}