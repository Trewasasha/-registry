
using Appointment.Api.Data;
using Appointment.Api.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Registry.Contracts.Appointments;
using Xunit;
using AppointmentEntity = Appointment.Api.Data.Appointment;

namespace Appointment.Api.IntegrationTests.Database;

/// <summary>
/// Проверяет ограничения, которые держит сама PostgreSQL:
/// уникальный частичный индекс и check constraints.
/// Требование ТЗ: «отсутствие возможности создания конфликтующих записей».
/// </summary>
[Collection("postgres")]
public sealed class AppointmentDbConstraintTests : IDisposable
{
    private const string UniqueViolation = "23505";
    private const string CheckViolation = "23514";

    private readonly AppointmentApiFactory _factory;
    private readonly DbContextOptions<AppointmentDbContext> _options;

    public AppointmentDbConstraintTests(PostgresFixture postgres)
    {
        _factory = new AppointmentApiFactory(postgres.ConnectionString);

        // Создание клиента запускает Program и применяет миграции.
        _factory.CreateClient().Dispose();

        _options = new DbContextOptionsBuilder<AppointmentDbContext>()
            .UseNpgsql(postgres.ConnectionString)
            .Options;
    }

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task TwoActiveAppointments_OnSameSlot_ViolateUniqueIndex()
    {
        var slotId = Guid.NewGuid();

        await using var db = new AppointmentDbContext(_options);
        db.Appointments.Add(Create(slotId, AppointmentStatus.Pending));
        db.Appointments.Add(Create(slotId, AppointmentStatus.Confirmed));

        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());

        Assert.Equal(UniqueViolation, SqlStateOf(ex));
    }

    [Fact]
    public async Task NewActiveAppointment_OnSlotWithCancelledOne_IsAllowed()
    {
        var slotId = Guid.NewGuid();

        await using var db = new AppointmentDbContext(_options);
        db.Appointments.Add(Create(slotId, AppointmentStatus.Cancelled, CancelInitiator.Patient, "Не смогу"));
        await db.SaveChangesAsync();

        // Частичный индекс учитывает только статусы 0 и 1, отменённая запись ему не мешает.
        db.Appointments.Add(Create(slotId, AppointmentStatus.Pending));
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task CancelledAppointment_WithoutInitiator_ViolatesCancelCheck()
    {
        await using var db = new AppointmentDbContext(_options);
        db.Appointments.Add(Create(Guid.NewGuid(), AppointmentStatus.Cancelled, by: null));

        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());

        Assert.Equal(CheckViolation, SqlStateOf(ex));
    }

    [Fact]
    public async Task PendingAppointment_WithInitiator_ViolatesCancelCheck()
    {
        await using var db = new AppointmentDbContext(_options);
        db.Appointments.Add(Create(Guid.NewGuid(), AppointmentStatus.Pending, CancelInitiator.Clinic));

        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());

        Assert.Equal(CheckViolation, SqlStateOf(ex));
    }

    private static AppointmentEntity Create(
        Guid slotId,
        AppointmentStatus status,
        CancelInitiator? by = null,
        string? reason = null) => new()
    {
        PatientId = Guid.NewGuid(),
        DoctorId = Guid.NewGuid(),
        SlotId = slotId,
        StartsAt = DateTime.SpecifyKind(DateTime.UtcNow.AddDays(1), DateTimeKind.Unspecified),
        Status = status,
        CancelledBy = by,
        CancellationReason = reason,
        CreatedBy = Guid.NewGuid()
    };

    private static string? SqlStateOf(DbUpdateException ex) =>
        (ex.InnerException as PostgresException)?.SqlState;
}
