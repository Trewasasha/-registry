# Doctors.Api: справочник специальностей, врачи и расписание

Микросервис «Doctor Service» и «Schedule Service» АС «Регистратура поликлиники».
База данных: `doctor_db` (таблицы `specialty`, `doctor`, `time_slot`).

Все запросы клиентов идут через API Gateway: `http://localhost:8080`.
Прямой доступ к сервису извне не предусмотрен.

---

## 1. Общие правила

### 1.1. Формат ответа

Все ответы в формате `ApiResponse<T>`, поля в camelCase:

```json
{
  "success": true,
  "data": { ... },
  "errors": null
}
```

При ошибке `success = false`, `data = null`, `errors` содержит список:

```json
{
  "success": false,
  "data": null,
  "errors": [
    { "code": "DOCTOR_NOT_FOUND", "message": "Врач с id ... не найден.", "field": null }
  ]
}
```

Поле `field` заполняется, если ошибка относится к конкретному полю запроса.

### 1.2. Авторизация

- Нужен заголовок `Authorization: Bearer <JWT>`. Токен выдаёт Identity.Api (`POST /api/v1/auth/login`), действует 15 минут.
- Без токена или с недействительным токеном Gateway возвращает `401`.
- Роль проверяется в самом сервисе. Если роли недостаточно, возвращается `403` с кодом `FORBIDDEN`.

| Обозначение в таблицах | Роли |
|---|---|
| Любой авторизованный | `Administrator`, `RegistryEmployee`, `ScheduleManager`, `Manager` |
| `Admin` | `Administrator` |
| `Admin/SM` | `Administrator`, `ScheduleManager` |
| `Admin/Reg` | `Administrator`, `RegistryEmployee` |

### 1.3. Значения перечислений

Статусы передаются и возвращаются строками в camelCase. Числа в запросах отклоняются.

| Перечисление | Значения |
|---|---|
| Статус врача `DoctorStatus` | `active`, `onVacation`, `dismissed` |
| Статус слота `SlotStatus` | `available`, `booked`, `blocked`, `closed` |

В БД статусы хранятся числами (`DoctorStatus`: 0 Active, 1 OnVacation, 2 Dismissed; `SlotStatus`: 0 Available, 1 Booked, 2 Blocked, 3 Closed). Порядок менять нельзя.

### 1.4. Дата и время

- Время слотов — **местное время поликлиники** (часовой пояс `Asia/Omsk`, UTC+6), без смещения.
- В запросах пишите `2027-01-05T12:30:00`. Значения с `Z` или смещением (`+06:00`) отклоняются с `400 INVALID_REQUEST`.
- Часовой пояс задаётся настройкой `Clinic:TimeZone` (по умолчанию `Asia/Omsk`).
- Даты без времени (`date`, `dateFrom`, `dateTo`) — формат `YYYY-MM-DD`.

### 1.5. Пагинация

Для списков врачей:

- `page` — номер страницы, по умолчанию `1`, допустимо от `1` до `100000`.
- `pageSize` — размер страницы, по умолчанию `20`, допустимо от `1` до `100`.
- Общее количество записей возвращается в заголовке ответа `X-Total-Count`, а не в теле.

### 1.6. Коды ошибок

| Код HTTP | Код ошибки | Когда |
|---|---|---|
| 400 | `INVALID_REQUEST` | Ошибка валидации полей или неверный формат времени |
| 400 | `SLOT_IN_PAST` | Слот или его начало в прошлом |
| 401 | — | Нет токена или токен недействителен (отвечает Gateway) |
| 403 | `FORBIDDEN` | Роль не позволяет выполнить операцию |
| 404 | `DOCTOR_NOT_FOUND` | Врач не найден |
| 404 | `SPECIALTY_NOT_FOUND` | Специальность не найдена |
| 404 | `SLOT_NOT_FOUND` | Слот не найден |
| 409 | `SPECIALTY_ALREADY_EXISTS` | Специальность с таким названием уже есть (без учёта регистра и лишних пробелов) |
| 409 | `SPECIALTY_IN_USE` | Нельзя удалить специальность, к которой привязаны врачи |
| 409 | `SLOT_OVERLAP` | Интервал пересекается с другим слотом этого врача |
| 409 | `SLOT_NOT_AVAILABLE` | Слот в статусе, который не позволяет операцию |
| 409 | `INVALID_REQUEST` | Врач уволен, и на него нельзя создавать расписание |

