# Patients.Api — документация микросервиса

Микросервис управления пациентами (Patient Service) автоматизированной системы «Регистратура поликлиники».

## 1. Назначение

Patients.Api ведёт единый реестр пациентов поликлиники. Сервис отвечает за:

- регистрацию новых пациентов;
- просмотр карточки пациента;
- поиск пациентов по ФИО (частичное совпадение), номеру полиса ОМС и дате рождения;
- редактирование карточки пациента;
- «мягкое» удаление карточки (soft delete): данные не удаляются физически, а помечаются флагом `IsDeleted`, чтобы сохранить историю медицинских взаимодействий.

Другие сервисы (например, Appointment Service) обращаются к Patient Service через API Gateway, в частности для проверки существования пациента: `GET /api/v1/patients/{id}`.

Сервис реализует принцип *database per service*: у него собственная база данных `patients_db`.

## 2. Технологический стек

| Компонент | Технология |
| --- | --- |
| Платформа | .NET 10 (`net10.0`), ASP.NET Core Web API |
| ORM | Entity Framework Core 10 |
| СУБД | PostgreSQL (драйвер Npgsql.EntityFrameworkCore.PostgreSQL) |
| Документация API | Swagger / OpenAPI (Swashbuckle.AspNetCore) |
| Общие контракты | проект `Registry.Contracts` (общая библиотека решения) |

В проекте включены `Nullable` и `ImplicitUsings`.

## 3. Структура проекта

| Путь | Назначение |
| --- | --- |
| `Program.cs` | Настройка DI, обработки ошибок, Swagger, health check, маршрутизации |
| `Controllers/PatientsController.cs` | REST-контроллер, маршрут `api/v1/patients` |
| `Services/IPatientService.cs`, `PatientService.cs` | Бизнес-логика: создание, чтение, поиск, обновление, удаление |
| `DTO/` | Модели запросов и ответов: `CreatePatientRequest`, `UpdatePatientRequest`, `SearchPatientRequest`, `PatientResponse`, `ApiResponse<T>`, `ErrorDetail`, `ErrorCodes` |
| `Exceptions/` | `ApiException` и его наследники (`BadRequestException`, `NotFoundException`, `ConflictException`), `GlobalExceptionHandler` |
| `Data/` | `Patient` (сущность), `PatientsDbContext`, `DataExtension` (подключение БД и миграции), `Configurations/` (конфигурация сущностей EF Core), `Migrations/` |

## 4. Конфигурация и запуск

### 4.1. Требования

- .NET SDK 10;
- PostgreSQL;
- инструмент миграций: `dotnet tool install --global dotnet-ef` (нужен только для создания новых миграций).

### 4.2. Настройки (`appsettings.json`)

| Ключ | Описание |
| --- | --- |
| `ConnectionStrings:patientDb` | Строка подключения к PostgreSQL |
| `Logging:LogLevel` | Уровни логирования |
| `JwtSetting` | Параметры JWT (`Key`, `Issuer`, `Audience`, `ExpiresInMinutes`) |

Пример строки подключения для локальной разработки:

```
Host=localhost;Port=5433;Database=patients_db;Username=patients_user;Password=<пароль>
```

Значения секретов (пароль БД, ключ JWT) не должны храниться в репозитории. Для их передачи используйте `dotnet user-secrets` или переменные окружения: параметр `ConnectionStrings:patientDb` задаётся переменной `ConnectionStrings__patientDb`.

### 4.3. Запуск

```bash
dotnet restore
dotnet run --project Patients.Api
```

При старте приложение автоматически применяет миграции (`MigrateDb` вызывает `Database.Migrate()`), поэтому БД и таблицы создаются без ручных действий. Базу данных `patients_db` и пользователя необходимо создать заранее.

В режиме `Development` доступен Swagger UI: `/swagger`.

### 4.4. Создание новой миграции

```bash
dotnet ef migrations add <ИмяМиграции> --project Patients.Api
```

## 5. Формат ответов

Все ответы сервиса имеют единую структуру `ApiResponse<T>`. Тип содержимого: `application/json`, кодировка UTF-8. Имена полей в JSON записываются в `camelCase`.

Успешный ответ:

```json
{
  "success": true,
  "data": { },
  "errors": null
}
```

Ответ с ошибкой:

