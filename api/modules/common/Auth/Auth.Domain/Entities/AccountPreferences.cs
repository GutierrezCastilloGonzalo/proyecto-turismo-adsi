using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Auth.Domain.Entities;

/// <summary>
/// Preferencias de entorno de trabajo del usuario (orden de launcher, dock pins, etc.).
/// Mapeado en auth.account_preferences.
/// </summary>
public sealed class AccountPreferences : BaseEntity
{
    public Guid AccountId { get; private set; }
    public List<string> LauncherAppOrder { get; private set; } = [];
    public List<string> PinnedDockAppIds { get; private set; } = [];
    public int MaxPinnedDockApps { get; private set; } = 8;
    public string Theme { get; private set; } = "light";
    public bool IsDockVisible { get; private set; } = false;

    /// <summary>
    /// 0 = sólido, 20 = aspecto actual (fondo 90% + blur-2xl), 100 = máximo cristal.
    /// </summary>
    public int DockTransparency { get; private set; } = 20;

    private AccountPreferences() { }

    public AccountPreferences(
        Guid accountId,
        IEnumerable<string>? initialOrder = null,
        IEnumerable<string>? initialPinned = null,
        string? theme = null,
        bool? isDockVisible = null,
        int? dockTransparency = null
    )
    {
        AccountId = accountId;
        if (initialOrder is not null)
            LauncherAppOrder = initialOrder
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct()
                .ToList();
        if (initialPinned is not null)
            PinnedDockAppIds = initialPinned
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct()
                .Take(MaxPinnedDockApps)
                .ToList();
        if (!string.IsNullOrWhiteSpace(theme))
            Theme = NormalizeTheme(theme);
        if (isDockVisible.HasValue)
            IsDockVisible = isDockVisible.Value;
        if (dockTransparency.HasValue)
            DockTransparency = ClampTransparency(dockTransparency.Value);
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void UpdateTheme(string theme)
    {
        Theme = NormalizeTheme(theme);
        TouchUpdatedAt();
    }

    public void UpdateDockVisibility(bool isVisible)
    {
        IsDockVisible = isVisible;
        TouchUpdatedAt();
    }

    public void UpdateDockTransparency(int transparency)
    {
        DockTransparency = ClampTransparency(transparency);
        TouchUpdatedAt();
    }

    private static int ClampTransparency(int value) => Math.Clamp(value, 0, 100);

    private static string NormalizeTheme(string theme)
    {
        var normalized = theme.Trim().ToLowerInvariant();
        return normalized switch
        {
            "dark" => "dark",
            "system" => "system",
            _ => "light",
        };
    }

    public void UpdateLauncherOrder(IEnumerable<string> order)
    {
        LauncherAppOrder = order.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
        TouchUpdatedAt();
    }

    public void UpdatePinnedDockApps(IEnumerable<string> pinnedIds)
    {
        var cleaned = pinnedIds.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
        DomainException.ThrowIf(
            cleaned.Count > MaxPinnedDockApps,
            $"No puedes fijar más de {MaxPinnedDockApps} aplicaciones en el Dock."
        );
        PinnedDockAppIds = cleaned;
        TouchUpdatedAt();
    }

    public void SetMaxPinnedDockApps(int max)
    {
        DomainException.ThrowIf(max <= 0, "El número máximo de apps fijadas debe ser mayor a 0.");
        MaxPinnedDockApps = max;
        if (PinnedDockAppIds.Count > max)
            PinnedDockAppIds = PinnedDockAppIds.Take(max).ToList();
        TouchUpdatedAt();
    }
}
