using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Configurations;

public sealed class EtapaSedeJornadaConfiguration : IEntityTypeConfiguration<EtapaSedeJornada>
{
    public void Configure(EntityTypeBuilder<EtapaSedeJornada> builder)
    {
        builder.ToTable("etapa_sede_jornadas", t =>
            t.HasCheckConstraint(
                "CK_etapa_sede_jornadas_valores_positivos",
                "\"CantidadCanchas\" > 0 AND \"DuracionTurnoMinutos\" > 0"));

        builder.HasKey(j => j.Id);
        builder.Property(j => j.Id).ValueGeneratedNever();

        builder.Property(j => j.EtapaSedeId).IsRequired();
        builder.Property(j => j.Fecha).IsRequired();
        builder.Property(j => j.TipoJornada).IsRequired().HasConversion<string>().HasMaxLength(30);
        builder.Property(j => j.CantidadCanchas).IsRequired();
        builder.Property(j => j.HoraInicio).IsRequired();
        builder.Property(j => j.DuracionTurnoMinutos).IsRequired();
        builder.Property(j => j.Cerrada).IsRequired();

        builder.HasOne(j => j.EtapaSede)
            .WithMany(s => s.Jornadas)
            .HasForeignKey(j => j.EtapaSedeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
