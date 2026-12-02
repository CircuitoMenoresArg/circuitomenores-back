using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Configurations;

public sealed class PartidoConfiguration : IEntityTypeConfiguration<Partido>
{
    public void Configure(EntityTypeBuilder<Partido> builder)
    {
        builder.ToTable("partidos", t =>
            t.HasCheckConstraint(
                "CK_partidos_slot_siguiente",
                "\"SlotSiguiente\" IS NULL OR \"SlotSiguiente\" IN (1, 2)"));

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.Property(p => p.EtapaCategoriaId).IsRequired();
        builder.Property(p => p.InstanciaLlave).HasConversion<string>().HasMaxLength(30);
        builder.Property(p => p.EtiquetaOrigen1).HasMaxLength(60);
        builder.Property(p => p.EtiquetaOrigen2).HasMaxLength(60);
        builder.Property(p => p.Estado).IsRequired().HasConversion<string>().HasMaxLength(30);
        builder.Property(p => p.Observacion).HasMaxLength(500);
        builder.Property(p => p.ConcurrencyToken).IsRequired().IsConcurrencyToken();

        builder.HasOne(p => p.EtapaCategoria)
            .WithMany(ec => ec.Partidos)
            .HasForeignKey(p => p.EtapaCategoriaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Zona)
            .WithMany(z => z.Partidos)
            .HasForeignKey(p => p.ZonaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.PartidoSiguiente)
            .WithMany()
            .HasForeignKey(p => p.PartidoSiguienteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Pareja1)
            .WithMany()
            .HasForeignKey(p => p.Pareja1Id)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Pareja2)
            .WithMany()
            .HasForeignKey(p => p.Pareja2Id)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.ParejaGanadora)
            .WithMany()
            .HasForeignKey(p => p.ParejaGanadoraId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.EtapaSedeJornada)
            .WithMany(j => j.Partidos)
            .HasForeignKey(p => p.EtapaSedeJornadaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
