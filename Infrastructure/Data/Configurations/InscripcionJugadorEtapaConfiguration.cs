using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Configurations;

public sealed class InscripcionJugadorEtapaConfiguration : IEntityTypeConfiguration<InscripcionJugadorEtapa>
{
    public void Configure(EntityTypeBuilder<InscripcionJugadorEtapa> builder)
    {
        builder.ToTable("inscripciones_jugador_etapa");

        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();

        builder.Property(i => i.EtapaId).IsRequired();
        builder.Property(i => i.JugadorId).IsRequired();
        builder.Property(i => i.ParejaId).IsRequired();

        builder.HasIndex(i => new { i.EtapaId, i.JugadorId }).IsUnique();
        builder.HasIndex(i => i.ParejaId);

        builder.HasOne(i => i.Etapa)
            .WithMany(e => e.InscripcionesJugadores)
            .HasForeignKey(i => i.EtapaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.Jugador)
            .WithMany()
            .HasForeignKey(i => i.JugadorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.Pareja)
            .WithMany()
            .HasForeignKey(i => i.ParejaId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
