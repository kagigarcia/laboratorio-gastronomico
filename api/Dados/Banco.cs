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
    public DbSet<Integrante> Integrantes => Set<Integrante>();
    public DbSet<Parada> Paradas => Set<Parada>();
    public DbSet<Custo> Custos => Set<Custo>();
    public DbSet<Risco> Riscos => Set<Risco>();
    public DbSet<Pendencia> Pendencias => Set<Pendencia>();
    public DbSet<AvisoAnterior> AvisosAnteriores => Set<AvisoAnterior>();
    public DbSet<Prova> Provas => Set<Prova>();
    public DbSet<Nota> Notas => Set<Nota>();
    public DbSet<Autoavaliacao> Autoavaliacoes => Set<Autoavaliacao>();
    public DbSet<Estudante> Estudantes => Set<Estudante>();
    public DbSet<Atividade> Atividades => Set<Atividade>();
    public DbSet<EntregaRegistro> Entregas => Set<EntregaRegistro>();
    public DbSet<Publicacao> Publicacoes => Set<Publicacao>();
    public DbSet<Relatorio> Relatorios => Set<Relatorio>();
    public DbSet<RegistroAuditoria> Auditoria => Set<RegistroAuditoria>();

    /// <summary>Este pedido apagou dados de alguém: ao terminar, o arquivo auxiliar do banco também precisa ser esvaziado.</summary>
    public bool ApagouDados { get; set; }

    private readonly List<RegistroAuditoria> _acoes = [];
    private readonly List<string> _mudancas = [];

    /// <summary>Guarda a ação até o fim do pedido, quando <see cref="GravarTrilhaAsync"/> a grava com tudo o que mudou.</summary>
    public void Anotar(RegistroAuditoria acao) => _acoes.Add(acao);

    public override Task<int> SaveChangesAsync(bool aceitar, CancellationToken ct = default)
    {
        _mudancas.AddRange(Trilha.Ler(ChangeTracker));
        return base.SaveChangesAsync(aceitar, ct);
    }

    /// <summary>
    /// Fecha o histórico do pedido. Roda dentro da transação de escrita, então a numeração e os selos nunca se cruzam.
    /// Mudança sem ação anotada também entra, como "alterou registros": nada é gravado sem deixar rastro.
    /// </summary>
    public async Task GravarTrilhaAsync(RegistroAuditoria padrao, CancellationToken ct)
    {
        await SaveChangesAsync(ct);
        if (_mudancas.Count > 0 && _acoes.Count == 0) _acoes.Add(padrao);
        if (_acoes.Count == 0) return;
        _acoes[^1].Detalhe = Trilha.Juntar(_mudancas);
        var ultimo = await Auditoria.AsNoTracking().OrderByDescending(a => a.Id).Select(a => new { a.Id, a.Selo }).FirstOrDefaultAsync(ct);
        var (numero, selo) = (ultimo?.Id ?? 0, ultimo?.Selo ?? "");
        foreach (var a in _acoes)
        {
            a.Id = ++numero;
            a.Selo = selo = Trilha.Selar(a, selo);
            Auditoria.Add(a);
        }
        Esquecer();
        await base.SaveChangesAsync(true, ct);
    }

    /// <summary>Descarta o que foi anotado em um pedido recusado.</summary>
    public void Esquecer()
    {
        _acoes.Clear();
        _mudancas.Clear();
    }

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
        m.Entity<AvisoAnterior>().HasIndex(a => a.Versao).IsUnique();
        m.Entity<Usuario>().HasIndex(u => u.Email).IsUnique();
        m.Entity<Usuario>().HasIndex(u => u.ChaveOficial).IsUnique();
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
        m.Entity<Custo>().ToTable(t => t.HasCheckConstraint("CK_Custo_Valor", "ValorCentavos > 0"));
        m.Entity<Prova>().HasIndex(p => p.Codigo).IsUnique();
        m.Entity<Prova>().HasOne(p => p.Prototipo).WithMany().OnDelete(DeleteBehavior.Restrict);
        m.Entity<Nota>().ToTable(t => t.HasCheckConstraint("CK_Nota_Escala",
            "Aparencia BETWEEN 1 AND 9 AND Aroma BETWEEN 1 AND 9 AND Sabor BETWEEN 1 AND 9 AND Textura BETWEEN 1 AND 9 AND Geral BETWEEN 1 AND 9"));
    }
}
