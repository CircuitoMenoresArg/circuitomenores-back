using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Configurations;

public sealed class PagoEscuelitaConfiguration : IEntityTypeConfiguration<PagoEscuelita>
{
    public void Configure(EntityTypeBuilder<PagoEscuelita> builder)
    {
        builder.ToTable("pagos_escuelita", t =>
            t.HasCheckConstraint("CK_pagos_escuelita_monto_positivo", "\"Monto\" > 0"));

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.Property(p => p.EtapaId).IsRequired();
        builder.Property(p => p.EscuelitaId).IsRequired();
        builder.Property(p => p.Monto).IsRequired().HasPrecision(12, 2);
        builder.Property(p => p.MetodoPago).IsRequired().HasConversion<string>().HasMaxLength(30);
        builder.Property(p => p.FechaPago).IsRequired();
        builder.Property(p => p.Observacion).HasMaxLength(500);
        builder.Property(p => p.RegistradoPorUsuarioId).IsRequired();
        builder.Property(p => p.CreatedAtUtc).IsRequired();

        builder.HasOne(p => p.Etapa)
            .WithMany(e => e.Pagos)
            .HasForeignKey(p => p.EtapaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Escuelita)
            .WithMany(e => e.Pagos)
            .HasForeignKey(p => p.EscuelitaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.RegistradoPorUsuario)
            .WithMany()
            .HasForeignKey(p => p.RegistradoPorUsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