Конкретные случаи для каждого эндпоинта перечислены ниже.

---

## 2. Специальности: `/api/v1/specialties`

Названия специальностей уникальны без учёта регистра. Пробелы в начале и конце обрезаются, двойные пробелы внутри схлопываются.

### 2.1. Список специальностей

`GET /api/v1/specialties`

- Доступ: любой авторизованный.
- Ответ `200`: массив `SpecialtyResponse`, отсортирован по названию.

### 2.2. Специальность по id

`GET /api/v1/specialties/{id}`

- Доступ: любой авторизованный.
- Ответ `200`: `SpecialtyResponse`.
- Ошибки: `404 SPECIALTY_NOT_FOUND`.

### 2.3. Создание специальности

`POST /api/v1/specialties`

- Доступ: `Admin`.
- Тело:
  ```json
  { "name": "Терапевт" }
  ```
- Ответ `201`: `SpecialtyResponse`, заголовок `Location`.
- Ошибки: `400 INVALID_REQUEST` (пустое название), `409 SPECIALTY_ALREADY_EXISTS`, `403`.

### 2.4. Изменение специальности

`PUT /api/v1/specialties/{id}`

- Доступ: `Admin`.
- Тело: как при создании.
- Ответ `200`: `SpecialtyResponse`.
- Своё же название в другом регистре не считается дублем.
- Ошибки: `400`, `404 SPECIALTY_NOT_FOUND`, `409 SPECIALTY_ALREADY_EXISTS`, `403`.

### 2.5. Удаление специальности

`DELETE /api/v1/specialties/{id}`

- Доступ: `Admin`.
- Ответ `204` без тела.
- Ошибки: `404 SPECIALTY_NOT_FOUND`, `409 SPECIALTY_IN_USE` (есть врачи этой специальности), `403`.

### 2.6. Модель ответа `SpecialtyResponse`

```json
{ "id": "6ba49ea7-e4de-49c6-8569-26ccd0b13101", "name": "Терапевт" }
```

---

## 3. Врачи: `/api/v1/doctors`

### 3.1. Правила

- Врачей не удаляют физически, только меняют статус. Уволенный врач (`dismissed`) остаётся в справочнике.
- Одинаковые ФИО допускаются: проверки дубликатов нет (решение по ТЗ).
- При создании врач всегда получает статус `active`. В запросе статуса нет, менять его можно только через `PATCH .../status`.
- Фамилия и имя обязательны, максимум 100 символов. Отчество — до 100 символов. Кабинет — до 20 символов.
- Пробелы нормализуются. Отчество и кабинет из одних пробелов сохраняются как `null`.

### 3.2. Получение врача

`GET /api/v1/doctors/{id}`

- Доступ: любой авторизованный.
- Ответ `200`: `DoctorResponse`.
- Ошибки: `404 DOCTOR_NOT_FOUND`.

### 3.3. Поиск врачей

`GET /api/v1/doctors?lastName=&specialtyId=&status=&page=&pageSize=`

- Доступ: любой авторизованный.
- Фильтры (все необязательные):
  - `lastName` — часть фамилии, без учёта регистра;
  - `specialtyId` — точное совпадение;
  - `status` — `active`, `onVacation` или `dismissed`.
- Сортировка: фамилия, имя, `id`.
- Ответ `200`: массив `DoctorResponse`. Заголовок `X-Total-Count` содержит общее число записей по фильтрам.
- Ошибки: `400 INVALID_REQUEST` (неверный статус, `page` или `pageSize` вне диапазона, слишком длинная фамилия).

Пример: `GET /api/v1/doctors?lastName=иванов&status=active&page=1&pageSize=20`

### 3.4. Создание врача

`POST /api/v1/doctors`

- Доступ: `Admin/SM`.
- Тело:
  ```json
  {
    "lastName": "Иванов",
    "firstName": "Иван",
    "middleName": "Иванович",
    "specialtyId": "6ba49ea7-e4de-49c6-8569-26ccd0b13101",
    "cabinet": "101"
  }
  ```
- Обязательные поля: `lastName`, `firstName`, `specialtyId`.
- Ответ `201`: `DoctorResponse`, заголовок `Location`.
- Ошибки: `400 INVALID_REQUEST`, `404 SPECIALTY_NOT_FOUND`, `403`.

