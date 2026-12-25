using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace RedeSolidaria.Dados;

public sealed class Banco(DbContextOptions<Banco> opcoes) : DbContext(opcoes)
{
    public DbSet<Ajuste> Ajustes => Set<Ajuste>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Ofertante> Ofertantes => Set<Ofertante>();
    public DbSet<Receptor> Receptores => Set<Receptor>();
    public DbSet<Oferta> Ofertas => Set<Oferta>();
    public DbSet<Lote> Lotes => Set<Lote>();
    public DbSet<Ensaio> Ensaios => Set<Ensaio>();
    public DbSet<Ingrediente> Ingredientes => Set<Ingrediente>();
    public DbSet<Prototipo> Prototipos => Set<Prototipo>();
    public DbSet<Oficina> Oficinas => Set<Oficina>();
    public DbSet<Inscricao> Inscricoes => Set<Inscricao>();
    public DbSet<Avaliacao> Avaliacoes => Set<Avaliacao>();
    public DbSet<Receita> Receitas => Set<Receita>();
    public DbSet<Anexo> Anexos => Set<Anexo>();
    public DbSet<Estudante> Estudantes => Set<Estudante>();
    public DbSet<Atividade> Atividades => Set<Atividade>();
    public DbSet<EntregaRegistro> Entregas => Set<EntregaRegistro>();
    public DbSet<Publicacao> Publicacoes => Set<Publicacao>();
    public DbSet<Relatorio> Relatorios => Set<Relatorio>();
    public DbSet<RegistroAuditoria> Auditoria => Set<RegistroAuditoria>();

    /// <summary>O SQLite não ordena data com fuso; guardamos o instante como número.</summary>
    private sealed class InstanteConverter() : ValueConverter<DateTimeOffset, long>(
        d => d.ToUnixTimeSeconds(), n => DateTimeOffset.FromUnixTimeSeconds(n));

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        c.Properties<Enum>().HaveConversion<string>().HaveMaxLength(20);
        c.Properties<DateTimeOffset>().HaveConversion<InstanteConverter>();
    }

    protected override void OnModelCreating(ModelBuilder m)
    {
        m.Entity<Ajuste>().HasKey(a => a.Chave);
        m.Entity<Usuario>().HasIndex(u => u.Email).IsUnique();
        m.Entity<Oferta>().HasIndex(o => o.Acompanhamento).IsUnique();
        m.Entity<Lote>(e =>
        {
            e.HasOne(l => l.Oferta).WithMany(o => o.Lotes).HasForeignKey(l => l.OfertaId);
            // Última barreira: o banco recusa conta que não fecha, mesmo se o código falhar.
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Lote_Recebido", "RecebidoG > 0");
                t.HasCheckConstraint("CK_Lote_Soma", "AprovadoG IS NULL OR AprovadoG + RecusadoG = RecebidoG");
                t.HasCheckConstraint("CK_Lote_Entregue", "EntregueG IS NULL OR EntregueG <= AprovadoG");
            });
        });
        m.Entity<Ingrediente>().ToTable(t => t.HasCheckConstraint("CK_Ingrediente_Liquido", "LiquidoG > 0 AND LiquidoG <= BrutoG"));
        m.Entity<Ingrediente>().HasOne(i => i.Lote).WithMany(l => l.Usos).OnDelete(DeleteBehavior.Restrict);
        m.Entity<Prototipo>().HasOne(p => p.Ensaio).WithOne(e => e.Prototipo).HasForeignKey<Prototipo>(p => p.EnsaioId).OnDelete(DeleteBehavior.Restrict);
        m.Entity<Inscricao>().HasIndex(i => new { i.OficinaId, i.ChaveNome }).IsUnique();
        m.Entity<Oficina>().HasIndex(o => o.AvaliacaoCodigo).IsUnique();
        m.Entity<Anexo>().HasIndex(a => new { a.Tipo, a.Alvo });
        m.Entity<Publicacao>().HasIndex(p => p.Mes).IsUnique();
    }
}
