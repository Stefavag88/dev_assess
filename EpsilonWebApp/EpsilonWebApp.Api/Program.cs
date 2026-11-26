using EpsilonWebApp.Api.Endpoints;
using EpsilonWebApp.Application;
using EpsilonWebApp.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddApplicationDependencies();
builder.Services.AddInfrastructureDependencies(builder.Configuration);

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler();
    app.UseHsts();
}

app.UseHttpsRedirection();

app.MapCustomerEndpoints();

app.Run();

public partial class Program;
