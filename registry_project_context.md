# Контекст проекта «Регистратура поликлиники»

Дата: 12.12.2026

Используй этот документ как вводные данные для продолжения разработки. Общение веди на русском языке. Пользователь предпочитает конкретные пошаговые инструкции, объяснения и проверку присланного кода. Если он просит готовый файл — предоставляй полный код, согласованный с архитектурой проекта.

---

## 1. Общая информация

**Проект:** распределённая АС «Регистратура поликлиники».

**Технологии:**
- .NET 10 / ASP.NET Core Web API
- EF Core 10 + Npgsql
- PostgreSQL 16
- JWT-аутентификация и авторизация
- Docker Compose
- JetBrains Rider на macOS

**Репозиторий:** `/Users/vazhenin/Project/registry`

**Решение:** `registry.slnx`

**Docker Compose:** `deploy/docker-compose.yml`

Микросервисы:
- Gateway — порт 8080
- Identity.Api — порт 5001
- Patients.Api
- Doctors.Api
- Appointment.Api — в разработке
- Report Service — планируется
- Registry.Contracts — общая библиотека

Базы данных:
- `identity_db` / `identity_user`
- `patient_db` / `patient_user`
- `doctor_db` / `doctor_user`
- `appointment_db` / `appointment_user`

PostgreSQL:
- с хоста: `localhost:5433`
- внутри контейнеров: `5432`

## 2. Инфраструктура и общие соглашения

В `Registry.Contracts` уже есть:
- `ApiResponse<T>`: `{ success, data, errors:[{code,message,field}] }`, camelCase.
- `BadRequestException`
- `NotFoundException`
- `ConflictException`
- `UnauthorizedException`
- `ServiceUnavailableException`
- `GlobalExceptionHandler`
- `ErrorCodes`
- `RegistryRoles`
- `ClaimsExtensions.GetUserId()` — читает claim `sub`.
- `AddRegistryApi()`
- `AddRegistryJwtAuth(configuration)`
- `AddRegistryDbHealthCheck<TContext>()`

Роли:
- `Administrator`
- `AdministratorOrRegistry`
- `AdministratorOrScheduleManager`

JWT:
- `JwtSetting:Key` — секрет не менее 32 символов.
- Issuer: `RegistryIdentityService`.
- Audience: `RegistryApiClient`.
- HMAC-SHA256.
- Срок действия: 15 минут.
- `MapInboundClaims=false`.
- Роль хранится в claim `role`.

Часовой пояс клиники — Омск (UTC+6). В Doctors.Api используется `IClinicClock`.

### Docker и запуск

Запускать Compose из папки `deploy`:

```bash
docker compose down
docker compose up -d --build
```

Не использовать Rider Compose для штатного запуска: override может переводить окружение в Development, и Gateway может обращаться к localhost вместо имён контейнеров.

Пересборка одного сервиса:

```bash
docker compose up -d --build doctors-api
```

После изменения настроек Gateway:

```bash
docker compose up -d --build gateway
```

Пароли и JWT key хранятся в `deploy/.env`, их нельзя коммитить.

Для локального `dotnet ef` использовать User Secrets: `deploy/.env` автоматически не загружается.

Миграции создавать из каталога проекта:

```bash
dotnet ef migrations add MigrationName
```

В Rider переменная `@host` действует только в своём `.http` файле.

Gateway не переписывает `Location` header внутреннего сервиса.

---

## 3. Doctors.Api

Doctors.Api функционально готов и проверен.

Реализовано:
- специальности;
- врачи;
- расписание;
- генерация слотов;
- ручная корректировка;
- фоновое закрытие прошедших слотов.

Enum-ы хранятся в PostgreSQL численно:

```csharp
public enum DoctorStatus
{
    Active = 0,
    OnVacation = 1,
    Dismissed = 2
}

public enum SlotStatus
{
    Available = 0,
    Booked = 1,
    Blocked = 2,
    Closed = 3
}
```

### Основные маршруты расписания

- `GET /api/v1/schedule/slots/{slotId}`
- `POST /api/v1/schedule/slots/{slotId}/book`
- `POST /api/v1/schedule/slots/{slotId}/release`
- `GET /api/v1/schedule/available`
- `GET /api/v1/schedule/slots`
- `POST /api/v1/schedule/close-past`

