using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Escuelita> Escuelitas => Set<Escuelita>();
    public DbSet<Etapa> Etapas => Set<Etapa>();
    public DbSet<EtapaCategoria> EtapaCategorias => Set<EtapaCategoria>();
    public DbSet<EtapaSede> EtapaSedes => Set<EtapaSede>();
    public DbSet<EtapaSedeJornada> EtapaSedeJornadas => Set<EtapaSedeJornada>();
    public DbSet<Jugador> Jugadores => Set<Jugador>();
    public DbSet<Pareja> Parejas => Set<Pareja>();
    public DbSet<InscripcionJugadorEtapa> InscripcionesJugadoresEtapa => Set<InscripcionJugadorEtapa>();
    public DbSet<PagoEscuelita> PagosEscuelita => Set<PagoEscuelita>();
    public DbSet<Zona> Zonas => Set<Zona>();
    public DbSet<Partido> Partidos => Set<Partido>();
    public DbSet<SetPartido> SetPartidos => Set<SetPartido>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
