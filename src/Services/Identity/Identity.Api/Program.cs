using System.Text;
using Identity.Api.Data;
using Identity.Api.Helpers;
using Identity.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// 1. Регистрация БД (ваш extension-метод)
builder.AddIdentityDb();

// 2. Регистрация ваших сервисов в DI-контейнере
builder.Services.AddScoped<PasswordHelper>();           
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();

// 3. Регистрация контроллеров (без этого API не будет работать)
builder.Services.AddControllers();

// 4. Swagger (для удобного тестирования API)
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// 5. Настройка JWT-аутентификации
var jwtSettings = builder.Configuration.GetSection("JwtSetting"); 
var secretKey = jwtSettings["Key"] ?? throw new InvalidOperationException("JWT Key не настроен в конфигурации");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey))
    };
});

builder.Services.AddAuthorization();

var app = builder.Build();

// 6. Миграция и сидирование БД (теперь PasswordHelper успешно найдется здесь)
app.MigrateDb();
app.SeedDb();

// 7. Swagger (используем только в режиме разработки)
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// 8. Middleware в СТРОГОМ порядке!
app.UseAuthentication();  // Сначала аутентификация (проверка токена)
app.UseAuthorization();   // Потом авторизация (проверка ролей)

app.MapControllers();     // И только потом маппинг маршрутов контроллеров

app.Run();