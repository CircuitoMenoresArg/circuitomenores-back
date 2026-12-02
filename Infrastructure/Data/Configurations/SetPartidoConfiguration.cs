using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Configurations;

public sealed class SetPartidoConfiguration : IEntityTypeConfiguration<SetPartido>
{
    public void Configure(EntityTypeBuilder<SetPartido> builder)
    {
        builder.ToTable("set_partidos", t =>
            t.HasCheckConstraint(
                "CK_set_partidos_numero_set",
                "\"NumeroSet\" IN (1, 2, 3)"));

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();

        builder.Property(s => s.PartidoId).IsRequired();
        builder.Property(s => s.NumeroSet).IsRequired();
        builder.HasIndex(s => new { s.PartidoId, s.NumeroSet }).IsUnique();

        builder.Property(s => s.GamesPareja1).IsRequired();
        builder.Property(s => s.GamesPareja2).IsRequired();
        builder.Property(s => s.EsSuperTiebreak).IsRequired();

        builder.HasOne(s => s.Partido)
            .WithMany(p => p.Sets)
            .HasForeignKey(s => s.PartidoId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
