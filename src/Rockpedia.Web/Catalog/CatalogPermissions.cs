using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

namespace Rockpedia.Web.Catalog;

/// <summary>
/// Single source of truth for catalog edit visibility. The same pages and
/// routes serve Visitor, regular user and Admin; only edit buttons/CRUD
/// visibility differs (owner correction 2026-12-12). Until Rockpedia's local
/// authenticated-user context and persisted-role authorization are wired into
/// the UI, AdminMode is a Development-only test scaffold. The future role check
/// is Rockpedia-local and replaces <see cref="CanEditCatalog"/> here; it must
/// not derive permissions from the runtime environment or Auth-Gateway roles.
/// </summary>
public sealed class CatalogPermissions(IWebAssemblyHostEnvironment environment)
{
    public bool IsDevelopment => environment.IsDevelopment();

    /// <summary>Development-only admin-mode toggle state (in-memory).</summary>
    public bool AdminMode { get; private set; }

    public bool CanEditCatalog => IsDevelopment && AdminMode;

    /// <summary>Regular-user actions (rate, collect, comment) on the same
    /// pages. Until Auth-Gateway login, the Development environment acts
    /// as the development local user; afterwards this becomes "logged in".</summary>
    public bool CanInteract => IsDevelopment;

    public event Action? Changed;

    public void SetAdminMode(bool value)
    {
        if (!IsDevelopment || AdminMode == value)
        {
            return;
        }

        AdminMode = value;
        Changed?.Invoke();
    }
}
