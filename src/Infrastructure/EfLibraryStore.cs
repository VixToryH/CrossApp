using Core.Abstractions;
using Core.Domain;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public sealed class EfLibraryStore(AppDbContext db) : ILibraryStore
{
    private static BookCopy ToDomain(BookCopyRow row)
    {
        var copy = BookCopy.Create(row.Id, row.BookIsbn, row.Book.Title, row.IsIssued);

        if (Enum.TryParse<BookCopyStatus>(row.Status, out var status) && status == BookCopyStatus.Archived)
            copy.Archive();

        return copy;
    }

    public IReadOnlyList<BookCopy> List() =>
        db.BookCopies
            .AsNoTracking()
            .Include(c => c.Book)
            .OrderBy(c => c.Id)
            .AsEnumerable()
            .Select(ToDomain)
            .ToList();

    public IReadOnlyList<BookCopy> Find(Func<BookCopy, bool> predicate) =>
        List().Where(predicate).ToList();

    public BookCopy? GetById(string id) =>
        db.BookCopies
            .AsNoTracking()
            .Include(c => c.Book)
            .SingleOrDefault(c => c.Id == id) is { } row
                ? ToDomain(row)
                : null;

    public void Add(BookCopy item)
    {
        var book = db.Books.SingleOrDefault(b => b.Isbn == item.Isbn);
        if (book is null)
        {
            book = new BookRow
            {
                Isbn = item.Isbn,
                Title = item.Title
            };
            db.Books.Add(book);
        }

        var copyRow = new BookCopyRow
        {
            Id = item.Id,
            BookIsbn = item.Isbn,
            Status = item.Status.ToString(),
            IsIssued = item.IsIssued
        };

        db.BookCopies.Add(copyRow);
        db.SaveChanges();
    }

    public void Update(BookCopy item)
    {
        var row = db.BookCopies
            .Include(c => c.Book)
            .Single(c => c.Id == item.Id);

        if (row.BookIsbn != item.Isbn)
        {
            var targetBook = db.Books.SingleOrDefault(b => b.Isbn == item.Isbn);
            if (targetBook is null)
            {
                targetBook = new BookRow { Isbn = item.Isbn, Title = item.Title };
                db.Books.Add(targetBook);
            }
            else
            {
                targetBook.Title = item.Title;
            }

            row.BookIsbn = item.Isbn;
        }
        else
        {
            row.Book.Title = item.Title;
        }

        row.Status = item.Status.ToString();
        row.IsIssued = item.IsIssued;
        db.SaveChanges();
    }

    public bool Remove(string id)
    {
        var row = db.BookCopies.SingleOrDefault(c => c.Id == id);
        if (row is null)
            return false;

        db.BookCopies.Remove(row);
        db.SaveChanges();
        return true;
    }
}