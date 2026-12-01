using Patients.Api.Data;
using Patients.Api.Services;
using Registry.Contracts.Hosting;

var builder = WebApplication.CreateBuilder(args);

builder.AddPatientsDb();

builder.Services.AddScoped<IPatientService, PatientService>();

builder.Services.AddRegistryApi();
builder.Services.AddRegistryJwtAuth(builder.Configuration);
builder.Services.AddRegistryDbHealthCheck<PatientsDbContext>();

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
