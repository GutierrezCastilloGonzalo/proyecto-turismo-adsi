using Auth.Application.Authorization;

namespace Assistant.UnitTests;

public sealed class AssistantModuleDiscoveryTests
{
    [Fact]
    public void Discovery_FindsAssistantModule()
    {
        // El builder escanea ensamblados YA cargados en el AppDomain; se usa
        // el Type para forzar la carga (un discard de typeof() lo elimina el
        // compilador y el test pasaría en falso... o fallaría de verdad).
        var moduleType = typeof(Domain.Authorization.AssistantPermissionModule);
        Assert.NotNull(moduleType);

        var catalog = PermissionModulesCatalogBuilder.Build();

        Assert.Contains(catalog.Modules, m => m.Id == "Assistant");
    }
}
