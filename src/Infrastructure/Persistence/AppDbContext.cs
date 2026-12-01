using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<BookRow> Books => Set<BookRow>();
    public DbSet<BookCopyRow> BookCopies => Set<BookCopyRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var book = modelBuilder.Entity<BookRow>();
        book.HasKey(b => b.Isbn);
        book.Property(b => b.Isbn).HasMaxLength(32);
        book.Property(b => b.Title).IsRequired().HasMaxLength(200);
        book.HasIndex(b => b.Isbn).IsUnique();

        book.HasMany(b => b.Copies)
            .WithOne(c => c.Book)
            .HasForeignKey(c => c.BookIsbn)
            .OnDelete(DeleteBehavior.Cascade);

        var copy = modelBuilder.Entity<BookCopyRow>();
        copy.HasKey(c => c.Id);
        copy.Property(c => c.Id).HasMaxLength(32);
        copy.Property(c => c.BookIsbn).IsRequired().HasMaxLength(32);
        copy.Property(c => c.Status).IsRequired().HasMaxLength(32);
        copy.Property(c => c.IsIssued).IsRequired();
    }
}