```json
{
  "success": false,
  "data": null,
  "errors": [
    {
      "code": "PATIENT_NOT_FOUND",
      "message": "Пациент с id 3fa85f64-5717-4562-b3fc-2c963f66afa6 не найден.",
      "field": null
    }
  ]
}
```

Поле `field` заполняется для ошибок валидации и содержит имя поля запроса.

## 6. REST API

Базовый путь: `/api/v1/patients`.

| Метод | Путь | Описание | Успех |
| --- | --- | --- | --- |
| POST | `/api/v1/patients` | Регистрация пациента | 201 |
| GET | `/api/v1/patients/{id}` | Получение пациента по идентификатору | 200 |
| GET | `/api/v1/patients` | Поиск пациентов | 200 |
| PUT | `/api/v1/patients/{id}` | Обновление карточки пациента | 200 |
| DELETE | `/api/v1/patients/{id}` | Мягкое удаление пациента | 204 |

### 6.1. Объект пациента (`PatientResponse`)

| Поле | Тип | Описание |
| --- | --- | --- |
| `id` | guid | Идентификатор пациента |
| `firstName` | string | Имя |
| `lastName` | string | Фамилия |
| `middleName` | string, необязательное | Отчество |
| `birthDate` | date (`yyyy-MM-dd`) | Дата рождения |
| `policeNumber` | string, необязательное | Номер полиса ОМС |
| `phoneNumber` | string | Телефон |

### 6.2. Регистрация пациента

`POST /api/v1/patients`

Тело запроса (`CreatePatientRequest`):

| Поле | Обязательное | Ограничения |
| --- | --- | --- |
| `firstName` | да | до 100 символов |
| `lastName` | да | до 100 символов |
| `middleName` | нет | до 100 символов |
| `birthDate` | да | формат `yyyy-MM-dd` |
| `policeNumber` | нет | до 32 символов |
| `phoneNumber` | да | до 20 символов |

Пример запроса:

```json
{
  "firstName": "Иван",
  "lastName": "Иванов",
  "middleName": "Иванович",
  "birthDate": "1990-05-20",
  "policeNumber": "1234567890123456",
  "phoneNumber": "+79001234567"
}
```

Пример ответа `201 Created` (заголовок `Location` указывает на `GET /api/v1/patients/{id}`):

```json
{
  "success": true,
  "data": {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "firstName": "Иван",
    "lastName": "Иванов",
    "middleName": "Иванович",
    "birthDate": "1990-05-20",
    "policeNumber": "1234567890123456",
    "phoneNumber": "+79001234567"
  },
  "errors": null
}
```

Возможные ошибки: 400 (`INVALID_REQUEST`), 409 (`PATIENT_ALREADY_EXISTS`).

### 6.3. Получение пациента

`GET /api/v1/patients/{id}`

Возвращает `PatientResponse` в поле `data`. Удалённые пациенты не возвращаются.

Возможные ошибки: 404 (`PATIENT_NOT_FOUND`).

### 6.4. Поиск пациентов

`GET /api/v1/patients`

Параметры query-строки:

| Параметр | Описание |
| --- | --- |
| `searchString` | Фамилия, имя и/или отчество. Каждое слово ищется как частичное совпадение без учёта регистра |
| `policeNumber` | Точное совпадение номера полиса |
| `birthDate` | Дата рождения, формат `yyyy-MM-dd` |

Нужно указать хотя бы один параметр. Если указано несколько, условия объединяются по «И». Результат отсортирован по фамилии, затем по имени. Если никого не найдено, возвращается `200` с пустым списком в `data`.

Пример: `GET /api/v1/patients?searchString=Иванов Иван&birthDate=1990-05-20`

Возможные ошибки: 400 (`INVALID_REQUEST`), если не указан ни один критерий.

### 6.5. Обновление пациента

`PUT /api/v1/patients/{id}`

Полная замена данных карточки. Тело запроса (`UpdatePatientRequest`) имеет те же поля и ограничения, что и при создании. Ответ: обновлённый `PatientResponse`.

Возможные ошибки: 400 (`INVALID_REQUEST`), 404 (`PATIENT_NOT_FOUND`), 409 (`PATIENT_ALREADY_EXISTS`, если новые данные совпадают с карточкой другого пациента).

### 6.6. Удаление пациента

`DELETE /api/v1/patients/{id}`

