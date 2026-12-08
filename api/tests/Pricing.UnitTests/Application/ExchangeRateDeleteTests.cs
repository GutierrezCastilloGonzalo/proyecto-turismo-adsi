using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pricing.Api.Controllers;
using Pricing.Application.ExchangeRates.Dtos;

namespace Pricing.UnitTests.Application;

/// <summary>
/// El borrado físico de tipos de cambio está bloqueado: DELETE debe responder 409 y
/// sugerir <c>deactivate</c> para conservar el historial. El comando de borrado nunca
/// debe despacharse desde el controller (el historial sigue consultable).
/// </summary>
public sealed class ExchangeRateDeleteTests
{
    [Fact]
    public async Task Delete_Returns_409_With_Deactivate_Hint()
    {
        var controller = new ExchangeRatesController(new NeverSendSender());

        var result = await controller.Delete(Guid.NewGuid(), CancellationToken.None);

        var conflict = Assert.IsType<ConflictObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status409Conflict, conflict.StatusCode);
        var message = Assert.IsType<MessageResponse>(conflict.Value);
        Assert.Contains("deactivate", message.Message, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class NeverSendSender : ISender
    {
        public Task<TResponse> Send<TResponse>(
            IRequest<TResponse> request,
            CancellationToken cancellationToken = default
        ) =>
            throw new InvalidOperationException(
                "DELETE no debe despachar ningún comando: el borrado físico está bloqueado."
            );

        public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default)
            where TRequest : IRequest =>
            throw new InvalidOperationException(
                "DELETE no debe despachar ningún comando: el borrado físico está bloqueado."
            );

        public Task<object?> Send(object request, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException(
                "DELETE no debe despachar ningún comando: el borrado físico está bloqueado."
            );

        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(
            IStreamRequest<TResponse> request,
            CancellationToken cancellationToken = default
        ) => throw new InvalidOperationException("No usado en este test.");

        public IAsyncEnumerable<object?> CreateStream(
            object request,
            CancellationToken cancellationToken = default
        ) => throw new InvalidOperationException("No usado en este test.");
    }
}
