
using BalticShore.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace BalticShore.Api.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<PollutionType> PollutionTypes => Set<PollutionType>();
    public DbSet<PollutionReport> PollutionReports => Set<PollutionReport>();
    public DbSet<Photo> Photos => Set<Photo>();
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(x => x.UserId);

            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
            entity.Property(x => x.Email).HasColumnName("email").HasMaxLength(255).IsRequired();
            entity.Property(x => x.PasswordHash).HasColumnName("password_hash").HasMaxLength(255).IsRequired();
            entity.Property(x => x.Role).HasColumnName("role").HasMaxLength(20).IsRequired();
            entity.Property(x => x.RegistrationDate).HasColumnName("registration_date").HasColumnType("timestamp with time zone");

            entity.HasIndex(x => x.Email).IsUnique();
        });

        modelBuilder.Entity<PollutionType>(entity =>
        {
            entity.ToTable("pollution_types");
            entity.HasKey(x => x.TypeId);

            entity.Property(x => x.TypeId).HasColumnName("type_id");
            entity.Property(x => x.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
            entity.Property(x => x.Description).HasColumnName("description").HasColumnType("text");
        });

        modelBuilder.Entity<PollutionReport>(entity =>
        {
            entity.ToTable("pollution_reports");
            entity.HasKey(x => x.ReportId);

            entity.Property(x => x.ReportId).HasColumnName("report_id");
            entity.Property(x => x.AuthorId).HasColumnName("author_id");
            entity.Property(x => x.TypeId).HasColumnName("type_id");
            entity.Property(x => x.Description).HasColumnName("description").HasColumnType("text").IsRequired();
            entity.Property(x => x.DetectedAt).HasColumnName("detected_at").HasColumnType("timestamp with time zone");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone");
            entity.Property(x => x.Status).HasColumnName("status").HasMaxLength(30).HasDefaultValue("Черновик").IsRequired();
            entity.Property(x => x.SyncStatus).HasColumnName("sync_status").HasMaxLength(30).HasDefaultValue("Ожидает синхронизации").IsRequired();
            entity.Property(x => x.RejectionReason).HasColumnName("rejection_reason").HasColumnType("text");

            entity.HasOne(x => x.Author)
                .WithMany(x => x.Reports)
                .HasForeignKey(x => x.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Type)
                .WithMany(x => x.Reports)
                .HasForeignKey(x => x.TypeId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.Property(x => x.ClientSyncId)
    .HasColumnName("client_sync_id");

            entity.HasIndex(x => x.ClientSyncId)
                .IsUnique();
        });

        modelBuilder.Entity<Photo>(entity =>
        {
            entity.ToTable("photos");
            entity.HasKey(x => x.PhotoId);

            entity.Property(x => x.PhotoId).HasColumnName("photo_id");
            entity.Property(x => x.ReportId).HasColumnName("report_id");
            entity.Property(x => x.StorageKey).HasColumnName("storage_key").HasMaxLength(500).IsRequired();
            entity.Property(x => x.FileName).HasColumnName("file_name").HasMaxLength(255).IsRequired();
            entity.Property(x => x.Format).HasColumnName("format").HasMaxLength(20).IsRequired();
            entity.Property(x => x.AddedAt).HasColumnName("added_at").HasColumnType("timestamp with time zone");

            entity.HasOne(x => x.Report)
                .WithMany(x => x.Photos)
                .HasForeignKey(x => x.ReportId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Location>(entity =>
        {
            entity.ToTable("locations");
            entity.HasKey(x => x.LocationId);

            entity.Property(x => x.LocationId).HasColumnName("location_id");
            entity.Property(x => x.ReportId).HasColumnName("report_id");
            entity.Property(x => x.Latitude).HasColumnName("latitude").HasPrecision(9, 6);
            entity.Property(x => x.Longitude).HasColumnName("longitude").HasPrecision(9, 6);
            entity.Property(x => x.Description).HasColumnName("description").HasMaxLength(250);

            entity.HasIndex(x => x.ReportId).IsUnique();

            entity.HasOne(x => x.Report)
                .WithOne(x => x.Location)
                .HasForeignKey<Location>(x => x.ReportId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Comment>(entity =>
        {
            entity.ToTable("comments");
            entity.HasKey(x => x.CommentId);

            entity.Property(x => x.CommentId).HasColumnName("comment_id");
            entity.Property(x => x.ReportId).HasColumnName("report_id");
            entity.Property(x => x.AuthorId).HasColumnName("author_id");
            entity.Property(x => x.Text).HasColumnName("text").HasColumnType("text").IsRequired();
            entity.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone");

            entity.HasOne(x => x.Report)
                .WithMany(x => x.Comments)
                .HasForeignKey(x => x.ReportId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Author)
                .WithMany(x => x.Comments)
                .HasForeignKey(x => x.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.ToTable("notifications");
            entity.HasKey(x => x.NotificationId);

            entity.Property(x => x.NotificationId).HasColumnName("notification_id");
            entity.Property(x => x.RecipientId).HasColumnName("recipient_id");
            entity.Property(x => x.Text).HasColumnName("text").HasColumnType("text").IsRequired();
            entity.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone");
            entity.Property(x => x.IsRead).HasColumnName("is_read").IsRequired();

            entity.HasOne(x => x.Recipient)
                .WithMany(x => x.Notifications)
                .HasForeignKey(x => x.RecipientId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
