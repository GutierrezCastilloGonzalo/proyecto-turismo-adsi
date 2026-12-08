using Auth.Application.Services;

namespace Assistant.UnitTests;

public sealed class AssistantPermissionTests
{
    [Fact]
    public void Catalog_ContainsAssistantUseChat()
    {
        var resource = Assert.Single(
            PermissionsCatalog.AllResources,
            r => r.Resource == "Assistant"
        );
        Assert.Contains(resource.Actions, a => a.Action == "UseChat");
    }
}
