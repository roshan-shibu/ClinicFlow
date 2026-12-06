using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;

namespace ClinicFlow.Models;

public class Invoice
{
    public int Id { get; set; }

    [Required]
    [StringLength(32)]
    public string InvoiceNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(32)]
    public string ClientReference { get; set; } = string.Empty;

    public DateOnly IssuedOn { get; set; }

    public List<InvoiceLine> Lines { get; set; } = new();

    public List<Payment> Payments { get; set; } = new();

    [NotMapped]
    public decimal TotalAmount => Lines.Sum(line => line.LineTotal);

    [NotMapped]
    public decimal AmountPaid => Payments.Sum(payment => payment.Amount);

    [NotMapped]
    public decimal BalanceDue => TotalAmount - AmountPaid;
}