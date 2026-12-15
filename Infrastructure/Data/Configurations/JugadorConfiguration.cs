using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Configurations;

public sealed class JugadorConfiguration : IEntityTypeConfiguration<Jugador>
{
    public void Configure(EntityTypeBuilder<Jugador> builder)
    {
        builder.ToTable("jugadores");

        builder.HasKey(j => j.Id);
        builder.Property(j => j.Id).ValueGeneratedNever();

        builder.Property(j => j.Nombre).IsRequired().HasMaxLength(80);
        builder.Property(j => j.Apellido).IsRequired().HasMaxLength(80);
        builder.Property(j => j.Dni).HasMaxLength(20);
        builder.HasIndex(j => j.Dni)
            .IsUnique()
            .HasFilter("\"Dni\" IS NOT NULL");

        builder.Property(j => j.EscuelitaId).IsRequired();
        builder.Property(j => j.CategoriaHabitualId).IsRequired(false);

        builder.HasOne(j => j.Escuelita)
            .WithMany(e => e.Jugadores)
            .HasForeignKey(j => j.EscuelitaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(j => j.CategoriaHabitual)
            .WithMany()
            .HasForeignKey(j => j.CategoriaHabitualId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(j => j.CategoriaHabitualId);
    }
}
