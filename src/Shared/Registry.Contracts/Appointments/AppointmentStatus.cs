namespace Registry.Contracts.Appointments;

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