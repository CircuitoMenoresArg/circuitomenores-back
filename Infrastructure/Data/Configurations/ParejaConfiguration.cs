using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Configurations;

public sealed class ParejaConfiguration : IEntityTypeConfiguration<Pareja>
{
    public void Configure(EntityTypeBuilder<Pareja> builder)
    {
        builder.ToTable("parejas", t =>
        {
            t.HasCheckConstraint(
                "CK_parejas_jugadores_distintos",
                "\"Jugador1Id\" <> \"Jugador2Id\"");
            t.HasCheckConstraint(
                "CK_parejas_precios_no_negativos",
                "\"PrecioJugador1\" >= 0 AND \"PrecioJugador2\" >= 0");
        });

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.Property(p => p.EtapaCategoriaId).IsRequired();
        builder.Property(p => p.Jugador1Id).IsRequired();
        builder.Property(p => p.Jugador2Id).IsRequired();
        builder.Property(p => p.EscuelitaJugador1Id).IsRequired();
        builder.Property(p => p.EscuelitaJugador2Id).IsRequired();
        builder.Property(p => p.PrecioJugador1).IsRequired().HasPrecision(12, 2);
        builder.Property(p => p.PrecioJugador2).IsRequired().HasPrecision(12, 2);
        builder.Property(p => p.CreatedAtUtc).IsRequired();
        builder.Property(p => p.ConcurrencyToken).IsRequired().IsConcurrencyToken();

        builder.HasOne(p => p.EtapaCategoria)
            .WithMany(ec => ec.Parejas)
            .HasForeignKey(p => p.EtapaCategoriaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.EtapaCategoriaLlave)
            .WithMany()
            .HasForeignKey(p => p.EtapaCategoriaLlaveId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Jugador1)
            .WithMany()
            .HasForeignKey(p => p.Jugador1Id)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Jugador2)
            .WithMany()
            .HasForeignKey(p => p.Jugador2Id)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.EscuelitaJugador1)
            .WithMany()
            .HasForeignKey(p => p.EscuelitaJugador1Id)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.EscuelitaJugador2)
            .WithMany()
            .HasForeignKey(p => p.EscuelitaJugador2Id)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Zona)
            .WithMany(z => z.Parejas)
            .HasForeignKey(p => p.ZonaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
