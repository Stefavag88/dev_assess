namespace EpsilonWebApp.Application.Customers;

public sealed class DuplicateCustomerException(Exception innerException)
    : Exception("A customer with this company, contact, and phone already exists.", innerException);