Также есть генерация, добавление, изменение, блокировка, разблокировка и удаление слотов.

Роли:
- book/release — `RegistryRoles.AdministratorOrRegistry`
- close-past — `RegistryRoles.Administrator`
- управление расписанием — `RegistryRoles.AdministratorOrScheduleManager`

### DTO пациентов

`GET /api/v1/patients/{id}` возвращает `ApiResponse<PatientResponse>`.

```csharp
public record PatientResponse(
    Guid Id,
    string LastName,
    string FirstName,
    string? MiddleName,
    DateOnly BirthDate,
    string? Phone,
    string? PolicyNumber);
```

### DTO врачей

`GET /api/v1/doctors/{id}` возвращает `ApiResponse<DoctorResponse>`.

```csharp
public record DoctorResponse(
    Guid Id,
    string LastName,
    string FirstName,
    string? MiddleName,
    Guid? SpecialtyId,
    string SpecialtyName,
    string? Cabinet,
    DoctorStatus Status);
```

### DTO слотов

```csharp
public record TimeSlotResponse(
    Guid Id,
    Guid DoctorId,
    DateTime StartsAt,
    int DurationMinutes,
    SlotStatus Status);
```

### CloseSlotAsync

Пользователь добавил в `IScheduleService`:

```csharp
Task<TimeSlotResponse> CloseSlotAsync(
    Guid slotId,
    CancellationToken cancellationToken);
```

В `ScheduleController` уже присутствует endpoint:

```csharp
[HttpPost("slots/{slotId:guid}/close")]
[Authorize(Roles = RegistryRoles.AdministratorOrRegistry)]
[ProducesResponseType(StatusCodes.Status200OK)]
[ProducesResponseType(StatusCodes.Status404NotFound)]
[ProducesResponseType(StatusCodes.Status409Conflict)]
public async Task<IActionResult> CloseSlot(
    Guid slotId,
    CancellationToken cancellationToken)
{
    var slot = await scheduleService.CloseSlotAsync(
        slotId,
        cancellationToken);

    return Ok(ApiResponse<TimeSlotResponse>.Ok(slot));
}
```

**Не добавлять endpoint повторно.**

Реализация метода в `ScheduleService.cs` ранее была заглушкой `throw new NotImplementedException();`. Пользователю был предложен следующий код, но подтверждения успешной сборки пока нет:

```csharp
public async Task<TimeSlotResponse> CloseSlotAsync(
    Guid slotId,
    CancellationToken cancellationToken)
{
    var affected = await db.TimeSlots
        .Where(ts => ts.Id == slotId && ts.Status == SlotStatus.Booked)
        .ExecuteUpdateAsync(
            s => s.SetProperty(ts => ts.Status, SlotStatus.Closed),
            cancellationToken);

    if (affected > 0)
    {
        logger.LogInformation(
            "Занятый слот {SlotId} закрыт",
            slotId);

        return await GetSlotAsync(slotId, cancellationToken);
    }

    var currentStatus = await db.TimeSlots
        .AsNoTracking()
        .Where(ts => ts.Id == slotId)
        .Select(ts => (SlotStatus?)ts.Status)
        .FirstOrDefaultAsync(cancellationToken);

    if (currentStatus is null)
        throw SlotNotFound(slotId);

    // Повторное закрытие считается успешным.
    if (currentStatus == SlotStatus.Closed)
        return await GetSlotAsync(slotId, cancellationToken);

    throw new ConflictException(
        ErrorCodes.SlotNotAvailable,
        "Закрыть можно только занятый слот.");
}
```

Ожидаемое поведение:
- `Booked` → `Closed`
- `Closed` → повторный вызов успешен
- `Available` / `Blocked` → 409 Conflict
- отсутствующий слот → 404 Not Found

`ReleaseSlotAsync` уже учитывает время и статус врача:
- если время приёма уже наступило — слот закрывается;
- если врач не активен — слот блокируется;
- иначе слот становится Available.

---

## 4. Appointment.Api — модель данных

База данных: `appointment_db`.

