namespace Infrastructure.Persistence;

public sealed class BookRow
{
    public string Isbn { get; set; } = "";
    public string Title { get; set; } = "";
    public List<BookCopyRow> Copies { get; set; } = [];
}