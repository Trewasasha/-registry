
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Appointment.Api.DTO;
using Registry.Contracts.Api;

namespace Appointment.Api.Clients;

public class ScheduleClient(HttpClient httpClient)
{
    private static readonly JsonSerializerOptions JsonOptions = new(
        JsonSerializerDefaults.Web)
    {
        Converters =
        {
            new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)
        }
    };

    public Task<TimeSlotDto> GetSlotAsync(
        Guid slotId,
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        return SendAsync(
            HttpMethod.Get,
            $"api/v1/schedule/slots/{slotId}",
            accessToken,
            cancellationToken);
    }

    public Task<TimeSlotDto> BookSlotAsync(
        Guid slotId,
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        return SendAsync(
            HttpMethod.Post,
            $"api/v1/schedule/slots/{slotId}/book",
            accessToken,
            cancellationToken);
    }

    public Task<TimeSlotDto> ReleaseSlotAsync(
        Guid slotId,
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        return SendAsync(
            HttpMethod.Post,
            $"api/v1/schedule/slots/{slotId}/release",
            accessToken,
            cancellationToken);
    }
    
    public Task<TimeSlotDto> CloseSlotAsync(
        Guid slotId,
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        return SendAsync(
            HttpMethod.Post,
            $"api/v1/schedule/slots/{slotId}/close",
            accessToken,
            cancellationToken);
    }

    private async Task<TimeSlotDto> SendAsync(
        HttpMethod method,
        string url,
        string accessToken,
        CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url);

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);

            using var response = await httpClient.SendAsync(
                request,
                cancellationToken);

            var result = await response.Content
                .ReadFromJsonAsync<ApiResponse<TimeSlotDto>>(
                    JsonOptions,
                    cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                throw new NotFoundException(
                    ErrorCodes.SlotNotFound,
                    "Слот расписания не найден.");
            }

            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                throw new ConflictException(
                    ErrorCodes.SlotNotAvailable,
                    "Слот больше недоступен.");
            }

            if (!response.IsSuccessStatusCode ||
                result?.Success != true ||
                result.Data is null)
            {
                throw new ServiceUnavailableException(
                    "Не удалось выполнить операцию с расписанием.");
            }

            return result.Data;
        }
        catch (HttpRequestException)
        {
            throw new ServiceUnavailableException(
                "Сервис расписания временно недоступен.");
        }
        catch (TaskCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            throw new ServiceUnavailableException(
                "Сервис расписания не ответил за отведённое время.");
        }
    }
}
