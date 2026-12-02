using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Configurations;

public sealed class EtapaCategoriaConfiguration : IEntityTypeConfiguration<EtapaCategoria>
{
    public void Configure(EntityTypeBuilder<EtapaCategoria> builder)
    {
        builder.ToTable("etapa_categorias");

        builder.HasKey(ec => ec.Id);
        builder.Property(ec => ec.Id).ValueGeneratedNever();

        builder.Property(ec => ec.EtapaId).IsRequired();
        builder.Property(ec => ec.CategoriaId).IsRequired();
        builder.HasIndex(ec => new { ec.EtapaId, ec.CategoriaId }).IsUnique();

        builder.Property(ec => ec.CantidadZonas).IsRequired();
        builder.Property(ec => ec.Estado).IsRequired().HasConversion<string>().HasMaxLength(30);

        builder.HasOne(ec => ec.Etapa)
            .WithMany(e => e.EtapaCategorias)
            .HasForeignKey(ec => ec.EtapaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(ec => ec.Categoria)
            .WithMany()
            .HasForeignKey(ec => ec.CategoriaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
