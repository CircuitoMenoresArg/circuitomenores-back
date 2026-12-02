using CircuitoMenores.Domain.Constants;
using CircuitoMenores.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CircuitoMenores.Infrastructure.Persistence.Configurations;

public sealed class CategoriaConfiguration : IEntityTypeConfiguration<Categoria>
{
    public void Configure(EntityTypeBuilder<Categoria> builder)
    {
        builder.ToTable("categorias");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id)
            .ValueGeneratedNever();

        builder.Property(c => c.Nombre)
            .IsRequired()
            .HasMaxLength(60);

        builder.HasIndex(c => c.Nombre)
            .IsUnique();

        builder.Property(c => c.TipoFormato)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(c => c.Orden)
            .IsRequired();

        builder.HasIndex(c => c.Orden)
            .IsUnique();

        builder.HasData(CategoriasIniciales.Todas);
    }
}
