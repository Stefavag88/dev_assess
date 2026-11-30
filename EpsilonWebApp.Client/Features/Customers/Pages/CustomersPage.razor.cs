using EpsilonWebApp.Client.Infrastructure.Api;
using EpsilonWebApp.Client.Features.Authentication.Services;
using EpsilonWebApp.Client.Features.Customers.Components;
using EpsilonWebApp.Client.Features.Customers.Services;
using EpsilonWebApp.Client.Shared.Extensions;
using EpsilonWebApp.Contracts.Customers;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using System.Net;

namespace EpsilonWebApp.Client.Features.Customers.Pages;

public partial class CustomersPage : IDisposable
{
    [Inject] private ICustomerApi CustomerApi { get; set; } = default!;
    [Inject] private IDialogService DialogService { get; set; } = default!;
    [Inject] private ISnackbar Snackbar { get; set; } = default!;
    [Inject] private CookieSessionAuthenticationStateProvider Authentication { get; set; } = default!;

    private CustomerSession? _session;
    private MudDataGrid<CustomerResponse>? _grid;
    private string? _loadError;
    private bool _isDeleting;

    protected override void OnInitialized() => _session = Authentication.CurrentCustomerSession;

    public void Dispose() => _grid = null;

    private async Task<GridData<CustomerResponse>> LoadCustomersAsync(
        GridState<CustomerResponse> state, CancellationToken cancellationToken)
    {
        // A sort from a later page schedules both a page-change load and a sort load.
        // Let the grid cancel the superseded load before either sends a request.
        await Task.Yield();
        cancellationToken.ThrowIfCancellationRequested();

        if (_session is not { } session || session.Ended.IsCancellationRequested)
            return new GridData<CustomerResponse> { Items = [], TotalItems = 0 };

        try
        {
            using var response = await CustomerApi.ListCustomersAsync(state.ToPagedRequest(), session, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (session.Ended.IsCancellationRequested)
                return new GridData<CustomerResponse> { Items = [], TotalItems = 0 };

            if (!response.IsSuccessful || response.Content is not { } page)
            {
                _loadError = CustomerErrorMessages.Describe(response, "LoadListFailed");
                return new GridData<CustomerResponse> { Items = [], TotalItems = 0 };
            }

            _loadError = null;
            return new GridData<CustomerResponse> { Items = page.Items, TotalItems = page.TotalCount };
        }
        catch (OperationCanceledException) when (session.Ended.IsCancellationRequested)
        {
            return new GridData<CustomerResponse> { Items = [], TotalItems = 0 };
        }
    }

    private void ResetPageOnSort() => _grid?.NavigateTo(Page.First);

    private Task NewCustomerAsync() => OpenEditorAsync(null);

    private async Task OpenEditorAsync(Guid? customerId)
    {
        if (_session is not { } session || session.Ended.IsCancellationRequested)
            return;

        var parameters = new DialogParameters<CustomerEditorDialog>
        {
            { dialog => dialog.CustomerId, customerId },
            { dialog => dialog.Session, session }
        };
        var options = new DialogOptions
        {
            FullWidth = true,
            MaxWidth = MaxWidth.Small,
            BackdropClick = false,
            CloseOnNavigation = true
        };

        var dialogTitle = customerId is null ? "New customer" : "Update customer";
        var dialog = await DialogService.ShowAsync<CustomerEditorDialog>(dialogTitle, parameters, options);
        using var dialogLifetime = CloseDialogOnSessionEnd(dialog, session);

        if (await dialog.Result is { Canceled: false } && !session.Ended.IsCancellationRequested)
        {
            Snackbar.Add(customerId is null ? "Customer created." : "Customer updated.", Severity.Success);
            await ReloadCustomersAsync();
        }
    }

    private async Task DeleteCustomerAsync(CustomerResponse customer)
    {
        if (_isDeleting || _session is not { } session || session.Ended.IsCancellationRequested)
            return;

        _isDeleting = true;

        try
        {
            var name = customer.CompanyName ?? customer.ContactName;
            var message = string.IsNullOrWhiteSpace(name)
                ? "Delete this customer?"
                : $"Delete {name}?";
            var parameters = new DialogParameters<MudMessageBox>
            {
                { dialog => dialog.Title, "Delete customer" },
                { dialog => dialog.Message, message },
                { dialog => dialog.YesText, "Delete" },
                { dialog => dialog.CancelText, "Cancel" }
            };
            var confirmation = await DialogService.ShowAsync<MudMessageBox>("Delete customer", parameters);
            using (CloseDialogOnSessionEnd(confirmation, session))
            {
                if (await confirmation.Result is not { Canceled: false, Data: true } || session.Ended.IsCancellationRequested)
                    return;
            }

            using var response = await CustomerApi.DeleteCustomerAsync(customer.Id, session);
            if (session.Ended.IsCancellationRequested)
                return;


            if (response.IsSuccessful)
                Snackbar.Add("Customer deleted.", Severity.Success);
            else
            {
                var alreadyRemoved = response.StatusCode == HttpStatusCode.NotFound;
                Snackbar.Add(CustomerErrorMessages.Describe(response, "DeleteFailed"),
                    alreadyRemoved ? Severity.Warning : Severity.Error);
                if (!alreadyRemoved)
                    return;
            }

            await ReloadCustomersAsync();
        }
        catch (OperationCanceledException) when (session.Ended.IsCancellationRequested)
        {
        }
        finally
        {
            _isDeleting = false;
        }
    }

    private CancellationTokenRegistration CloseDialogOnSessionEnd(IDialogReference dialog, CustomerSession session) =>
        session.Ended.Register(() => _ = InvokeAsync(() => dialog.Close(DialogResult.Cancel())));

    private Task ReloadCustomersAsync() => _grid?.ReloadServerData() ?? Task.CompletedTask;
}