Устанавливает флаг `IsDeleted = true`. При успехе возвращается `204 No Content` без тела. Повторное удаление уже удалённой карточки также возвращает `204` (операция идемпотентна).

Возможные ошибки: 404 (`PATIENT_NOT_FOUND`), если пациента с таким идентификатором никогда не было.

## 7. Коды HTTP и коды ошибок

| HTTP | Код ошибки | Когда возникает |
| --- | --- | --- |
| 400 | `INVALID_REQUEST` | Ошибка валидации тела запроса или параметров, не указан критерий поиска |
| 404 | `PATIENT_NOT_FOUND` | Пациент не найден или удалён |
| 409 | `PATIENT_ALREADY_EXISTS` | Нарушена уникальность пациента (см. раздел 8) |
| 500 | `INTERNAL_ERROR` | Внутренняя ошибка сервиса |

Коды `INVALID_PATIENT`, `INVALID_PATIENT_ID`, `PATIENT_ALREADY_ACTIVE`, `PATIENT_NOT_ACTIVE`, `PATIENT_NOT_DELETED`, `PATIENT_DELETED` объявлены в `ErrorCodes` и зарезервированы для будущих операций (например, восстановления удалённого пациента).

Пример ответа `400` при ошибке валидации:

```json
{
  "success": false,
  "data": null,
  "errors": [
    {
      "code": "INVALID_REQUEST",
      "message": "The field FirstName must be a string with a maximum length of 100.",
      "field": "firstName"
    }
  ]
}
```

## 8. Бизнес-правила

**Защита от дубликатов.** Среди неудалённых пациентов проверяется уникальность:

1. Если номер полиса указан, пациент считается дубликатом при совпадении **только номера полиса**.
2. Если полис не указан, дубликатом считается совпадение комбинации **фамилия + имя + отчество + дата рождения**.

При обновлении карточки сам обновляемый пациент из проверки исключается.

**Мягкое удаление.** Удалённые пациенты не возвращаются при чтении и поиске, не могут быть обновлены и не участвуют в проверке дубликатов. Физически записи остаются в базе данных.

**Отчество и полис необязательны.** Это соответствует ТЗ: отчество указывается при наличии, а при отсутствии полиса работает проверка по ФИО и дате рождения.

## 9. Модель данных

База данных: `patients_db` (PostgreSQL). Сущность `Patient`:

| Поле | Тип в C# | Описание |
| --- | --- | --- |
| `Id` | `Guid` | Первичный ключ |
| `FirstName` | `string` | Имя |
| `LastName` | `string` | Фамилия |
| `MiddleName` | `string` | Отчество |
| `BirthDate` | `DateOnly` | Дата рождения |
| `PoliceNumber` | `string?` | Номер полиса ОМС |
| `PhoneNumber` | `string?` | Телефон |
| `IsDeleted` | `bool` | Признак мягкого удаления |
| `CreatedAt` | `DateTime` | Дата и время создания записи |

Ограничения и индексы задаются в `Data/Configurations/PatientConfiguration.cs`.

## 10. Обработка ошибок и логирование

- Бизнес-ошибки выбрасываются как наследники `ApiException` (`BadRequestException`, `NotFoundException`, `ConflictException`). Единый `GlobalExceptionHandler` преобразует их в ответ `ApiResponse` с нужным HTTP-статусом.
- Ошибки валидации модели (`[ApiController]`) также возвращаются в формате `ApiResponse` с кодом `INVALID_REQUEST` и именем поля в `field`.
- Любое непредвиденное исключение логируется с полным стеком вызовов (метод и путь запроса), а клиенту возвращается `500` с сообщением «Внутренняя ошибка сервиса.» без технических подробностей.
- В журналы не следует записывать персональные данные пациентов, пароли и токены.

## 11. Мониторинг и документация API

- Health check: `GET /health` (возвращает `Healthy` при работоспособном сервисе).
- Swagger UI: `/swagger` (только в окружении `Development`).

## 12. Безопасность

В проект подключён пакет `Microsoft.AspNetCore.Authentication.JwtBearer`, а в конфигурации есть раздел `JwtSetting`. В текущей версии `Program.cs` аутентификация и авторизация не включены, поэтому эндпоинты доступны без токена. По ТЗ доступ к данным пациентов должен быть ограничен, это запланированная доработка.
