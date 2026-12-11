using Sany3y.Api.dtos;
using Sany3y.Api.Endpoints;
using Sany3y.Api.Models;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddValidation();

var app = builder.Build();

app.MapAuthEndpoints();

app.MapServiceEndpoints();

app.Run();
