# АС «Регистратура поликлиники» (`registry`)

## 1. Назначение и архитектура системы

**АС «Регистратура поликлиники»** — распределённая информационная система, построенная на базе микросервисной архитектуры и принципа **Database per Service** (изолированная база данных для каждого сервиса).

Система реализует единую точку входа для клиентских приложений через API Gateway, централизованную аутентификацию и ролевую модель доступа (RBAC) на основе JWT, а также стандартизированный формат REST API.

### Текущий состав решения (`registry.slnx`)
1. **`Gateway`** (`src/Gateway`) — единая точка входа (API Gateway / Reverse Proxy), первичная проверка JWT, маршрутизация и контроль таймаутов.
2. **`Identity.Api`** (`src/Services/Identity/Identity.Api`) — микросервис аутентификации, управления учётными записями персонала и ролями (БД `identity_db`).
3. **`Patients.Api`** (`src/Services/Patients.Api/Patients.Api`) — микросервис ведения реестра пациентов (БД `patient_db`).
4. **`Registry.Contracts`** (`src/Shared/Registry.Contracts`) — общая библиотека контрактов, моделей ответов/ошибок, глобального обработчика исключений, настроек JWT и проверок состояния (Health Checks).

> *Примечание: В инфраструктуре БД (`deploy/postgres/init/01-create-databases.sh` и PlantUML-схемах `docs/database/`) уже заложены базы `doctor_db` и `appointment_db` для будущих сервисов управления расписанием врачей и записью на приём, а также спроектирована схема аналитической БД `reports_db`.*

---

## 2. Технологический стек

| Слой / Компонент | Технология |
| --- | --- |
| Платформа и язык | .NET 10 (`net10.0`), C# (`Nullable` и `ImplicitUsings` включены) |
| Web-фреймворк | ASP.NET Core Web API |
| ORM и миграции | Entity Framework Core 10 (`Npgsql.EntityFrameworkCore.PostgreSQL`) |
| СУБД | PostgreSQL 16 (`postgres:16-alpine`) |
| Безопасность | JWT Bearer (`HMAC-SHA256`), хеширование паролей `BCrypt.Net`, Rate Limiting |
| Документация API | Swagger / OpenAPI (`Swashbuckle.AspNetCore`, в режиме `Development`) |
| Контейнеризация | Docker, Docker Compose |

---

## 3. Стандарты взаимодействия и контракты (`Registry.Contracts`)

Все микросервисы и шлюз используют единые правила из библиотеки `Registry.Contracts`:

### Единый формат ответа (`ApiResponse<T>`)
Любой ответ (включая ошибки валидации, `401`/`403` от middleware и `503` от шлюза) возвращается в формате `application/json` (camelCase):

```json
{
  "success": true,
  "data": { ... },
  "errors": null
}
```

При ошибке:

```json
{
  "success": false,
  "data": null,
  "errors": [
    {
      "code": "ERROR_CODE",
      "message": "Человекочитаемое описание ошибки",
      "field": "имяПоляИлиNull"
    }
  ]
}
```

### Ролевая модель доступа (RBAC — `RegistryRoles`)
В системе определены 4 базовые роли:
* `Administrator` — полный доступ: управление пользователями, ролями, настройками и справочниками.
* `RegistryEmployee` — сотрудник регистратуры: регистрация и редактирование карточек пациентов, запись на приём.
* `ScheduleManager` — управление расписанием врачей.
* `Manager` — руководитель: просмотр отчётов и статистики.

### Обработка исключений и отказоустойчивость (`GlobalExceptionHandler`)
* Бизнес-исключения (`BadRequestException` — 400, `UnauthorizedException` — 401, `NotFoundException` — 404, `ConflictException` — 409) автоматически преобразуются в `ApiResponse`.
* Сбои БД и сетевых зависимостей (`DbException { IsTransient: true }`, `SocketException`, `TimeoutException`, `HttpRequestException`) возвращаются клиенту как `503 Service Unavailable` (`SERVICE_UNAVAILABLE`).
* Непредвиденные ошибки возвращаются как `500 Internal Server Error` (`INTERNAL_ERROR`) без утечки стектрейсов и внутренних деталей.
* Каждый сервис предоставляет эндпоинт `GET /health` для проверки состояния подключения к своей БД (`DbHealthCheck<TContext>`).

---

## 4. Развёртывание и конфигурация

### Запуск через Docker Compose (`deploy/docker-compose.yml`)

1. Скопируйте шаблон переменных окружения и заполните секреты:
   ```bash
   cd deploy
   cp .env.example .env
   ```
   Обязательные параметры в `.env`:
   * `POSTGRES_ADMIN_USER`, `POSTGRES_ADMIN_PASSWORD` — учётные данные суперпользователя PostgreSQL.
   * `IDENTITY_DB_USER` / `IDENTITY_DB_PASSWORD`, `PATIENT_DB_USER` / `PATIENT_DB_PASSWORD` (а также `DOCTOR_DB_*`, `APPOINTMENT_DB_*`) — изолированные пользователи БД.
   * `JWT_KEY` — секретный ключ подписи JWT (не менее 32 символов, например: `openssl rand -base64 48`).
   * `ADMIN_INITIAL_PASSWORD` — начальный пароль администратора `admin` (не менее 8 символов).

2. Запустите инфраструктуру и сервисы:
   ```bash
   docker compose up -d --build
   ```

### Сетевая изоляция и инициализация БД
* Наружу (на хост) публикуется только порт `Gateway` (`8080` по умолчанию).
* PostgreSQL (`127.0.0.1:5433`) и `Identity.Api` (`127.0.0.1:5001`) привязаны только к локальному интерфейсу для отладки, а `Patients.Api` доступен исключительно во внутренней bridge-сети `backend`.
* При первом запуске контейнера БД скрипт `deploy/postgres/init/01-create-databases.sh` автоматически создаёт базы `identity_db`, `patient_db`, `doctor_db`, `appointment_db`, назначает владельцев и отзывает права `CONNECT` у `PUBLIC`.