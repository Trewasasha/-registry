# Микросервис аутентификации и пользователей (`Identity.Api`)

## 1. Назначение

`Identity.Api` (`src/Services/Identity/Identity.Api`) отвечает за аутентификацию сотрудников поликлиники, выпуск JWT-токенов доступа и администрирование учётных записей и ролей персонала.

## 2. База данных (`identity_db`)

Сервис использует изолированную базу данных PostgreSQL (`identity_db`, пользователь `identity_user`). При старте приложения автоматически применяются миграции EF Core (`MigrateDb()`) и выполняется инициализация справочника ролей и первичного администратора `admin` (`SeedDb()`).

### Схема таблиц

#### Таблица `role`

| Поле | Тип | Ограничения | Описание | 
| ----- | ----- | ----- | ----- | 
| `id` | `uuid` | PK | Уникальный идентификатор роли | 
| `name` | `varchar(100)` | Unique, Not Null | Системное имя роли (`Administrator`, `RegistryEmployee`, `ScheduleManager`, `Manager`) | 
| `description` | `varchar(255)` | Nullable | Описание роли | 

#### Таблица `user`

| Поле | Тип | Ограничения | Описание | 
| ----- | ----- | ----- | ----- | 
| `id` | `uuid` | PK | Уникальный идентификатор пользователя | 
| `username` | `varchar(50)` | Unique, Not Null | Логин (нормализуется в нижний регистр через `UsernameNormalizer`) | 
| `password_hash` | `varchar(255)` | Not Null | BCrypt-хеш пароля | 
| `role_id` | `uuid` | FK -> `role.id` (`ON DELETE RESTRICT`) | Идентификатор назначенной роли | 
| `is_active` | `boolean` | Default `true` | Признак активности учётной записи | 

## 3. Безопасность и бизнес-правила

* **Защита от брутфорса:** На эндпоинт входа (`POST /api/v1/auth/login`) действует Rate Limiter (`FixedWindowRateLimiter`): не более **10 запросов в минуту** с одного клиентского IP-адреса (учитывает `X-Forwarded-For` от Gateway). При превышении лимита возвращается `429 Too Many Requests` (`TOO_MANY_REQUESTS`).

* **Защита от перебора логинов (Timing Attack):** `PasswordHelper.VerifyPassword` выполняет проверку `BCrypt.Verify` против фиктивного хеша (`DummyHash`), даже если пользователь с указанным логином не найден в БД, выравнивая время ответа.

* **Параметры выпускаемого JWT (`TokenService`):**

  * Алгоритм подписи: `HMAC-SHA256`.

  * Время жизни: `15 минут` (настраивается через `JwtSetting:ExpiresInMinutes`).

  * Claims: `sub` (ID пользователя), `unique_name` (логин), `jti` (уникальный ID токена), `role` (название роли).

* **Защита от самоблокировки:** Администратор не может заблокировать собственную учётную запись или снять с себя роль `Administrator` (возвращается `400 Bad Request` с кодом `OPERATION_NOT_ALLOWED`).

* **Аудит действий:** Все операции создания пользователя, смены роли и блокировки/разблокировки логируются с указанием `ActorId` (ID администратора из JWT).

## 4. REST API эндпоинты

### Аутентификация (`/api/v1/auth`)

| Метод | Путь | Доступ | Описание | Коды ответа | 
| ----- | ----- | ----- | ----- | ----- | 
| `POST` | `/api/v1/auth/login` | Анонимный | Вход по логину и паролю (`LoginRequest`), выдача `LoginResponse` (токен, тип `Bearer`, срок действия, роль) | `200`, `400`, `401` (`INVALID_CREDENTIALS` / `ACCOUNT_BLOCKED`), `429` | 
| `GET` | `/api/v1/auth/me` | Авторизованный | Получение данных текущего пользователя из токена (`CurrentUserResponse`: `id`, `username`, `role`) | `200`, `401` | 

### Управление пользователями (`/api/v1/users`) — только `Administrator`

| Метод | Путь | Описание | Коды ответа | 
| ----- | ----- | ----- | ----- | 
| `GET` | `/api/v1/users` | Получение списка всех пользователей (`UserResponse[]`), отсортированного по логину | `200`, `401`, `403` | 
| `POST` | `/api/v1/users` | Создание пользователя (`CreateUserRequest`: `username` `[A-Za-z0-9._-]{3,50}`, `password` от 8 символов, `role` по умолчанию `RegistryEmployee`) | `201`, `400`, `409` (`USER_ALREADY_EXISTS`) | 
| `PUT` | `/api/v1/users/{id}/role` | Смена роли пользователя (`ChangeRoleRequest`) | `200`, `400`, `404` (`USER_NOT_FOUND`) | 
| `POST` | `/api/v1/users/{id}/block` | Блокировка учётной записи (`IsActive = false`) | `200`, `400`, `404` | 
| `POST` | `/api/v1/users/{id}/unblock` | Разблокировка учётной записи (`IsActive = true`) | `200`, `404` | 
