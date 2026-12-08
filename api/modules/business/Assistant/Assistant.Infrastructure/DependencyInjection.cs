using Assistant.Application.Assistant;
using Assistant.Infrastructure.Llm;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Assistant.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddAssistantInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services
            .AddOptions<AssistantSettings>()
            .Bind(configuration.GetSection(AssistantSettings.SectionName));

        services.AddHttpClient<IAssistantChatClient, OpenAiCompatibleChatClient>(
            (sp, client) =>
            {
                var settings = sp.GetRequiredService<IOptions<AssistantSettings>>().Value;
                client.BaseAddress = new Uri(settings.BaseUrl.TrimEnd('/') + "/");
                client.Timeout = TimeSpan.FromSeconds(120);
            }
        );

        return services;
    }
}
