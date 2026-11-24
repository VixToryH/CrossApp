using System.Net;
using System.Net.Http.Json;
using Api.Contracts;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Api.Tests;

public sealed class BooksEndpointsTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Post_CreatesBook_AndGetByLocation_ReturnsOk()
    {
        var request = new SaveBookRequest(
            Isbn: "978-0132350884",
            Title: "Clean Code",
            IsIssued: false);

        var postResponse = await _client.PostAsJsonAsync("/api/books", request);

        Assert.Equal(HttpStatusCode.Created, postResponse.StatusCode);
        Assert.NotNull(postResponse.Headers.Location);

        var created = await postResponse.Content.ReadFromJsonAsync<BookResponseDto>();
        Assert.NotNull(created);
        Assert.Equal(request.Isbn, created.Isbn);
        Assert.Equal(request.Title, created.Title);
        Assert.False(created.IsIssued);

        var getResponse = await _client.GetAsync(postResponse.Headers.Location);

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var fetched = await getResponse.Content.ReadFromJsonAsync<BookResponseDto>();
        Assert.NotNull(fetched);
        Assert.Equal(created.Id, fetched.Id);
        Assert.Equal(request.Title, fetched.Title);
    }
}