### 3.5. Изменение данных врача

`PUT /api/v1/doctors/{id}`

- Доступ: `Admin/SM`.
- Тело: те же поля, что при создании. Статус не меняется этим запросом.
- Ответ `200`: `DoctorResponse`.
- Ошибки: `400`, `404 DOCTOR_NOT_FOUND`, `404 SPECIALTY_NOT_FOUND`, `403`.

### 3.6. Смена статуса врача

`PATCH /api/v1/doctors/{id}/status`

- Доступ: `Admin/SM`.
- Тело:
  ```json
  { "status": "onVacation" }
  ```
- Переходы разрешены любые, включая `dismissed` → `active`.
- Повторная установка того же статуса возвращает `200` без изменений.
- Ответ `200`: `DoctorResponse`.

**Влияние на слоты** (в одной транзакции со сменой статуса):

| Новый статус | Будущие слоты врача |
|---|---|
| `onVacation`, `dismissed` | `available` → `blocked` |
| `active` | `blocked` → `available` |

Слоты `booked` и `closed` не меняются. Прошедшие слоты тоже не меняются.

- Ошибки: `400 INVALID_REQUEST` (нет поля или неизвестное значение), `404 DOCTOR_NOT_FOUND`, `403`.

### 3.7. Модель ответа `DoctorResponse`

```json
{
  "id": "be08b78b-8ceb-4129-a16e-05ebe83f503e",
  "lastName": "Иванов",
  "firstName": "Иван",
  "middleName": "Иванович",
  "specialtyId": "6ba49ea7-e4de-49c6-8569-26ccd0b13101",
  "specialtyName": "Терапевт",
  "cabinet": "101",
  "status": "active"
}
```

---

## 4. Расписание: `/api/v1/schedule`

### 4.1. Модель слота `TimeSlotResponse`

```json
{
  "id": "75ee4574-bd4e-43cb-949b-671ef7ecfe37",
  "doctorId": "be08b78b-8ceb-4129-a16e-05ebe83f503e",
  "startsAt": "2027-03-02T09:00:00",
  "durationMinutes": 20,
  "status": "available"
}
```

### 4.2. Жизненный цикл слота

```
            book                    release
available ─────────► booked ──────────────────► available
   │  ▲                                             │
   │  │ unblock                                     │
   ▼  │                                             ▼
blocked ◄── block        (при release, если врач не active → blocked,
   │                      если начало слота прошло → closed)
   │
   └── фоновая задача / close-past ──► closed   (только для прошедших)
```

Правила:

- `available` и `blocked` можно менять, блокировать, разблокировать и удалять.
- `booked` сначала освобождают через `release`.
- `closed` — конечный статус. Слот в прошлом, его нельзя изменить, занять или удалить.
- Слот в прошлом переводится в `closed` фоновой задачей раз в 5 минут (интервал — `Schedule:CloseIntervalMinutes`) или вручную через `POST /close-past`. Занятые слоты фоновая задача не трогает.

### 4.3. Генерация расписания

`POST /api/v1/schedule/generate`

- Доступ: `Admin/SM`.
- Тело:
  ```json
  {
    "doctorId": "be08b78b-8ceb-4129-a16e-05ebe83f503e",
    "dateFrom": "2027-03-01",
    "dateTo": "2027-03-07",
    "daysOfWeek": ["monday", "wednesday", "friday"],
    "startTime": "09:00",
    "endTime": "18:00",
    "durationMinutes": 20
  }
  ```
- Правила:
  - `dateFrom` не позже `dateTo`; период не больше 93 дней.
  - `startTime` строго раньше `endTime`.
  - `durationMinutes` от 10 до 480.
  - `daysOfWeek` не пустой.
  - Слоты создаются с шагом, равным длительности, от `startTime` до `endTime`. Слот, который не помещается до `endTime`, не создаётся.
  - Прошедшие слоты не создаются.
  - Слоты, пересекающиеся с существующими, пропускаются. Повторный запуск того же периода создаёт 0 слотов.
  - Статус новых слотов: `available` для врача `active`, `blocked` для врача `onVacation`.
- Ответ `200`: `data` — число созданных слотов.
- Ошибки: `400 INVALID_REQUEST` (нарушены правила выше), `404 DOCTOR_NOT_FOUND`, `409 INVALID_REQUEST` (врач уволен), `403`.

