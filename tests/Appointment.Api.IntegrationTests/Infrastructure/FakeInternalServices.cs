
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Appointment.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Имитация Patients.Api и Doctors.Api. Состояние живёт в памяти теста.
/// Статусы слотов — строки в camelCase, как их отдаёт Doctors.Api.
/// </summary>
public sealed class FakeInternalServices
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly HashSet<Guid> _patients = new();
    private readonly Dictionary<Guid, bool> _doctors = new();
    private readonly Dictionary<Guid, FakeSlot> _slots = new();

    public Guid AddPatient()
    {
        var id = Guid.NewGuid();
        _patients.Add(id);
        return id;
    }

    public Guid AddDoctor(bool active = true)
    {
        var id = Guid.NewGuid();
        _doctors[id] = active;
        return id;
    }

    public FakeSlot AddSlot(Guid doctorId, DateTime startsAt)
    {
        // Приём хранится в локальном времени клиники без Kind=Utc:
        // иначе Npgsql не запишет значение в колонку timestamp.
        var local = DateTime.SpecifyKind(startsAt, DateTimeKind.Unspecified);
        var slot = new FakeSlot(Guid.NewGuid(), doctorId, local);
        _slots[slot.Id] = slot;
        return slot;
    }

    public FakeSlot GetSlot(Guid id) => _slots[id];

    public HttpResponseMessage Handle(HttpRequestMessage request)
    {
        // Путь: api/v1/{resource}/{id}[/{action}]
        var segments = request.RequestUri!.AbsolutePath.Trim('/').Split('/');
        var resource = segments[2];
        var method = request.Method.Method;

        if (resource == "patients" && method == "GET")
        {
            if (Guid.TryParse(segments[3], out var patientId) && _patients.Contains(patientId))
            {
                return Ok(new
                {
                    id = patientId,
                    lastName = "Тестов",
                    firstName = "Тест",
                    middleName = (string?)null,
                    birthDate = "1990-01-01",
                    phone = (string?)null,
                    policyNumber = (string?)null
                });
            }

            return Error(HttpStatusCode.NotFound, "PATIENT_NOT_FOUND");
        }

        if (resource == "doctors" && method == "GET")
        {
            if (Guid.TryParse(segments[3], out var doctorId) && _doctors.TryGetValue(doctorId, out var active))
            {
                return Ok(new
                {
                    id = doctorId,
                    lastName = "Врачов",
                    firstName = "Врач",
                    middleName = (string?)null,
                    specialtyId = (Guid?)null,
                    specialtyName = "Терапевт",
                    cabinet = "101",
                    status = active ? "active" : "dismissed"
                });
            }

            return Error(HttpStatusCode.NotFound, "DOCTOR_NOT_FOUND");
        }

        if (resource == "schedule" && segments.Length >= 5 && segments[3] == "slots")
        {
            if (!Guid.TryParse(segments[4], out var slotId) || !_slots.TryGetValue(slotId, out var slot))
            {
                return Error(HttpStatusCode.NotFound, "SLOT_NOT_FOUND");
            }

            var action = segments.Length > 5 ? segments[5] : null;

            if (method == "GET" && action is null)
                return Ok(slot.ToDto());

            if (method == "POST" && action == "book")
            {
                if (slot.Status != "available")
                    return Error(HttpStatusCode.Conflict, "SLOT_NOT_AVAILABLE");

                slot.Status = "booked";
                return Ok(slot.ToDto());
            }

            if (method == "POST" && action == "release")
            {
                slot.Status = "available";
                return Ok(slot.ToDto());
            }

            if (method == "POST" && action == "close")
            {
                slot.Status = "closed";
                return Ok(slot.ToDto());
            }
        }

        return Error(HttpStatusCode.NotFound, "FAKE_ROUTE_NOT_FOUND");
    }

    private static HttpResponseMessage Ok(object data) =>
        new(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(
                new { success = true, data, errors = (object?)null },
                options: Json)
        };

    private static HttpResponseMessage Error(HttpStatusCode code, string errorCode) =>
        new(code)
        {
            Content = JsonContent.Create(
                new
                {
                    success = false,
                    data = (object?)null,
                    errors = new[] { new { code = errorCode, message = errorCode, field = (string?)null } }
                },
                options: Json)
        };

    public sealed class FakeSlot(Guid id, Guid doctorId, DateTime startsAt)
    {
        public Guid Id { get; } = id;
        public Guid DoctorId { get; } = doctorId;
        public DateTime StartsAt { get; } = startsAt;
        public string Status { get; set; } = "available";

        public object ToDto() => new
        {
            id = Id,
            doctorId = DoctorId,
            startsAt = StartsAt,
            durationMinutes = 20,
            status = Status
        };
    }
}

/// <summary>Подменяет сетевой обработчик типизированных HttpClient.</summary>
public sealed class FakeHttpHandler(FakeInternalServices services) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken) =>
        Task.FromResult(services.Handle(request));
}
