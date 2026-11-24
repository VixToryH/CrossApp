using Core.Domain;

namespace Api.Contracts;

public sealed record BookResponseDto(
    string Id,
    string Isbn,
    string Title,
    string Status,
    bool IsIssued)
{
    public static BookResponseDto FromDomain(BookCopy book) =>
        new(
            book.Id,
            book.Isbn,
            book.Title,
            book.Status.ToString(),
            book.IsIssued);
}