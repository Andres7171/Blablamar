using ApiBlablamar.Data;
using ApiBlablamar.Repositories;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using ApiBlablamar.Helpers;
using ApiBlablamar.Services;

var builder = WebApplication.CreateBuilder(args);

// Lee la cadena de conexión y registra el DbContext
string connectionString = builder.Configuration.GetConnectionString("SqlBlaBlaMar")!;
builder.Services.AddDbContext<BlaBlaMarContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddScoped<RepositoryEventos>();
builder.Services.AddScoped<RepositoryCaracteristicas>();
builder.Services.AddScoped<RepositoryViajes>();
builder.Services.AddScoped<RepositorySolicitudes>();
builder.Services.AddScoped<RepositoryNotificaciones>();
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient<ServiceTajamar>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ApiTajamar:BaseUrl"]!);
});
builder.Services.AddScoped<RepositoryUsuarios>();
builder.Services.AddScoped<HelperUsuarioToken>();

// CORS: solo el front de Angular en local (ng serve)
builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontLocal", policy =>
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();
app.UseCors("FrontLocal");
app.UseAuthorization();
app.MapControllers();

app.Run();