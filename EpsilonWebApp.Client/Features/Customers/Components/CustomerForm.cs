using EpsilonWebApp.Client.Features.Customers.Services;
using EpsilonWebApp.Core.Customers;
using System.ComponentModel.DataAnnotations;

namespace EpsilonWebApp.Client.Features.Customers.Components;

internal sealed class CustomerForm
{
    [Display(Name = "Company name")]
    [Required(
        ErrorMessageResourceType = typeof(CustomerErrorMessages),
        ErrorMessageResourceName = nameof(CustomerErrorMessages.CompanyNameValidation))]
    [StringLength(
        CustomerFieldLimits.CompanyName,
        ErrorMessageResourceType = typeof(CustomerErrorMessages),
        ErrorMessageResourceName = nameof(CustomerErrorMessages.CompanyNameValidation))]
    public string? CompanyName { get; set; }

    [Display(Name = "Contact name")]
    [Required(
        ErrorMessageResourceType = typeof(CustomerErrorMessages),
        ErrorMessageResourceName = nameof(CustomerErrorMessages.ContactNameValidation))]
    [StringLength(
        CustomerFieldLimits.ContactName,
        ErrorMessageResourceType = typeof(CustomerErrorMessages),
        ErrorMessageResourceName = nameof(CustomerErrorMessages.ContactNameValidation))]
    public string? ContactName { get; set; }

    [Display(Name = "Address")]
    public string? Address { get; set; }

    [Display(Name = "City")]
    public string? City { get; set; }

    [Display(Name = "Region")]
    public string? Region { get; set; }

    [Display(Name = "Postal code")]
    public string? PostalCode { get; set; }

    [Display(Name = "Country")]
    public string? Country { get; set; }

    [Display(Name = "Phone")]
    [Required(
        ErrorMessageResourceType = typeof(CustomerErrorMessages),
        ErrorMessageResourceName = nameof(CustomerErrorMessages.PhoneValidation))]
    [StringLength(
        CustomerFieldLimits.Phone,
        ErrorMessageResourceType = typeof(CustomerErrorMessages),
        ErrorMessageResourceName = nameof(CustomerErrorMessages.PhoneValidation))]
    public string? Phone { get; set; }
}
