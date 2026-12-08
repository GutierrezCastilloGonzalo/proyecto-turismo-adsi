using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using TourismHub.Api.Errors;
using TourismHub.Api.Middleware;

namespace Purchases.IntegrationTests;

/// <summary>
/// Un deadlock o una falla de serialización de Postgres es un conflicto reintentable (409), no un
/// error interno (500). Sin base de datos: se arma la excepción como la entrega Npgsql.
/// </summary>
public sealed class ConcurrencyConflictTests
{
    private static PostgresException Pg(string sqlState) => new("boom", "ERROR", "ERROR", sqlState);

    [Theory]
    [InlineData("40P01")]
    [InlineData("40001")]
    public void DeadlockOrSerializationFailure_IsAConcurrencyAbort_BareOrWrapped(string sqlState)
    {
        Assert.True(ConcurrencyConflict.IsConcurrencyAbort(Pg(sqlState)));
        Assert.True(
            ConcurrencyConflict.IsConcurrencyAbort(new DbUpdateException("save", Pg(sqlState)))
        );
    }

    [Fact]
    public void OtherErrors_AreNotConcurrencyAborts()
    {
        Assert.False(ConcurrencyConflict.IsConcurrencyAbort(Pg("23503")));
        Assert.False(
            ConcurrencyConflict.IsConcurrencyAbort(new DbUpdateException("save", Pg("23505")))
        );
        Assert.False(ConcurrencyConflict.IsConcurrencyAbort(new InvalidOperationException("x")));
    }

    [Theory]
    [InlineData("40P01")]
    [InlineData("40001")]
    public async Task TheHandler_AnswersConflict(string sqlState)
    {
        var handler = new GlobalExceptionHandler(
            NullLogger<GlobalExceptionHandler>.Instance,
            new FakeEnvironment()
        );
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var handled = await handler.TryHandleAsync(
            context,
            new DbUpdateException("save", Pg(sqlState)),
            CancellationToken.None
        );

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status409Conflict, context.Response.StatusCode);
    }

    private sealed class FakeEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Production";
        public string ApplicationName { get; set; } = "TourismHub.Api";
        public string ContentRootPath { get; set; } = "/";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