Таблица `appointment`:
- `id uuid`
- `patient_id uuid`
- `doctor_id uuid`
- `slot_id uuid`
- `starts_at timestamp`
- `status integer`
- `cancellation_reason varchar(100)`
- `cancelled_by integer`
- `created_at timestamp NOT NULL DEFAULT now()`
- `created_by uuid`
- `updated_at timestamp`
- `updated_by uuid`
- `rescheduled_from_id uuid REFERENCES appointment(id)`

`patient_id`, `doctor_id`, `slot_id` — логические межсервисные ссылки, не FK.

Пользователь явно выбрал хранение enum-ов в БД в виде integer. Не переводить их на varchar без обсуждения.

```csharp
public enum AppointmentStatus
{
    Pending = 0,
    Confirmed = 1,
    Completed = 2,
    Cancelled = 3,
    NoShow = 4,
    Rescheduled = 5
}

public enum CancelInitiator
{
    Patient = 0,
    Clinic = 1,
    Doctor = 2
}
```

В JSON Appointment.Api enum-ы сериализуются строками:

```csharp
new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)
```

В PostgreSQL остаются числовыми.

### Ограничения БД

Активные статусы:
- Pending
- Confirmed

Уникальный частичный индекс:

```sql
CREATE UNIQUE INDEX ux_appointment_active_slot
ON appointment(slot_id)
WHERE status IN (0, 1);
```

Ограничение статусов:

```sql
status IN (0, 1, 2, 3, 4, 5)
```

Ограничение отмены:

```sql
(
    status = 3
    AND cancelled_by IN (0, 1, 2)
)
OR
(
    status <> 3
    AND cancelled_by IS NULL
    AND cancellation_reason IS NULL
)
```

Индексы:
- `slot_id`
- `(doctor_id, starts_at)`
- `(patient_id, starts_at)`
- `created_by`
- `updated_by`

`rescheduled_from_id` — self-reference с `DeleteBehavior.Restrict`.

---

## 5. Бизнес-правила Appointment.Api

### Создание записи

1. Проверить пациента через `GET /api/v1/patients/{id}`.
2. Получить слот через `GET /api/v1/schedule/slots/{id}`.
3. Убедиться, что слот Available.
4. Получить врача через `GET /api/v1/doctors/{id}`.
5. Забронировать слот через `POST .../book`.
6. Сохранить Appointment со статусом Pending.
7. Если сохранение БД не удалось после бронирования — вызвать компенсирующий `POST .../release`.

Уникальный индекс защищает от двойного бронирования.

Согласованность:
- Booked ↔ одна активная запись.
- Available ↔ нет активной записи.

### События и статусы

| Операция | Статус записи | Статус слота |
|---|---|---|
| Создание | Pending | Booked |
| Подтверждение | Confirmed | Booked |
| Отмена | Cancelled | Available/Blocked/Closed согласно Doctors.Api |
| Перенос | старая Rescheduled, новая Pending | старый освобождён, новый Booked |
| Завершение | Completed | Closed |
| Неявка | NoShow | Closed |

Предварительно согласованные права:
- создание, перенос, отмена, изменение статуса — `AdministratorOrRegistry`;
- чтение — любой авторизованный пользователь.

Переходы:
- Pending → Confirmed / Cancelled / Rescheduled
- Confirmed → Completed / NoShow / Cancelled / Rescheduled
- остальные статусы конечные.

Дополнительные правила:
- отменять можно только будущую запись;
- Completed и NoShow устанавливать не раньше начала приёма;
- `CreatedBy` и `UpdatedBy` брать из claim `sub`;
- межсервисный таймаут — 10 секунд.

Важно: внешние вызовы и локальная БД не образуют единую распределённую транзакцию. Нужны компенсации и обработка частичных сбоев.

---

## 6. Уже созданные файлы Appointment.Api

### Program.cs

```csharp
using System.Text.Json;
using System.Text.Json.Serialization;
using Appointment.Api.Data;
using Registry.Contracts.Hosting;

var builder = WebApplication.CreateBuilder(args);

builder.AddAppointmentDb();

builder.Services.AddRegistryApi()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
    });

builder.Services.AddRegistryJwtAuth(builder.Configuration);
builder.Services.AddRegistryDbHealthCheck<AppointmentDbContext>();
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
```

### Регистрация HttpClient

Пользователь ранее показывал:

