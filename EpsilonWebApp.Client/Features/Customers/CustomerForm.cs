using System.ComponentModel.DataAnnotations;
using EpsilonWebApp.Core.Customers;

namespace EpsilonWebApp.Client.Features.Customers;

internal sealed class CustomerForm
{
    [Display(Name = "Company name"), Required, StringLength(CustomerFieldLimits.CompanyName)]
    public string? CompanyName { get; set; }

    [Display(Name = "Contact name"), Required, StringLength(CustomerFieldLimits.ContactName)]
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

    [Display(Name = "Phone"), Required, StringLength(CustomerFieldLimits.Phone)]
    public string? Phone { get; set; }
}
