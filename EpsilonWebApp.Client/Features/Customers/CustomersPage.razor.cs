using EpsilonWebApp.Client.ApiClients;
using EpsilonWebApp.Client.Components;
using EpsilonWebApp.Contracts.Customers;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using System.Net;

namespace EpsilonWebApp.Client.Features.Customers;

public partial class CustomersPage : IDisposable
{
    [Inject] private ICustomerApi CustomerApi { get; set; } = default!;
    [Inject] private IDialogService DialogService { get; set; } = default!;
    [Inject] private ISnackbar Snackbar { get; set; } = default!;

    private MudDataGrid<CustomerResponse>? _grid;
    private string? _loadError;
    private bool _isDeleting;

    public void Dispose() => _grid = null;

    private async Task<GridData<CustomerResponse>> LoadCustomersAsync(
        GridState<CustomerResponse> state, CancellationToken cancellationToken)
    {
        using var response = await CustomerApi.ListCustomersAsync(state.ToPagedRequest(), cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        if (!response.IsSuccessful || response.Content is not { } page)
        {
            _loadError = response.StatusCode == HttpStatusCode.Unauthorized
                ? "Your session has expired. Sign in again to load customers."
                : "Could not load customers.";
            return new GridData<CustomerResponse> { Items = [], TotalItems = 0 };
        }

        _loadError = null;
        return new GridData<CustomerResponse> { Items = page.Items, TotalItems = page.TotalCount };
    }

    private void ResetPageOnSort() => _grid?.NavigateTo(Page.First);

    private Task NewCustomerAsync() => OpenEditorAsync(null);

    private async Task OpenEditorAsync(Guid? customerId)
    {
        var parameters = new DialogParameters<CustomerEditorDialog> { { dialog => dialog.CustomerId, customerId } };
        var options = new DialogOptions
        {
            FullWidth = true,
            MaxWidth = MaxWidth.Small,
            BackdropClick = false,
            CloseOnNavigation = true
        };

        var dialogTitle = customerId is null ? "New customer" : "Update customer";
        var dialog = await DialogService.ShowAsync<CustomerEditorDialog>(dialogTitle, parameters, options);

        if (await dialog.Result is { Canceled: false })
        {
            Snackbar.Add(customerId is null ? "Customer created." : "Customer updated.", Severity.Success);
            await ReloadCustomersAsync();
        }
    }

    private async Task DeleteCustomerAsync(CustomerResponse customer)
    {
        if (_isDeleting)
            return;

        _isDeleting = true;

        try
        {
            var name = customer.CompanyName ?? customer.ContactName;
            var message = string.IsNullOrWhiteSpace(name)
                ? "Delete this customer?"
                : $"Delete {name}?";
            var confirmed = await DialogService.ShowMessageBoxAsync(
                "Delete customer", message, yesText: "Delete", cancelText: "Cancel");

            if (confirmed != true)
                return;

            using var response = await CustomerApi.DeleteCustomerAsync(customer.Id);

            if (response.IsSuccessful)
                Snackbar.Add("Customer deleted.", Severity.Success);
            else if (response.StatusCode == HttpStatusCode.NotFound)
                Snackbar.Add("This customer has already been removed.", Severity.Warning);
            else
            {
                Snackbar.Add("Could not delete the customer.", Severity.Error);
                return;
            }

            await ReloadCustomersAsync();
        }
        finally
        {
            _isDeleting = false;
        }
    }

    private Task ReloadCustomersAsync() => _grid?.ReloadServerData() ?? Task.CompletedTask;
}
