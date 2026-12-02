using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Configurations;

public sealed class EscuelitaConfiguration : IEntityTypeConfiguration<Escuelita>
{
    public void Configure(EntityTypeBuilder<Escuelita> builder)
    {
        builder.ToTable("escuelitas");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.Nombre).IsRequired().HasMaxLength(120);
        builder.Property(e => e.Localidad).IsRequired().HasMaxLength(100);
        builder.Property(e => e.ProfesorId).IsRequired();

        builder.HasOne(e => e.Profesor)
            .WithMany(u => u.Escuelitas)
            .HasForeignKey(e => e.ProfesorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
