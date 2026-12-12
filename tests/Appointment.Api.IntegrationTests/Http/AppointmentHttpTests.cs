
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Appointment.Api.IntegrationTests.Infrastructure;
using Xunit;

namespace Appointment.Api.IntegrationTests.Http;

/// <summary>
/// Сценарии через HTTP: сервис, PostgreSQL и заглушки Patients/Doctors.
/// Покрывают создание, отмену, перенос, чтение и авторизацию.
/// </summary>
[Collection("postgres")]
public sealed class AppointmentHttpTests : IDisposable
{
    private readonly AppointmentApiFactory _factory;
    private readonly HttpClient _client;

    public AppointmentHttpTests(PostgresFixture postgres)
    {
        _factory = new AppointmentApiFactory(postgres.ConnectionString);
        _client = _factory.CreateClient();
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestTokens.Admin());
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task Create_FreeSlot_Returns201AndBooksSlot()
    {
        var (patientId, slot) = Seed();

        var response = await _client.PostAsJsonAsync(
            "/api/v1/appointments",
            new { patientId, slotId = slot.Id });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var data = await ReadDataAsync(response);
        Assert.Equal("pending", data.GetProperty("status").GetString());
        Assert.Equal("booked", _factory.Internal.GetSlot(slot.Id).Status);
    }

    [Fact]
    public async Task Create_SameSlotTwice_Returns409()
    {
        var (patientId, slot) = Seed();
        await CreateAppointmentAsync(patientId, slot.Id);

        var response = await _client.PostAsJsonAsync(
            "/api/v1/appointments",
            new { patientId, slotId = slot.Id });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Create_PastSlot_Returns409()
    {
        var (patientId, slot) = Seed(startsAt: DateTime.UtcNow.AddDays(-1));

        var response = await _client.PostAsJsonAsync(
            "/api/v1/appointments",
            new { patientId, slotId = slot.Id });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("available", _factory.Internal.GetSlot(slot.Id).Status);
    }

    [Fact]
    public async Task GetAll_WithoutToken_Returns401()
    {
        using var anonymous = _factory.CreateClient();

        var response = await anonymous.GetAsync("/api/v1/appointments");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Cancel_FutureAppointment_ReleasesSlot()
    {
        var (patientId, slot) = Seed();
        var created = await CreateAppointmentAsync(patientId, slot.Id);
        var id = created.GetProperty("id").GetGuid();

        var response = await _client.PostAsJsonAsync(
            $"/api/v1/appointments/{id}/cancel",
            new { cancelledBy = "patient", reason = "Не смогу прийти" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var data = await ReadDataAsync(response);
        Assert.Equal("cancelled", data.GetProperty("status").GetString());
        Assert.Equal("patient", data.GetProperty("cancelledBy").GetString());
        Assert.Equal("available", _factory.Internal.GetSlot(slot.Id).Status);
    }

    [Fact]
    public async Task Reschedule_MovesAppointmentToNewSlot()
    {
        var (patientId, oldSlot) = Seed();
        var newSlot = _factory.Internal.AddSlot(oldSlot.DoctorId, DateTime.UtcNow.AddDays(4));

        var created = await CreateAppointmentAsync(patientId, oldSlot.Id);
        var oldId = created.GetProperty("id").GetGuid();

        var response = await _client.PostAsJsonAsync(
            $"/api/v1/appointments/{oldId}/reschedule",
            new { newSlotId = newSlot.Id });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var data = await ReadDataAsync(response);
        Assert.Equal("pending", data.GetProperty("status").GetString());
        Assert.Equal(oldId, data.GetProperty("rescheduledFromId").GetGuid());
        Assert.Equal(newSlot.Id, data.GetProperty("slotId").GetGuid());

        var old = await ReadDataAsync(await _client.GetAsync($"/api/v1/appointments/{oldId}"));
        Assert.Equal("rescheduled", old.GetProperty("status").GetString());

        Assert.Equal("available", _factory.Internal.GetSlot(oldSlot.Id).Status);
        Assert.Equal("booked", _factory.Internal.GetSlot(newSlot.Id).Status);
    }

    [Fact]
    public async Task GetByPatient_ReturnsOnlyThatPatientAppointments()
    {
        var (patientA, slotA1) = Seed();
        var slotA2 = _factory.Internal.AddSlot(slotA1.DoctorId, DateTime.UtcNow.AddDays(5));
        var (patientB, slotB) = Seed();

        await CreateAppointmentAsync(patientA, slotA1.Id);
        await CreateAppointmentAsync(patientA, slotA2.Id);
        await CreateAppointmentAsync(patientB, slotB.Id);

        var response = await _client.GetAsync($"/api/v1/appointments/by-patient/{patientA}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var data = await ReadDataAsync(response);
        Assert.Equal(2, data.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, data.GetProperty("items").GetArrayLength());
    }

    // ---------- Вспомогательные методы ----------

    private (Guid PatientId, FakeInternalServices.FakeSlot Slot) Seed(DateTime? startsAt = null)
    {
        var doctorId = _factory.Internal.AddDoctor();
        var patientId = _factory.Internal.AddPatient();
        var slot = _factory.Internal.AddSlot(doctorId, startsAt ?? DateTime.UtcNow.AddDays(3));

        return (patientId, slot);
    }

    private async Task<JsonElement> CreateAppointmentAsync(Guid patientId, Guid slotId)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/v1/appointments",
            new { patientId, slotId });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return await ReadDataAsync(response);
    }

    private static async Task<JsonElement> ReadDataAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        return document.RootElement.GetProperty("data").Clone();
    }
}
