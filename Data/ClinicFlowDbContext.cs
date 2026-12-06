using ClinicFlow.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ClinicFlow.Data;

public class ClinicFlowDbContext : IdentityDbContext<IdentityUser>
{
    public ClinicFlowDbContext(
        DbContextOptions<ClinicFlowDbContext> options)
        : base(options)
    {
    }

    public DbSet<ServiceCatalogItem> ServiceCatalogItems =>
        Set<ServiceCatalogItem>();

    public DbSet<Invoice> Invoices => Set<Invoice>();

    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();

    public DbSet<Payment> Payments => Set<Payment>();

    public DbSet<ImportedEncounter> ImportedEncounters => Set<ImportedEncounter>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ImportedEncounter>(entity =>
        {
            entity.HasKey(row => row.EncounterReference);
            entity.Property(row => row.EncounterReference).HasMaxLength(32);
            entity.HasIndex(row => row.BatchId);
            entity.HasOne(row => row.Invoice).WithOne()
                .HasForeignKey<ImportedEncounter>(row => row.InvoiceId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<IdentityUser>().WithMany()
                .HasForeignKey(row => row.ImportedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ServiceCatalogItem>(entity =>
        {
            entity.HasIndex(item => item.Code).IsUnique();
            entity.Property(item => item.Code).HasMaxLength(32);
            entity.Property(item => item.Name).HasMaxLength(120);
            entity.Property(item => item.Description).HasMaxLength(500);
            entity.Property(item => item.UnitPrice).HasPrecision(10, 2);
        });

        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.HasIndex(invoice => invoice.InvoiceNumber).IsUnique();
        });

        modelBuilder.Entity<InvoiceLine>(entity =>
        {
            entity.Property(line => line.UnitPriceAtSale)
                .HasPrecision(10, 2);

            entity.HasOne(line => line.Invoice)
                .WithMany(invoice => invoice.Lines)
                .HasForeignKey(line => line.InvoiceId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(line => line.ServiceCatalogItem)
                .WithMany()
                .HasForeignKey(line => line.ServiceCatalogItemId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasIndex(payment => payment.PaymentReference)
                .IsUnique();

            entity.Property(payment => payment.Amount)
                .HasPrecision(10, 2);

            entity.HasOne(payment => payment.Invoice)
                .WithMany(invoice => invoice.Payments)
                .HasForeignKey(payment => payment.InvoiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
