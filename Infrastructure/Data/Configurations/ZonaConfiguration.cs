using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Configurations;

public sealed class ZonaConfiguration : IEntityTypeConfiguration<Zona>
{
    public void Configure(EntityTypeBuilder<Zona> builder)
    {
        builder.ToTable("zonas");

        builder.HasKey(z => z.Id);
        builder.Property(z => z.Id).ValueGeneratedNever();

        builder.Property(z => z.EtapaCategoriaId).IsRequired();
        builder.Property(z => z.Nombre).IsRequired().HasMaxLength(40);
        builder.HasIndex(z => new { z.EtapaCategoriaId, z.Nombre }).IsUnique();

        builder.Property(z => z.Cerrada).IsRequired();
        builder.Property(z => z.DesempateManualAplicado).IsRequired();
        builder.Property(z => z.MotivoDesempateManual).HasMaxLength(300);
        builder.Property(z => z.ConcurrencyToken).IsRequired().IsConcurrencyToken();

        builder.HasOne(z => z.EtapaCategoria)
            .WithMany(ec => ec.Zonas)
            .HasForeignKey(z => z.EtapaCategoriaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
