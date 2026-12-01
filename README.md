# Epsilon Web App

A customer management app built with .NET 10, Blazor WebAssembly, MudBlazor, and SQL Server. Clerk handles sign-in. The Blazor app uses a browser session cookie, and the customer API validates Clerk JWTs.

## Run locally

### Prerequisites

- .NET 10 SDK.
- SQL Server Express LocalDB on Windows. To use another SQL Server instance, set `ConnectionStrings:DefaultConnection` in [API settings](EpsilonWebApp/EpsilonWebApp.Api/appsettings.json) or override it with the `ConnectionStrings__DefaultConnection` environment variable.
- For F5 debugging, Visual Studio 2026 or later with the **ASP.NET and web development** workload. [Visual Studio and .NET compatibility](https://learn.microsoft.com/en-us/dotnet/core/install/windows#net-versions-and-visual-studio)

### Initialize the database

Run these commands from the repository root. Install `dotnet-ef` once if `dotnet ef --version` is unavailable. If you already have the tool, use a 10.0.x version.

```powershell
dotnet dev-certs https --trust
dotnet tool install --global dotnet-ef --version 10.0.14
dotnet restore EpsilonWebApp.sln
dotnet ef database update --project EpsilonWebApp/EpsilonWebApp.Infrastructure --startup-project EpsilonWebApp/EpsilonWebApp.Api -- --environment Development
```

The default connection uses `(localdb)\MSSQLLocalDB`, Windows authentication, and the `EpsilonWebApp_Dev` database. In Development, the migration command also seeds 23 fictional customers if the table is empty. At the default page size, the grid shows 20 customers on page one and 3 on page two.

The API assigns customer IDs before creating the domain entity. Infrastructure uses EF Core's sequential GUID generator, which is designed for SQL Server's `uniqueidentifier` sort order and the clustered `Customers.Id` primary key. [EF Core SQL Server value generation](https://learn.microsoft.com/en-us/ef/core/providers/sql-server/value-generation#guids)

### Configure Clerk

The development settings already point to the assessment’s Clerk instance. To use your own development instance, create a Clerk app with email sign-in enabled, then configure its session token and both projects.

1. In the Clerk Dashboard, open **Sessions → Customize session token** and add `"aud": "epsilon-customer-api"` to the default token’s custom claims. [Clerk session-token configuration](https://clerk.com/docs/guides/sessions/customize-session-tokens)
2. In the [Blazor development settings](EpsilonWebApp.Client/wwwroot/appsettings.Development.json), set `Clerk:PublishableKey` to the instance’s `pk_test_` key and `Clerk:FrontendApiUrl` to its HTTPS Frontend API origin.
3. In the [API development settings](EpsilonWebApp/EpsilonWebApp.Api/appsettings.Development.json), set `Clerk:Issuer` to the same HTTPS origin with no trailing slash.

Use `https://localhost:7034` for the frontend and `https://localhost:7234` for the API. If you change the frontend origin, update both `Clerk:AuthorizedParties` and `Cors:AllowedOrigins` in the API development settings. If you change the API origin, update `Api:BaseUrl` in the Blazor development settings.

### Start the app

In Visual Studio, open `EpsilonWebApp.sln`, select **API + Blazor (HTTPS)** from the launch dropdown, and press **F5**. The [shared solution profile](EpsilonWebApp.slnLaunch) starts both projects with their `https` launch profiles.

To run from the command line, open two terminals in the repository root and run one command in each.

```powershell
dotnet run --project EpsilonWebApp/EpsilonWebApp.Api --launch-profile https
dotnet run --project EpsilonWebApp.Client --launch-profile https
```

Open the [Blazor app](https://localhost:7034/), sign in or create an account, then select **Customers** in the sidebar.

### Run tests

```powershell
dotnet test EpsilonWebApp.sln
```

The integration tests use SQLite and test authentication configuration, so they run without a LocalDB instance or a Clerk account.

## Architecture

[Customer error handling](docs/customer-error-handling.md) covers conditional updates with `ETag` and `If-Match`, the EF Core constraint interceptor, API Problem Details, and localized messages in Blazor.

The API serves its [OpenAPI 3.1 document](https://localhost:7234/openapi/v1.json) when running in Development. It describes the customer and browser-session endpoints, their authentication requirements, and headers such as `ETag`, `If-Match`, and `X-Epsilon-CSRF`.

## Original assignment

1. 	You are given a solution that contains a Blazor Web App with a Customer model class.

	You should download this project create your own repository (public or private) and provide a github link for your solution or an invitation in case of a private repository.

	You have to develop 

	Required: 
	- A grid with all customers with paging
	- CRUD Operations on “Customer” model with new, edit and delete functionalities
	- Expose all CRUD Operations as an API 
	- Configure application to use Sql Server
	- Manage migrations
	- Add Cookie authentication for the client  
	- Protect your API with JWT authentication
	
	Nice to have :
	- Blazor UI framework
	- Unit & Integration Tests
2. Below are the two classes Employee and Manager. Your task is to create a method in a new class that takes either Manager or an Employee as a parameter and prints its name.

	The solution to Part 2 is in [Part_2.cs](Part_2.cs).

	```
	public class Employee
	{
		public string Name { get; set; }
	}
	
	public class Manager
	{
		public string Name { get; set; }
	}
	```

## Requirements 

- C#
- .NET 9+ 
- Blazor Interactive (wasm or server render mode)