```csharp
builder.Services.AddHttpClient<PatientsClient>(client =>
{
    var baseUrl = builder.Configuration["Services:Patients:BaseUrl"]
        ?? throw new InvalidOperationException("Не задан адрес Patients.Api.");

    client.BaseAddress = new Uri(baseUrl);
    client.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services.AddHttpClient<DoctorsClient>(client =>
{
    var baseUrl = builder.Configuration["Services:Doctors:BaseUrl"]
        ?? throw new InvalidOperationException("Не задан адрес Doctors.Api.");

    client.BaseAddress = new Uri(baseUrl);
    client.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services.AddHttpClient<ScheduleClient>(client =>
{
    var baseUrl = builder.Configuration["Services:Doctors:BaseUrl"]
        ?? throw new InvalidOperationException("Не задан адрес Doctors.Api.");

    client.BaseAddress = new Uri(baseUrl);
    client.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services.AddScoped<IAppointmentService, AppointmentService>();
```

`appsettings.json`:

```json
"JwtSetting": {
  "Issuer": "RegistryIdentityService",
  "Audience": "RegistryApiClient",
  "ExpiresInMinutes": 15
},
"Services": {
  "Patients": {
    "BaseUrl": "http://patients-api:8080"
  },
  "Doctors": {
    "BaseUrl": "http://doctors-api:8080"
  }
}
```

### DTO/CreateAppointmentRequest.cs

```csharp
using System.ComponentModel.DataAnnotations;
using Registry.Contracts.Appointments;

namespace Appointment.Api.DTO;

public record CreateAppointmentRequest(
    [Required] Guid? PatientId,
    [Required] Guid? SlotId);

public record RescheduleRequest(
    [Required] Guid? NewSlotId);

public record CancelRequest(
    [Required] CancelInitiator? CancelledBy,
    [MaxLength(100)] string? Reason);

public record AppointmentResponse(
    Guid Id,
    Guid PatientId,
    Guid DoctorId,
    Guid SlotId,
    DateTime StartsAt,
    AppointmentStatus Status,
    string? CancellationReason,
    CancelInitiator? CancelledBy,
    DateTime CreatedAt,
    Guid CreatedBy,
    DateTime? UpdatedAt,
    Guid? UpdatedBy,
    Guid? RescheduledFromId);

public class AppointmentSearchParams
{
    public Guid? DoctorId { get; set; }
    public Guid? PatientId { get; set; }
    public AppointmentStatus? Status { get; set; }
    public DateOnly? DateFrom { get; set; }
    public DateOnly? DateTo { get; set; }

    [Range(1, 100000)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;
}
```

### DTO для межсервисных ответов

`PatientDto.cs`:

```csharp
namespace Appointment.Api.DTO;

public record PatientDto(
    Guid Id,
    string LastName,
    string FirstName,
    string? MiddleName,
    DateOnly BirthDate,
    string? Phone,
    string? PolicyNumber);
```

`DoctorDto.cs`:

```csharp
namespace Appointment.Api.DTO;

public record DoctorDto(
    Guid Id,
    string LastName,
    string FirstName,
    string? MiddleName,
    Guid? SpecialtyId,
    string SpecialtyName,
    string? Cabinet,
    DoctorStatus Status);

public enum DoctorStatus
{
    Active = 0,
    OnVacation = 1,
    Dismissed = 2
}
```

`TimeSlotDto.cs`:

```csharp
namespace Appointment.Api.DTO;

public record TimeSlotDto(
    Guid Id,
    Guid DoctorId,
    DateTime StartsAt,
    int DurationMinutes,
    SlotStatus Status);

public enum SlotStatus
{
    Available = 0,
    Booked = 1,
    Blocked = 2,
    Closed = 3
}
```

### Data/Appointment.cs

