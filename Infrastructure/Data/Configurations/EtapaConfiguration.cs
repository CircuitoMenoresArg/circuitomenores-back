using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Configurations;

public sealed class EtapaConfiguration : IEntityTypeConfiguration<Etapa>
{
    public void Configure(EntityTypeBuilder<Etapa> builder)
    {
        builder.ToTable("etapas", t =>
            t.HasCheckConstraint(
                "CK_etapas_precios_no_negativos",
                "\"PrecioEscuelita\" >= 0 AND \"PrecioCompetencia\" >= 0"));

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.Nombre).IsRequired().HasMaxLength(120);
        builder.Property(e => e.Anio).IsRequired();
        builder.Property(e => e.NumeroEtapa).IsRequired();
        builder.HasIndex(e => new { e.Anio, e.NumeroEtapa }).IsUnique();

        builder.Property(e => e.OrganizadorId).IsRequired();
        builder.Property(e => e.PrecioEscuelita).IsRequired().HasPrecision(12, 2);
        builder.Property(e => e.PrecioCompetencia).IsRequired().HasPrecision(12, 2);
        builder.Property(e => e.Estado).IsRequired().HasConversion<string>().HasMaxLength(30);
        builder.Property(e => e.Publicada).IsRequired();
        builder.Property(e => e.CreatedAtUtc).IsRequired();

        builder.HasOne(e => e.Organizador)
            .WithMany(u => u.EtapasOrganizadas)
            .HasForeignKey(e => e.OrganizadorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
