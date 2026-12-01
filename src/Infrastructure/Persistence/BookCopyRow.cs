namespace Infrastructure.Persistence;

public sealed class BookCopyRow
{
    public string Id { get; set; } = "";
    public string BookIsbn { get; set; } = "";
    public string Status { get; set; } = "Available";
    public bool IsIssued { get; set; }
    public BookRow Book { get; set; } = null!;
}