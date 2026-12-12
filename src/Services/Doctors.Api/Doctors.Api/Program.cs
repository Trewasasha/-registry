using System.Text.Json;
using System.Text.Json.Serialization;
using Doctors.Api.Data;
using Doctors.Api.Services;
using Registry.Contracts.Hosting;

var builder = WebApplication.CreateBuilder(args);

builder.AddDoctorsDb();

// Подключаем сервисы 
builder.Services.AddScoped<ISpecialtyService, SpecialtyService>();
builder.Services.AddScoped<IDoctorService, DoctorService>();
builder.Services.AddScoped<IScheduleService, ScheduleService>();
builder.Services.AddSingleton<IClinicClock, ClinicClock>();

builder.Services.AddRegistryApi();
builder.Services.AddRegistryJwtAuth(builder.Configuration);
builder.Services.AddRegistryDbHealthCheck<DoctorDbContext>();

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(
        new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
});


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