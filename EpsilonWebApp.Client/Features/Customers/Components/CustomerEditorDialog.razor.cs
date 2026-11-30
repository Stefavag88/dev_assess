using EpsilonWebApp.Client.Infrastructure.Api;
using EpsilonWebApp.Client.Features.Authentication.Services;
using EpsilonWebApp.Client.Features.Customers.Services;
using EpsilonWebApp.Contracts.Customers;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using Refit;
using System.Net;

namespace EpsilonWebApp.Client.Features.Customers.Components;

public partial class CustomerEditorDialog
{
    [Inject] private ICustomerApi CustomerApi { get; set; } = default!;
    [CascadingParameter] private IMudDialogInstance Dialog { get; set; } = default!;
    [Parameter] public Guid? CustomerId { get; set; }
    [Parameter, EditorRequired] public CustomerSession Session { get; set; } = default!;

    private readonly CustomerForm _form = new();
    private bool _canSave;
    private bool _isLoading;
    private bool _isSaving;
    private bool _hasStaleVersion;
    private string? _versionTag;
    private string? _saveError;

    protected override Task OnInitializedAsync()
    {
        if (CustomerId is not { } customerId)
        {
            _canSave = true;
            return Task.CompletedTask;
        }

        return LoadCustomerAsync(customerId);
    }

    private Task ReloadLatestAsync() =>
        CustomerId is { } customerId ? LoadCustomerAsync(customerId) : Task.CompletedTask;

    private async Task LoadCustomerAsync(Guid customerId)
    {
        if (Session.Ended.IsCancellationRequested)
            return;

        _isLoading = true;
        _saveError = null;
        try
        {
            using var response = await CustomerApi.GetCustomerAsync(customerId, Session);
            if (Session.Ended.IsCancellationRequested)
                return;

            if (response.IsSuccessful && response.Content is { } customer && response.Headers?.ETag is { IsWeak: false } etag)
            {
                _form.CompanyName = customer.CompanyName;
                _form.ContactName = customer.ContactName;
                _form.Address = customer.Address;
                _form.City = customer.City;
                _form.Region = customer.Region;
                _form.PostalCode = customer.PostalCode;
                _form.Country = customer.Country;
                _form.Phone = customer.Phone;
                _versionTag = etag.ToString();
                _hasStaleVersion = false;
                _canSave = true;
                return;
            }

            _saveError = CustomerErrorMessages.Describe(response, "LoadCustomerFailed");
        }
        catch (OperationCanceledException) when (Session.Ended.IsCancellationRequested)
        {
        }
        finally
        {
            _isLoading = false;
        }
    }

    private async Task SaveAsync()
    {
        if (!_canSave || _isLoading || _isSaving || _hasStaleVersion || Session.Ended.IsCancellationRequested)
            return;

        _isSaving = true;
        _saveError = null;

        try
        {
            var request = new CustomerRequest(
                _form.CompanyName, _form.ContactName, _form.Address, _form.City,
                _form.Region, _form.PostalCode, _form.Country, _form.Phone);

            using IApiResponse response = CustomerId is { } customerId
                ? await CustomerApi.UpdateCustomerAsync(customerId, request, _versionTag!, Session)
                : await CustomerApi.CreateCustomerAsync(request, Session);

            if (Session.Ended.IsCancellationRequested)
                return;

            if (response.IsSuccessful)
            {
                Dialog.Close(DialogResult.Ok(true));
                return;
            }

            _saveError = CustomerErrorMessages.Describe(response, "SaveFailed");
            _hasStaleVersion = response.StatusCode == HttpStatusCode.PreconditionFailed;
        }
        catch (OperationCanceledException) when (Session.Ended.IsCancellationRequested)
        {
        }
        finally
        {
            _isSaving = false;
        }
    }
}
