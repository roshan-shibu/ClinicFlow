using System.ComponentModel.DataAnnotations;

namespace ClinicFlow.Models;

public class ServiceCatalogItem
{
    public int Id { get; set; }

    [Required]
    [StringLength(32)]
    public string Code { get; set; } = string.Empty;

    [Required]
    [StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "99999999.99")]
    public decimal UnitPrice { get; set; }

    public bool IsActive { get; set; } = true;
}