### 4.4. Ручное создание слота

`POST /api/v1/schedule/slots`

- Доступ: `Admin/SM`.
- Тело:
  ```json
  {
    "doctorId": "be08b78b-8ceb-4129-a16e-05ebe83f503e",
    "startsAt": "2027-01-05T12:30:00",
    "durationMinutes": 30
  }
  ```
- Статус нового слота: `available` или `blocked` в зависимости от статуса врача.
- Ответ `201`: `TimeSlotResponse`.
- Ошибки: `400 INVALID_REQUEST` (время с часовым поясом, длительность вне диапазона), `400 SLOT_IN_PAST`, `409 SLOT_OVERLAP`, `404 DOCTOR_NOT_FOUND`, `409 INVALID_REQUEST` (врач уволен), `403`.

### 4.5. Слоты врача за день (все статусы)

`GET /api/v1/schedule/slots?doctorId=&date=`

- Доступ: любой авторизованный.
- Ответ `200`: массив `TimeSlotResponse`, отсортирован по времени начала. Показывает слоты всех статусов, включая прошедшие и занятые.
- Ошибки: `404 DOCTOR_NOT_FOUND`, `400 INVALID_REQUEST`.

### 4.6. Свободные слоты врача на дату

`GET /api/v1/schedule/available?doctorId=&date=`

- Доступ: любой авторизованный.
- Возвращает только слоты в статусе `available` и только с началом в будущем.
- Ответ `200`: массив `TimeSlotResponse`.
- Ошибки: `404 DOCTOR_NOT_FOUND`, `400 INVALID_REQUEST`.

### 4.7. Слот по id

`GET /api/v1/schedule/slots/{slotId}`

- Доступ: любой авторизованный.
- Ответ `200`: `TimeSlotResponse`.
- Ошибки: `404 SLOT_NOT_FOUND`.

### 4.8. Изменение слота

`PUT /api/v1/schedule/slots/{slotId}`

- Доступ: `Admin/SM`.
- Тело:
  ```json
  { "startsAt": "2027-01-05T21:00:00", "durationMinutes": 20 }
  ```
- Врач слота не меняется.
- Можно менять слоты в статусе `available` или `blocked`.
- Ответ `200`: `TimeSlotResponse`.
- Ошибки: `400 INVALID_REQUEST` (нет полей, время с `Z`), `400 SLOT_IN_PAST`, `404 SLOT_NOT_FOUND`, `409 SLOT_OVERLAP`, `409 SLOT_NOT_AVAILABLE` (слот занят или закрыт), `403`.

### 4.9. Блокировка слота

`POST /api/v1/schedule/slots/{slotId}/block`

- Доступ: `Admin/SM`.
- Из `available` переходит в `blocked`. Повторный вызов возвращает `200`.
- Ответ `200`: `TimeSlotResponse`.
- Ошибки: `404 SLOT_NOT_FOUND`, `409 SLOT_NOT_AVAILABLE` (слот занят или закрыт), `403`.

### 4.10. Разблокировка слота

`POST /api/v1/schedule/slots/{slotId}/unblock`

- Доступ: `Admin/SM`.
- Из `blocked` переходит в `available`. Если слот уже `available`, возвращает `200`.
- Нельзя разблокировать, если врач не в статусе `active` (`409 SLOT_NOT_AVAILABLE`).
- Ответ `200`: `TimeSlotResponse`.
- Ошибки: `404 SLOT_NOT_FOUND`, `400 SLOT_IN_PAST`, `409 SLOT_NOT_AVAILABLE`, `403`.

### 4.11. Удаление слота

`DELETE /api/v1/schedule/slots/{slotId}`

- Доступ: `Admin/SM`.
- Удаляет слоты в статусе `available` или `blocked`. Ответ `204` без тела.
- Ошибки: `404 SLOT_NOT_FOUND`, `409 SLOT_NOT_AVAILABLE` (слот занят или закрыт), `403`.

### 4.12. Занятие слота (для Appointment Service)

`POST /api/v1/schedule/slots/{slotId}/book`

