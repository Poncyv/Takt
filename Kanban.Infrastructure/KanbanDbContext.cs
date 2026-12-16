using Kanban.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Kanban.Infrastructure;

public class KanbanDbContext : DbContext
{
    public KanbanDbContext(DbContextOptions<KanbanDbContext> options) : base(options)
    {
        // On supprime en  cascade seulement quand on sauvegarde, pas "tout de suite" à l'action
        ChangeTracker.DeleteOrphansTiming = CascadeTiming.OnSaveChanges;
        ChangeTracker.CascadeDeleteTiming = CascadeTiming.OnSaveChanges;
    }

    public DbSet<Board> Boards => Set<Board>();
    public DbSet<Card> Cards => Set<Card>();
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Board>(board =>
        {
            board.Property(b => b.Id).ValueGeneratedNever();

            board.HasMany(b => b.Columns)
                .WithOne()
                .OnDelete(DeleteBehavior.Cascade);
            
            board.Navigation(b => b.Columns)
                .UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<Column>(column =>
        {
            column.Property(c => c.Id).ValueGeneratedNever();

            column.HasMany(c => c.Cards)
                .WithOne()
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
            
            column.Navigation(c => c.Cards)
                .UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<Card>(card =>
        {
            card.Property(c => c.Id).ValueGeneratedNever();
            
            card.HasMany<Card>("_blockers")
                .WithMany()
                .UsingEntity(j => j.ToTable("CardBlockers"));

            card.HasMany(c => c.SubTasks)
                .WithOne()
                .HasForeignKey("CardId")
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
            
            card.Navigation(c => c.SubTasks)
                .UsePropertyAccessMode(PropertyAccessMode.Field);

            card.Ignore(c => c.Blockers);
        });

        modelBuilder.Entity<SubTask>(subTask =>
        {
            subTask.ToTable("SubTasks");
            subTask.Property(s => s.Id).ValueGeneratedNever();
        });
    }
}