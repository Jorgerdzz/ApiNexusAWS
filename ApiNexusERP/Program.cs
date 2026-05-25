using Amazon.SecretsManager;
using Amazon.SecretsManager.Model;
using ApiNexusERP.Helpers;
using ApiNexusERP.Mappings;
using ApiNexusERP.Middlewares;
using ApiNexusERP.Repositories;
using AutoMapper;
using Azure.Security.KeyVault.Secrets;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Azure;
using Microsoft.Extensions.DependencyInjection;
using NugetModelsNexusERP.Data;
using NugetModelsNexusERP.Helpers;
using Scalar.AspNetCore;
using System.Text.Json;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// ---- SECRETS MANAGER ----
// Configurar el cliente de Secrets Manager
var client = new AmazonSecretsManagerClient(Amazon.RegionEndpoint.USEast1); // Región us-east-1

var request = new GetSecretValueRequest
{
    SecretId = "NexusERP/Backend/Secrets"
};

var response = await client.GetSecretValueAsync(request);
var secretosJson = JsonSerializer.Deserialize<Dictionary<string, string>>(response.SecretString);

// Inyectar los secretos en tu configuración para que tu DbContext y el JWT puedan usarlos
builder.Configuration["ConnectionStrings:DefaultConnection"] = secretosJson["scretsqlnexus"];
builder.Configuration["Jwt:Key"] = secretosJson["secretkeynexus"];

//CREAMOS UNA INSTANCIA DE NUESTRO HELPER
HelperActionOAuthService helper = new HelperActionOAuthService(builder.Configuration, secretosJson["secretkeynexus"]);
//ESTA INSTANCIA SOLAMENTE DEBEMOS CREARLA UNA VEZ
builder.Services.AddSingleton<HelperActionOAuthService>(helper);
//HABILITAMOS LA SEGURIDAD DENTRO DE PROGRAM
builder.Services.AddAuthentication(helper.GetAuthenticationSchema())
    .AddJwtBearer(helper.GetJwtBearerOptions());

// Add services to the container.
builder.Services.AddDbContext<NexusContext>(options => options.UseSqlServer(secretosJson["scretsqlnexus"]));

//INYECCIONES PARA EL HELPER
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<HelperSessionContextAccessor>();

//REPOSITORIOS
builder.Services.AddTransient<RepositoryDepartamentos>();
builder.Services.AddTransient<RepositoryClientes>();
builder.Services.AddTransient<RepositoryEmpresas>();
builder.Services.AddTransient<RepositoryAuth>();
builder.Services.AddTransient<RepositoryEmpleados>();
builder.Services.AddTransient<RepositoryNominas>();
builder.Services.AddTransient<RepositoryContabilidad>();
builder.Services.AddTransient<RepositoryFacturacion>();
builder.Services.AddTransient<RepositoryEstadisticas>();
builder.Services.AddTransient<RepositoryUsuario>();
builder.Services.AddTransient<RepositoryBusqueda>();

//MAPPINGS
builder.Services.AddAutoMapper(typeof(NexusProfile));

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddAWSLambdaHosting(LambdaEventSource.RestApi);

builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
}

app.MapOpenApi();
app.MapScalarApiReference();

app.MapGet("/", context =>
{
    context.Response.Redirect("/scalar");
    return Task.CompletedTask;
});

app.UseHttpsRedirection();
// Añadir nuestro escudo protector global
app.UseMiddleware<ExceptionMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
