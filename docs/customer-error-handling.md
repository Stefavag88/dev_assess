# Customer error handling

The customer workflow uses stable error codes for application failures. The API maps those errors to HTTP responses, and Blazor uses the codes to choose messages for the current UI culture.

```mermaid
flowchart LR
    DB["SQL Server rejects duplicate details"] --> EF["EF Core interceptor identifies CustomerDetails"]
    EF --> Handler["Create or update handler returns a conflict"]
    Handler --> API["API sends 409 Problem Details"]
    API --> Refit["Refit exposes status and body"]
    Refit --> Blazor["Blazor looks up the localized message"]
```

## EF Core unique-index violations

1. The Customers table has a unique index on the combination of `CompanyName`, `ContactName`, and `Phone`. The EF mapping adds `.HasConflictId(CustomerConstraints.Details)` to the index. This application identifier is stored as an EF model annotation. [CustomerConfiguration](../EpsilonWebApp/EpsilonWebApp.Infrastructure/Persistence/Configurations/CustomerConfiguration.cs) · [CustomerConstraints](../EpsilonWebApp/EpsilonWebApp.Application/Customers/CustomerConstraints.cs)
2. Create and update save directly through `IAppDbContext`. When a save fails, `UniqueConstraintViolationInterceptor` checks the annotated unique indexes in the EF model and asks the configured provider matcher to identify the failed index. SQL Server reports error `2601` and the index name. The SQLite integration tests use error `2067` and the mapped table and column names. A matching annotation causes the interceptor to throw `UniqueConstraintViolationException` with the conflict ID and the original exception as its cause. Unmatched failures continue through the usual EF exception path. [Interceptor](../EpsilonWebApp/EpsilonWebApp.Infrastructure/Persistence/Constraints/UniqueConstraintViolationInterceptor.cs) · [SQL Server matcher](../EpsilonWebApp/EpsilonWebApp.Infrastructure/Persistence/Constraints/SqlServerUniqueConstraintViolationMatcher.cs) · [SQLite test matcher](../EpsilonWebApp/tests/EpsilonWebApp.IntegrationTests/Infrastructure/SqliteUniqueConstraintViolationMatcher.cs)
3. The create and update handlers recognize `CustomerDetails` and return `CustomerErrors.DuplicateDetails`. The API’s Result mapping converts that to `409 Conflict` with the code `customer.duplicateDetails` in the Problem Details body. [Create handler](../EpsilonWebApp/EpsilonWebApp.Application/Customers/CreateCustomer/CreateCustomerHandler.cs) · [Update handler](../EpsilonWebApp/EpsilonWebApp.Application/Customers/UpdateCustomer/UpdateCustomerHandler.cs) · [HTTP result mapping](../EpsilonWebApp/EpsilonWebApp.Api/Extensions/ResultHttpExtensions.cs)

To handle another unique index this way, annotate its EF mapping with the corresponding application conflict ID and handle that ID in the relevant operation. Dependency injection registers the interceptor and provider matcher once. The database enforces the index even when requests arrive concurrently. [Infrastructure registration](../EpsilonWebApp/EpsilonWebApp.Infrastructure/DependencyInjection.cs)

## Conditional customer updates

1. `GET /api/customers/{id}` returns the customer and a strong `ETag` containing its revision as a quoted GUID. The Blazor editor reads the tag from the Refit response and sends it unchanged as `If-Match` on `PUT /api/customers/{id}`. [Customer endpoints](../EpsilonWebApp/EpsilonWebApp.Api/Endpoints/CustomerEndpoints.cs) · [Refit customer client](../EpsilonWebApp.Client/Infrastructure/Api/ICustomerApi.cs)
2. The update route registers `RequireCustomerIfMatchFilter`. The filter returns `428 Precondition Required` when the header is missing and `400 Bad Request` when it does not contain exactly one strong customer ETag. These Problem Details responses carry a title. On success, the filter stores the parsed revision in the typed `CustomerIfMatchFeature`, which the endpoint reads before calling the update handler. [Endpoint filter](../EpsilonWebApp/EpsilonWebApp.Api/Filters/RequireCustomerIfMatchFilter.cs)
3. The update handler checks the expected revision against the stored customer. A revision mismatch or an EF Core concurrency conflict during the save returns `CustomerErrors.StaleRevision`. The API maps it to `412 Precondition Failed` with code `customer.staleRevision`. A successful update returns `204 No Content`. [Update handler](../EpsilonWebApp/EpsilonWebApp.Application/Customers/UpdateCustomer/UpdateCustomerHandler.cs)
4. On `412`, the Blazor editor keeps the draft visible, blocks another save, and offers to reload the latest record. The user can copy their edits before reloading. [Customer editor](../EpsilonWebApp.Client/Features/Customers/Components/CustomerEditorDialog.razor.cs)

## From API response to Blazor message

`CustomerErrors` defines the server’s customer error codes and results. The API sends the code as a top-level Problem Details extension and includes an `errors` object when it has field-level validation details. Framework validation can return an `errors` object on its own. [CustomerErrors](../EpsilonWebApp/EpsilonWebApp.Core/Customers/CustomerErrors.cs) · [HTTP result mapping](../EpsilonWebApp/EpsilonWebApp.Api/Extensions/ResultHttpExtensions.cs)

The Refit customer client returns `ApiResponse<T>` or `IApiResponse`, which give Blazor the status and error for a failed request. `CustomerErrorMessages` reads the Problem Details body from `ApiException.Content`, resolves known codes and validation fields through the resource file, and supplies sign-in, permission, and operation-specific fallback messages. The editor displays load and save errors in its alert. The grid displays list errors in its results area and deletion errors in a snackbar. [Refit customer client](../EpsilonWebApp.Client/Infrastructure/Api/ICustomerApi.cs) · [Message lookup](../EpsilonWebApp.Client/Features/Customers/Services/CustomerErrorMessages.cs) · [Customer editor](../EpsilonWebApp.Client/Features/Customers/Components/CustomerEditorDialog.razor.cs) · [Customers page](../EpsilonWebApp.Client/Features/Customers/Pages/CustomersPage.razor.cs)

| API code | Status | Blazor guidance |
| --- | --- | --- |
| `customer.duplicateDetails` | `409` | Open the existing customer or correct the company, contact, or phone. |
| `customer.staleRevision` | `412` | Copy your edits before reloading the latest record. |
| `customer.notFound` | `404` | Refresh the customer list to see the latest records. |
| `customer.invalidSort` | `400` | Choose a sortable column and try again. |
| `customer.validationFailed` | `400` | Review the invalid fields and correct them before saving. |

The form runs DataAnnotations validation before sending the request. Its company name, contact name, and phone messages come from the same resources as the server validation messages displayed in Blazor. Each translation can be added in a culture-specific file such as `CustomerErrorMessages.fr.resx` with the same keys. The neutral resource file provides English fallback. [Form validation](../EpsilonWebApp.Client/Features/Customers/Components/CustomerForm.cs) · [English resources](../EpsilonWebApp.Client/Features/Customers/Services/CustomerErrorMessages.resx)
