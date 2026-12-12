namespace Doctors.Api.Services;

/// <summary>
/// Фоновая задача: периодически закрывает прошедшие слоты.
/// Интервал в минутах берётся из Schedule:CloseIntervalMinutes (по умолчанию 5).
/// </summary>
public sealed class PastSlotsCloser(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<PastSlotsCloser> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var minutes = Math.Max(1, configuration.GetValue("Schedule:CloseIntervalMinutes", 5));
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(minutes));

        try
        {
            do
            {
                await RunOnceAsync(stoppingToken);
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // остановка приложения
        }
    }

    private async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        try
        {
            // IScheduleService и DbContext scoped, поэтому на каждый проход свой scope
            await using var scope = scopeFactory.CreateAsyncScope();
            var schedule = scope.ServiceProvider.GetRequiredService<IScheduleService>();
            await schedule.ClosePastSlotsAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            // ошибка одного прохода не должна останавливать задачу
            logger.LogError(ex, "Не удалось закрыть прошедшие слоты");
        }
    }
}