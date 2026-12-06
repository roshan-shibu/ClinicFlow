namespace ClinicFlow.Models;

public class ImportedEncounter
{
    public string EncounterReference { get; set; } = string.Empty;
    public int InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;
    public Guid BatchId { get; set; }
    public DateTimeOffset ImportedAt { get; set; }
    public string ImportedByUserId { get; set; } = string.Empty;
}
