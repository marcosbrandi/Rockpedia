using MudBlazor;

namespace Rockpedia.Web.Catalog;

/// <summary>Shared admin action runner: confirmation, snackbar feedback,
/// API error surfacing.</summary>
public sealed class AdminActions(CatalogApiClient api, ISnackbar snackbar, IDialogService dialog)
{
    public CatalogApiClient Api => api;

    public async Task<bool> RunAsync(string successMessage, Func<Task> action)
    {
        try
        {
            await action();
            snackbar.Add(successMessage, Severity.Success);
            return true;
        }
        catch (Exception ex)
        {
            snackbar.Add(ex.Message, Severity.Error);
            return false;
        }
    }

    public async Task<bool> ConfirmAsync(string title, string message) =>
        await dialog.ShowMessageBoxAsync(title, message,
            yesText: "Confirm", cancelText: "Cancel") == true;

    public async Task<bool> LifecycleAsync(string baseUrl, Guid id, string action, string label)
    {
        if (action is "delete" &&
            !await ConfirmAsync("Delete record",
                $"Soft-delete this {label}? It can be restored later."))
        {
            return false;
        }

        return action == "delete"
            ? await RunAsync($"{label} deleted.", () => api.DeleteAsync($"{baseUrl}/{id}"))
            : await RunAsync($"{label} {action} completed.",
                () => api.PostAsync<object>($"{baseUrl}/{id}/{action}"));
    }
}
