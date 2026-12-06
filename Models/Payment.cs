using System.ComponentModel.DataAnnotations;

namespace ClinicFlow.Models;

public class Payment
{
    public int Id { get; set; }

    public int InvoiceId { get; set; }

    public Invoice Invoice { get; set; } = null!;

    [Required]
    [StringLength(32)]
    public string PaymentReference { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "99999999.99")]
    public decimal Amount { get; set; }

    public DateOnly ReceivedOn { get; set; }
}