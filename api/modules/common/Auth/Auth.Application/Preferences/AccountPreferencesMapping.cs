using Auth.Application.Dtos;
using Auth.Domain.Entities;

namespace Auth.Application.Preferences;

internal static class AccountPreferencesMapping
{
    public const int DefaultDockTransparency = 20;

    public static AccountPreferencesResponse ToResponse(this AccountPreferences preferences) =>
        new(
            LauncherAppOrder: preferences.LauncherAppOrder,
            PinnedDockAppIds: preferences.PinnedDockAppIds,
            MaxPinnedDockApps: preferences.MaxPinnedDockApps,
            Theme: preferences.Theme,
            IsDockVisible: preferences.IsDockVisible,
            DockTransparency: preferences.DockTransparency
        );

    public static AccountPreferencesResponse Empty() =>
        new(
            LauncherAppOrder: [],
            PinnedDockAppIds: [],
            MaxPinnedDockApps: 8,
            Theme: "light",
            IsDockVisible: false,
            DockTransparency: DefaultDockTransparency
        );
}