```csharp
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Registry.Contracts.Appointments;

namespace Appointment.Api.Data;

[Table("appointment")]
[Index(nameof(SlotId), Name = "ix_appointment_slot")]
[Index(nameof(DoctorId), nameof(StartsAt), Name = "ix_appointment_doctor")]
[Index(nameof(PatientId), nameof(StartsAt), Name = "ix_appointment_patient")]
[Index(nameof(CreatedBy), Name = "ix_appointment_created_by")]
[Index(nameof(UpdatedBy), Name = "ix_appointment_updated_by")]
public class Appointment
{
    [Column("id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Column("patient_id")]
    public Guid PatientId { get; set; }

    [Column("doctor_id")]
    public Guid DoctorId { get; set; }

    [Column("slot_id")]
    public Guid SlotId { get; set; }

    [Column("starts_at", TypeName = "timestamp")]
    public DateTime StartsAt { get; set; }

    [Column("status")]
    public AppointmentStatus Status { get; set; }

    [Column("cancellation_reason"), MaxLength(100)]
    public string? CancellationReason { get; set; }

    [Column("cancelled_by")]
    public CancelInitiator? CancelledBy { get; set; }

    [Column("created_at", TypeName = "timestamp")]
    public DateTime CreatedAt { get; set; }

    [Column("created_by")]
    public Guid CreatedBy { get; set; }

    [Column("updated_at", TypeName = "timestamp")]
    public DateTime? UpdatedAt { get; set; }

    [Column("updated_by")]
    public Guid? UpdatedBy { get; set; }

    [Column("rescheduled_from_id")]
    public Guid? RescheduledFromId { get; set; }

    [ForeignKey(nameof(RescheduledFromId))]
    public Appointment? RescheduledFrom { get; set; }
}
```

### Data/AppointmentDbContext.cs

```csharp
using Microsoft.EntityFrameworkCore;
using Registry.Contracts.Appointments;

namespace Appointment.Api.Data;

public class AppointmentDbContext(
    DbContextOptions<AppointmentDbContext> options)
    : DbContext(options)
{
    public DbSet<Appointment> Appointments => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Appointment>(entity =>
        {
            entity.Property(a => a.Id)
                .HasDefaultValueSql("gen_random_uuid()");

            entity.Property(a => a.CreatedAt)
                .HasDefaultValueSql("now()");

            entity.HasOne(a => a.RescheduledFrom)
                .WithMany()
                .HasForeignKey(a => a.RescheduledFromId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(a => a.SlotId)
                .IsUnique()
                .HasFilter("status IN (0, 1)")
                .HasDatabaseName("ux_appointment_active_slot");

            entity.ToTable(table =>
            {
                table.HasCheckConstraint(
                    "ck_appointment_status",
                    "status IN (0, 1, 2, 3, 4, 5)");

                table.HasCheckConstraint("ck_appointment_cancel", """
                    (
                        status = 3
                        AND cancelled_by IN (0, 1, 2)
                    )
                    OR
                    (
                        status <> 3
                        AND cancelled_by IS NULL
                        AND cancellation_reason IS NULL
                    )
                    """);
            });
        });
    }
}
```

### Clients

`PatientsClient.GetPatientAsync(Guid patientId, string accessToken, CancellationToken)`:
- GET `/api/v1/patients/{patientId}`;
- передаёт Bearer token;
- десериализует `ApiResponse<PatientDto>`;
- 404 → `NotFoundException(ErrorCodes.PatientNotFound, ...)`;
- прочие ошибки → `ServiceUnavailableException`;
- обрабатывает сетевые ошибки и timeout.

`DoctorsClient.GetDoctorAsync(Guid doctorId, string accessToken, CancellationToken)`:
- GET `/api/v1/doctors/{doctorId}`;
- передаёт Bearer token;
- десериализует `ApiResponse<DoctorDto>`;
- 404 → `NotFoundException(ErrorCodes.DoctorNotFound, ...)`;
- прочие ошибки → `ServiceUnavailableException`;
- обрабатывает сетевые ошибки и timeout.

`ScheduleClient.cs`:
- `GetSlotAsync(...)`
- `BookSlotAsync(...)`
- `ReleaseSlotAsync(...)`
- приватный `SendAsync(...)`
- передаёт Bearer token;
- использует `JsonStringEnumConverter(JsonNamingPolicy.CamelCase)`;
- десериализует `ApiResponse<TimeSlotDto>`;
- 404 → `SlotNotFound`;
- 409 → `SlotNotAvailable`;
- прочие ошибки → `ServiceUnavailableException`;
- обрабатывает сетевые ошибки и timeout.

Нужно добавить в `ScheduleClient`:

```csharp
public Task<TimeSlotDto> CloseSlotAsync(
    Guid slotId,
    string accessToken,
    CancellationToken cancellationToken = default)
{
    return SendAsync(
        HttpMethod.Post,
        $"api/v1/schedule/slots/{slotId}/close",
        accessToken,
        cancellationToken);
}
```

