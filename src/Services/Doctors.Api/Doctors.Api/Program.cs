using Doctors.Api.Data;
using Doctors.Api.Services;
using Registry.Contracts.Hosting;

var builder = WebApplication.CreateBuilder(args);

builder.AddDoctorsDb();


builder.Services.AddScoped<ISpecialtyService, SpecialtyService>();

builder.Services.AddRegistryApi();
builder.Services.AddRegistryJwtAuth(builder.Configuration);
builder.Services.AddRegistryDbHealthCheck<DoctorDbContext>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseExceptionHandler();

app.MigrateDb();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();