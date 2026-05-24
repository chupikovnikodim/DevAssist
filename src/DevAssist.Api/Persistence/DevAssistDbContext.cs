using DevAssist.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace DevAssist.Api.Persistence;

public sealed class DevAssistDbContext : DbContext
{
    public DevAssistDbContext(DbContextOptions<DevAssistDbContext> options) : base(options) { }

    public DbSet<DevTask> Tasks => Set<DevTask>();
    public DbSet<Subtask> Subtasks => Set<Subtask>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<DevTask>(e =>
        {
            e.ToTable("Tasks");
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.Description).HasMaxLength(2000);
            e.Property(x => x.CodeContext).HasMaxLength(10000);
            e.Property(x => x.Status).HasConversion<int>();
            e.HasMany(x => x.Subtasks)
                .WithOne()
                .HasForeignKey(s => s.TaskId)
                .OnDelete(DeleteBehavior.Cascade);
            e.Metadata.FindNavigation(nameof(DevTask.Subtasks))!
                .SetPropertyAccessMode(PropertyAccessMode.Field);
        });

        b.Entity<Subtask>(e =>
        {
            e.ToTable("Subtasks");
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).HasMaxLength(120).IsRequired();
            e.Property(x => x.Status).HasConversion<int>();
            e.HasIndex(x => new { x.TaskId, x.Order });
        });
    }
}
