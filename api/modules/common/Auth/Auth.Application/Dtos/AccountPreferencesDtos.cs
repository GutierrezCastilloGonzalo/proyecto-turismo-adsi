namespace Auth.Application.Dtos;

public sealed record AccountPreferencesResponse(
    IReadOnlyList<string> LauncherAppOrder,
    IReadOnlyList<string> PinnedDockAppIds,
    int MaxPinnedDockApps,
    string Theme,
    bool IsDockVisible,
    int DockTransparency
);

public sealed record UpdateLauncherAppOrderRequest(IReadOnlyList<string> LauncherAppOrder);

public sealed record UpdatePinnedDockAppsRequest(IReadOnlyList<string> PinnedDockAppIds);

public sealed record UpdateThemeRequest(string Theme);

public sealed record UpdateDockVisibilityRequest(bool IsDockVisible);

public sealed record UpdateDockTransparencyRequest(int DockTransparency);

public sealed record UpdateAccountPreferencesRequest(
    IReadOnlyList<string>? LauncherAppOrder = null,
    IReadOnlyList<string>? PinnedDockAppIds = null,
    string? Theme = null,
    bool? IsDockVisible = null,
    int? DockTransparency = null
);
