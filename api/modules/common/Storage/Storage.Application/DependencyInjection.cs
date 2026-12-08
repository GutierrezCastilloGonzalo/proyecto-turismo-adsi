using Microsoft.Extensions.DependencyInjection;
using Setup.Application.Outbox;
using Storage.Application.Events;

namespace Storage.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddStorageApplication(this IServiceCollection services)
    {
        // OutboxBatchProcessor resuelve IEnumerable<IOutboxMessageHandler> y los indexa por
        // MessageType: el registro tiene que ser sobre la interfaz, no sobre la clase concreta.
        services.AddScoped<IOutboxMessageHandler, DeleteOrphanedFilesHandler>();
        return services;
    }
}
