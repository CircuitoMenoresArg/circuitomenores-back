using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Configurations;

public sealed class EtapaSedeConfiguration : IEntityTypeConfiguration<EtapaSede>
{
    public void Configure(EntityTypeBuilder<EtapaSede> builder)
    {
        builder.ToTable("etapa_sedes");

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();

        builder.Property(s => s.EtapaId).IsRequired();
        builder.Property(s => s.NombreComplejo).IsRequired().HasMaxLength(120);
        builder.Property(s => s.Direccion).IsRequired().HasMaxLength(200);
        builder.Property(s => s.PinPlanilleroHash).IsRequired().HasMaxLength(512);

        builder.HasOne(s => s.Etapa)
            .WithMany(e => e.Sedes)
            .HasForeignKey(s => s.EtapaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
