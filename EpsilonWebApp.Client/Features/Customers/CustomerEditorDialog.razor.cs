using EpsilonWebApp.Client.ApiClients;
using EpsilonWebApp.Contracts.Customers;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using Refit;
using System.Net;

namespace EpsilonWebApp.Client.Features.Customers;

public partial class CustomerEditorDialog
{
    [Inject] private ICustomerApi CustomerApi { get; set; } = default!;
    [CascadingParameter] private IMudDialogInstance Dialog { get; set; } = default!;
    [Parameter] public Guid? CustomerId { get; set; }

    private readonly CustomerForm _form = new();
    private bool _canSave;
    private bool _isLoading;
    private bool _isSaving;
    private string? _saveError;

    protected override async Task OnInitializedAsync()
    {
        if (CustomerId is not { } customerId)
        {
            _canSave = true;
            return;
        }

        _isLoading = true;
        try
        {
            using var response = await CustomerApi.GetCustomerAsync(customerId);
            if (response.IsSuccessful && response.Content is { } customer)
            {
                _form.CompanyName = customer.CompanyName;
                _form.ContactName = customer.ContactName;
                _form.Address = customer.Address;
                _form.City = customer.City;
                _form.Region = customer.Region;
                _form.PostalCode = customer.PostalCode;
                _form.Country = customer.Country;
                _form.Phone = customer.Phone;
                _canSave = true;
                return;
            }

            _saveError = response.StatusCode switch
            {
                HttpStatusCode.Unauthorized => "Your session has expired. Sign in again to load the customer.",
                HttpStatusCode.NotFound => "This customer no longer exists.",
                _ => "Could not load the customer."
            };
        }
        finally
        {
            _isLoading = false;
        }
    }

    private async Task SaveAsync()
    {
        if (!_canSave || _isSaving)
            return;

        _isSaving = true;
        _saveError = null;

        try
        {
            var request = new CustomerRequest(
                _form.CompanyName, _form.ContactName, _form.Address, _form.City,
                _form.Region, _form.PostalCode, _form.Country, _form.Phone);

            using IApiResponse response = CustomerId is { } customerId
                ? await CustomerApi.UpdateCustomerAsync(customerId, request)
                : await CustomerApi.CreateCustomerAsync(request);

            if (response.IsSuccessful)
            {
                Dialog.Close(DialogResult.Ok(true));
                return;
            }

            _saveError = response.StatusCode switch
            {
                HttpStatusCode.Unauthorized => "Your session has expired. Sign in again to save changes.",
                HttpStatusCode.NotFound => "This customer no longer exists.",
                _ when response.Error is ValidationApiException { Content: { Errors.Count: > 0 } problem } =>
                    string.Join(" ", problem.Errors.Values.SelectMany(messages => messages)),
                HttpStatusCode.Conflict => "A customer with this company, contact, and phone already exists.",
                _ => "Could not save the customer."
            };
        }
        finally
        {
            _isSaving = false;
        }
    }
}