Пока нет подтверждения, что этот метод добавлен и проверен.

---

## 7. Состояние AppointmentService

`AppointmentService` и `IAppointmentService` уже существуют.

Минимальный `CreateAsync` ранее собирался:
- проверяет пациента;
- получает слот;
- получает врача;
- бронирует слот;
- сохраняет Appointment со статусом Pending;
- при ошибке сохранения пытается вызвать ReleaseSlotAsync;
- возвращает AppointmentResponse.

Текущий primary constructor сервиса:

```csharp
public class AppointmentService(
    AppointmentDbContext dbContext,
    PatientsClient patientsClient,
    DoctorsClient doctorsClient,
    ScheduleClient scheduleClient) : IAppointmentService
```

`IAppointmentService` уже существует и пока содержит `CreateAsync`.

Не создавать дублирующие классы или интерфейсы — расширять существующие файлы.

## 8. Что пользователь хочет реализовать

Полноценный `IAppointmentService` и `AppointmentService` со следующими методами:

1. `CreateAsync`
2. `GetByIdAsync`
3. `GetAllAsync`
4. `GetByPatientAsync`
5. `GetByDoctorAsync`
6. `ConfirmAsync`
7. `CancelAsync`
8. `RescheduleAsync`
9. `CompleteAsync`
10. `MarkNoShowAsync`

Для дальнейшей работы особенно нужны актуальные версии:
- `Services/IAppointmentService.cs`
- `Services/AppointmentService.cs`
- `Controllers/AppointmentsController.cs`, если уже создан
- `Program.cs`

Также сверить при необходимости:
- `Data/Appointment.cs`
- `Data/AppointmentDbContext.cs`
- DTO
- `ScheduleClient.cs`

Пользователь уже присылал:
- полный `ScheduleController` — endpoint close уже присутствует;
- `DoctorsClient`;
- `PatientsClient.cs`;
- `ScheduleClient.cs`.

Не заставлять повторно присылать известные файлы без необходимости.

## 9. Важные технические детали реализации

### CreateAsync

- Получить access token из текущего HTTP контекста.
- Получить user ID из claim `sub`.
- Проверить, как сейчас реализован доступ к HttpContext и токену. Не предполагать автоматически, что `IHttpContextAccessor` уже зарегистрирован.
- Порядок: проверить пациента → получить слот → проверить Available → получить врача → забронировать слот → сохранить Appointment.
- При ошибке БД после бронирования — компенсация ReleaseSlotAsync.
- Уникальный индекс может дать конфликт при параллельном бронировании.

### CancelAsync

- Только Pending/Confirmed.
- Только будущая запись.
- Вызвать ReleaseSlotAsync.
- Заполнить CancelledBy и CancellationReason только при статусе Cancelled, иначе нарушится check constraint.
- Если сохранение в БД после release упало, компенсация должна учитывать, что ReleaseSlot мог вернуть Available, Blocked или Closed.
- DTO принимает CancelledBy от клиента. Не доверять инициатору без проверки прав и бизнес-правил.

### RescheduleAsync

- Старая запись → Rescheduled.
- Создать новую Pending с `RescheduledFromId=old.Id`.
- Забронировать новый слот.
- Освободить старый слот.
- Внешние действия и локальная БД не атомарны. Нужны продуманный порядок и компенсации.

### CompleteAsync / MarkNoShowAsync

- Только Confirmed.
- Не раньше начала записи.
- Вызвать `ScheduleClient.CloseSlotAsync`.
- Затем изменить статус записи на Completed или NoShow.
- Слот должен стать Closed.
- Если сохранение в БД упало после закрытия внешнего слота, нельзя просто вызывать ReleaseSlot: закрытый слот — исторический статус. Нужна стратегия повторной операции или восстановления.

### Чтение и пагинация

`GetAllAsync` фильтрует:
- DoctorId
- PatientId
- Status
- DateFrom
- DateTo

Сортировка по StartsAt, пагинация.

Если нужен `PagedResult<T>`, создать явный DTO с:
- Items
- Page
- PageSize
- TotalCount
- TotalPages

`GetByPatientAsync` и `GetByDoctorAsync` можно реализ