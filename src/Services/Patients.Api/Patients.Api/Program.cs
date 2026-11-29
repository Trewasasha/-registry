using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Patients.Api.Data;
using Patients.Api.DTO;
using Patients.Api.Exceptions;
using Patients.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.AddPatientsDb();

builder.Services.AddScoped<IPatientService, PatientService>();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // Ошибки валидации модели (400) в едином формате ApiResponse
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(entry => entry.Value is { Errors.Count: > 0 })
                .SelectMany(entry => entry.Value!.Errors.Select(error => new ErrorDetail(
                    ErrorCodes.InvalidRequest,
                    string.IsNullOrWhiteSpace(error.ErrorMessage) ? "Некорректное значение." : error.ErrorMessage,
                    string.IsNullOrEmpty(entry.Key) ? null : JsonNamingPolicy.CamelCase.ConvertName(entry.Key))))
                .ToList();

            return new BadRequestObjectResult(ApiResponse<object>.Error(errors));
        };
    });

builder.Services.AddHealthChecks();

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

app.MapControllers();
app.MapHealthChecks("/health");
app.Run();