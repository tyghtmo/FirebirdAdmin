using FirebirdAdmin.Services;
using FirebirdAdmin.Persistence;
using FirebirdAdmin.Endpoints;
using Scalar.AspNetCore;
using FirebirdAdmin.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddApplicationServices();
builder.Services.AddPersistenceServices(builder.Configuration);

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.MapOpenApi();
app.MapScalarApiReference();

app.MapDatabaseEndpoints();
app.MapMonitoringEndpoints();

app.RunMigrations();

app.Run();