- Доступ: `Admin` и `RegistryEmployee` (`AdministratorOrRegistry`).
- Переводит слот из `available` в `booked`. Операция атомарна: при одновременных запросах выигрывает только один.
- Слот должен быть `available` и начинаться в будущем.
- Ответ `200`: `TimeSlotResponse` со статусом `booked`.
- Ошибки: `404 SLOT_NOT_FOUND`, `409 SLOT_NOT_AVAILABLE` (слот уже занят, заблокирован или закрыт), `409 SLOT_IN_PAST` (слот закрыт или уже начался), `403`.

### 4.13. Освобождение слота (для Appointment Service)

`POST /api/v1/schedule/slots/{slotId}/release`

- Доступ: `Admin` и `RegistryEmployee`.
- Переводит `booked` в один из статусов:
  - начало слота в прошлом → `closed`;
  - врач не `active` → `blocked`;
  - иначе → `available`.
- Если слот не `booked`, ничего не меняется и возвращается `200` (операция идемпотентна).
- Ответ `200`: `TimeSlotResponse`.
- Ошибки: `404 SLOT_NOT_FOUND`, `403`.

### 4.14. Закрытие прошедших слотов

`POST /api/v1/schedule/close-past`

- Доступ: `Admin`.
- Переводит в `closed` все `available` и `blocked` слоты с началом в прошлом.
- Ответ `200`: `data` — число закрытых слотов.
- Тот же процесс запускается фоновой задачей каждые 5 минут.

---

## 5. Ограничения и открытые вопросы

1. **`[Authorize]` на `SpecialtyController`.** Атрибут на уровне класса закомментирован. Защиту обеспечивает Gateway, а роли на методах записи работают. Нужно вернуть атрибут.
2. **Заголовок `Location`** содержит внутренний адрес `http://doctors-api:8080/...`. Gateway его не переписывает. Для лабораторной допустимо, в эксплуатации потребуется переписывание адреса.
3. **Ручная блокировка и возврат врача в `active`.** Слот, заблокированный вручную, при возврате врача в `active` станет `available`. Отдельного признака причины блокировки нет. Открытый вопрос: нужен ли он.
4. **Удаление врача с будущими записями.** Правило ТЗ отложено до Appointment Service. Сейчас врача можно только уволить.
5. **Максимальный номер страницы.** `page` ограничен 100000, чтобы не допустить переполнения `int` при вычислении смещения.
6. **Проверка целочисленных значений статуса.** `JsonStringEnumConverter` по умолчанию принимает числа. Числа в поле `status` отклоняются валидацией `[EnumDataType]`, но поведение в других полях (например, `daysOfWeek`) не проверялось.
7. **Часовой пояс.** Сравнение «в прошлом» выполняется по `IClinicClock` (Омск). Серверное время контейнера не используется.
8. **Фоновая задача.** Интервал закрытия прошедших слотов — 5 минут. Между окончанием слота и переводом в `closed` возможна задержка до 5 минут, поэтому `book` дополнительно проверяет, что слот не начался.

---

## 6. Связь с другими сервисами

- **Appointment Service** вызывает:
  - `GET /api/v1/schedule/slots/{id}` — проверка слота перед записью;
  - `POST /api/v1/schedule/slots/{id}/book` — занятие слота;
  - `POST /api/v1/schedule/slots/{id}/release` — компенсация при ошибке записи.
  Запросы идут с JWT сотрудника, который пробрасывается из исходного запроса.
- **Patients.Api** в этом сервисе не используется.
- **Identity.Api** выдаёт токены, Doctors.Api их только проверяет.

---

## 7. Примеры полного сценария

1. Администратор создаёт специальность: `POST /specialties` → `201`.
2. Создаёт врача: `POST /doctors` → `201`, статус `active`.
3. Генерирует расписание на неделю: `POST /schedule/generate` → `200`, `data` = число слотов.
4. Сотрудник регистратуры смотрит свободные слоты: `GET /schedule/available?doctorId=...&date=...` → `200`.
5. Занимает слот: `POST /schedule/slots/{id}/book` → `200`, статус `booked`.
6. Если запись не удалась, Appointment Service освобождает слот: `POST /schedule/slots/{id}/release` → `200`, статус `available`.
7. Врач уходит в отпуск: `PATCH /doctors/{id}/status` с `onVacation` → `200`. Будущие свободные слоты становятся `blocked`.
8. Врач возвращается: `PATCH /doctors/{id}/status` с `active` → `200`. Будущие `blocked` снова становятся `available`.
