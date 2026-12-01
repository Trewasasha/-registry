# АС «Регистратура поликлиники»

Микросервисы: `Gateway` (единая точка входа), `Identity.Api` (вход, пользователи, роли), `Patients.Api` (реестр пациентов), общая библиотека `Registry.Contracts`.
Doctor/Schedule и Appointment сервисы пока не реализованы.

## Запуск в Docker
```bash
cd deploy
cp .env.example .env        # заполните пароли и JWT_KEY (openssl rand -base64 48)
docker compose down -v      # если раньше поднимали старую версию: имена БД изменились
docker compose up -d --build
```
Клиенты работают только через Gateway: `http://localhost:8080`.
Вход: `POST /api/v1/auth/login` (логин `admin`, пароль из `ADMIN_INITIAL_PASSWORD`).

## Локальная разработка
1. `docker compose up -d postgres` (из `deploy/`, пароли в `.env` должны совпадать с `appsettings.Development.json` — либо задайте свои строки подключения через `dotnet user-secrets`).
2. Запустите `Identity.Api` (порт 5096), `Patients.Api` (5273), `Gateway` (5025).
3. В `Development` администратор создаётся с паролем из `Seed:AdminPassword` (см. `appsettings.Development.json` — только для разработки).

## Права (RBAC)
| Ресурс | Роли |
| --- | --- |
| `/api/v1/users` | Administrator |
| `/api/v1/patients` — чтение | любой авторизованный |
| `/api/v1/patients` — запись | Administrator, RegistryEmployee |
