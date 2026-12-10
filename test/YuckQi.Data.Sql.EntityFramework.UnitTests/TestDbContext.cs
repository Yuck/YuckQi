using Microsoft.EntityFrameworkCore;
using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract.Interfaces;

namespace YuckQi.Data.Sql.EntityFramework.UnitTests;

internal class TestDbContext(DbContextOptions<TestDbContext> options) : DbContext(options)
{
    public DbSet<CounterRecord> Counters => Set<CounterRecord>();

    public DbSet<CustomerRecord> Customers => Set<CustomerRecord>();

    public DbSet<LedgerRecord> Ledgers => Set<LedgerRecord>();

    public DbSet<LineRecord> Lines => Set<LineRecord>();

    public DbSet<ManualKeyRecord> ManualKey => Set<ManualKeyRecord>();

    public DbSet<MemberRecord> Members => Set<MemberRecord>();

    public DbSet<PersonRecord> People => Set<PersonRecord>();

    public DbSet<ShipmentRecord> Shipments => Set<ShipmentRecord>();

    public DbSet<StateRecord> States => Set<StateRecord>();

    public DbSet<SurLaTableRecord> SurLaTable => Set<SurLaTableRecord>();

    public DbSet<TagRecord> Tags => Set<TagRecord>();

    public DbSet<TeamRecord> Teams => Set<TeamRecord>();

    public DbSet<TicketRecord> Tickets => Set<TicketRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CounterRecord>(t =>
        {
            t.HasKey(u => u.Id);
            t.Ignore(u => u.Identifier);
        });
        modelBuilder.Entity<CustomerRecord>(t =>
        {
            t.HasKey(u => u.Id);
            t.Property(u => u.Id).HasValueGenerator<TemporaryKeyGenerator>();
            t.Property(u => u.Version).IsConcurrencyToken();
            t.OwnsOne(u => u.Address);
        });
        modelBuilder.Entity<LedgerRecord>(t =>
        {
            t.HasKey(u => u.Id);
            t.Property(u => u.Id).HasValueGenerator<TemporaryKeyGenerator>();
            t.Ignore(u => u.Identifier);
        });
        modelBuilder.Entity<LineRecord>(t => t.HasKey(u => new { u.OrderId, u.Number }));
        modelBuilder.Entity<ManualKeyRecord>(t =>
        {
            t.HasKey(u => u.Id);
            t.Property(u => u.Id).ValueGeneratedNever();
            t.Ignore(u => u.Identifier);
        });
        modelBuilder.Entity<MemberRecord>(t =>
        {
            t.HasKey(u => u.Id);
            t.Property(u => u.Id).ValueGeneratedNever();
        });
        modelBuilder.Entity<PersonRecord>(t =>
        {
            t.HasKey(u => u.Id);
            t.Property(u => u.Id).ValueGeneratedNever();
            t.OwnsOne(u => u.Address);
        });
        modelBuilder.Entity<ShipmentRecord>(t =>
        {
            t.HasKey(u => u.Id);
            t.Property(u => u.Id).ValueGeneratedNever();
            t.Property(u => u.ReportedState).HasConversion<String>();
            t.Ignore(u => u.Identifier);
        });
        modelBuilder.Entity<StateRecord>(t => t.HasKey(u => u.Id));
        modelBuilder.Entity<SurLaTableRecord>(t =>
        {
            t.HasKey(u => u.Id);
            t.Property(u => u.Name).IsRequired();
        });
        modelBuilder.Entity<SurLaTableViewRecord>(t =>
        {
            t.HasNoKey();
            t.Ignore(u => u.Identifier);
            t.ToInMemoryQuery(() => SurLaTable.Select(u => new SurLaTableViewRecord { Id = u.Id, Name = u.Name }));
        });
        modelBuilder.Entity<TagRecord>(t => t.HasKey(u => u.Id));
        modelBuilder.Entity<TeamRecord>(t =>
        {
            t.HasKey(u => u.Id);
            t.Property(u => u.Id).ValueGeneratedNever();
            t.HasMany(u => u.Members).WithOne(u => u.Team).HasForeignKey(u => u.TeamId);
        });
        modelBuilder.Entity<TicketRecord>(t =>
        {
            t.HasKey(u => u.Id);
            t.Property(u => u.Id).HasValueGenerator<TemporaryKeyGenerator>();
            t.Ignore(u => u.Identifier);
        });
    }
}

internal class SurLaTableRecord : IDomainEntity<Int32>, ICreationMoment, IRevisionMoment
{
    public DateTimeOffset CreationMoment { get; set; } = DateTimeOffset.UnixEpoch;

    public Int32 Id { get; set; }

    public Int32 Identifier { get => Id; set => Id = value; }

    public String Name { get; set; } = String.Empty;

    public DateTimeOffset RevisionMoment { get; set; } = DateTimeOffset.UnixEpoch;
}
