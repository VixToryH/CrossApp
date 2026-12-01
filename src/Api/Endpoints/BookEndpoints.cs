using System.Security.Cryptography;
using Api.Contracts;
using Api.Validation;
using Core.Abstractions;
using Core.Domain;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints;

public static class BookEndpoints
{
    public static void MapBooks(this WebApplication app)
    {
        var group = app.MapGroup("/api/books").WithTags("Books");

        group.MapGet("/", Results<Ok<PagedResponse<BookResponseDto>>, ValidationProblem> (
            int? page,
            int? pageSize,
            string? search,
            ILibraryStore store) =>
        {
            var currentPage = page ?? 1;
            var currentPageSize = pageSize ?? 20;

            if (currentPage < 1 || currentPageSize < 1 || currentPageSize > 100)
            {
                var errors = new Dictionary<string, string[]>();
                if (currentPage < 1)
                    errors["page"] = ["Номер сторінки має бути не менше 1."];
                if (currentPageSize < 1 || currentPageSize > 100)
                    errors["pageSize"] = ["Розмір сторінки має бути від 1 до 100."];

                return TypedResults.ValidationProblem(errors);
            }

            var filtered = string.IsNullOrWhiteSpace(search)
                ? store.List()
                : store.Find(b =>
                    b.Title.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase) ||
                    b.Isbn.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase));

            var total = filtered.Count;
            var items = filtered
                .Skip((currentPage - 1) * currentPageSize)
                .Take(currentPageSize)
                .Select(BookResponseDto.FromDomain)
                .ToList();

            return TypedResults.Ok(new PagedResponse<BookResponseDto>(items, total));
        });

        group.MapGet("/{id}", Results<Ok<BookResponseDto>, NotFound> (string id, ILibraryStore store) =>
            store.GetById(id) is { } found
                ? TypedResults.Ok(BookResponseDto.FromDomain(found))
                : TypedResults.NotFound());

        group.MapPost("/", Results<Created<BookResponseDto>, ValidationProblem> (
            SaveBookRequest request,
            ILibraryStore store) =>
        {
            var id = "B-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(3)).ToUpperInvariant();
            var created = BookCopy.Create(id, request.Isbn, request.Title, request.IsIssued);

            store.Add(created);
            var dto = BookResponseDto.FromDomain(created);

            return TypedResults.Created($"/api/books/{created.Id}", dto);
        }).AddEndpointFilter<ValidationFilter<SaveBookRequest>>();

        group.MapPut("/{id}", Results<Ok<BookResponseDto>, NotFound, ValidationProblem> (
            string id,
            SaveBookRequest request,
            ILibraryStore store) =>
        {
            if (store.GetById(id) is null)
                return TypedResults.NotFound();

            var replacement = BookCopy.Create(id, request.Isbn, request.Title, request.IsIssued);
            store.Update(replacement);

            return TypedResults.Ok(BookResponseDto.FromDomain(replacement));
        }).AddEndpointFilter<ValidationFilter<SaveBookRequest>>();

        group.MapDelete("/{id}", Results<NoContent, NotFound> (string id, ILibraryStore store) =>
            store.Remove(id)
                ? TypedResults.NoContent()
                : TypedResults.NotFound());

        group.MapPost("/{id}/issue", Results<Ok<BookResponseDto>, NotFound> (
            string id,
            ILibraryStore store) =>
        {
            if (store.GetById(id) is not { } book)
                return TypedResults.NotFound();

            book.Issue(); 
            store.Update(book);

            return TypedResults.Ok(BookResponseDto.FromDomain(book));
        });
    }
}