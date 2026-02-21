using Microsoft.EntityFrameworkCore;

namespace JSopX.Vpn.Api.Data;

public class VpnDbContext : DbContext
{
    public VpnDbContext(DbContextOptions<VpnDbContext> options) : base(options) { }

    public DbSet<VpnServerEntity> Servers => Set<VpnServerEntity>();
    public DbSet<VpnPeerEntity> Peers => Set<VpnPeerEntity>();
    public DbSet<ConnectionLogEntity> ConnectionLogs => Set<ConnectionLogEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<VpnServerEntity>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.IsOnline);
            e.HasMany(x => x.Peers)
                .WithOne(x => x.Server)
                .HasForeignKey(x => x.ServerId);
        });

        modelBuilder.Entity<VpnPeerEntity>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.PublicKey).IsUnique();
        });

        modelBuilder.Entity<ConnectionLogEntity>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.ConnectedAt);
        });

        // Seed default local dev server
        modelBuilder.Entity<VpnServerEntity>().HasData(
            new VpnServerEntity
            {
                Id = "local-dev-01",
                Name = "Local Dev Server",
                Country = "localhost",
                City = "Your Machine",
                CountryCode = "LH",
                Host = "127.0.0.1",
                Port = 51820,
                PublicKey = "",
                PrivateKey = "",
                IsOnline = true,
                MaxConnections = 10,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        );
    }
}

public class VpnServerEntity
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Country { get; set; } = "";
    public string City { get; set; } = "";
    public string CountryCode { get; set; } = "";
    public string Host { get; set; } = "";
    public int Port { get; set; } = 51820;
    public string PublicKey { get; set; } = "";
    public string PrivateKey { get; set; } = "";
    public bool IsOnline { get; set; } = true;
    public int MaxConnections { get; set; } = 100;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<VpnPeerEntity> Peers { get; set; } = [];
}

public class VpnPeerEntity
{
    public int Id { get; set; }
    public string PublicKey { get; set; } = "";
    public string AssignedIp { get; set; } = "";
    public string ServerId { get; set; } = "";
    public VpnServerEntity Server { get; set; } = null!;
    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastConnected { get; set; }
    public bool IsActive { get; set; }
}

public class ConnectionLogEntity
{
    public int Id { get; set; }
    public string PeerPublicKey { get; set; } = "";
    public string ServerId { get; set; } = "";
    public DateTime ConnectedAt { get; set; }
    public DateTime? DisconnectedAt { get; set; }
    public long BytesSent { get; set; }
    public long BytesReceived { get; set; }
}
