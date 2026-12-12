
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Appointment.Api.DTO;
using Registry.Contracts.Api;

namespace Appointment.Api.Clients;

public class DoctorsClient(HttpClient httpClient)
{
    // Doctors.Api отдаёт enum строкой (camelCase), например "active".
    private static readonly JsonSerializerOptions JsonOptions = new(
        JsonSerializerDefaults.Web)
    {
        Converters =
        {
            new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)
        }
    };

    public async Task<DoctorDto> GetDoctorAsync(
        Guid doctorId,
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                $"/api/v1/doctors/{doctorId}");

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);

            using var response = await httpClient.SendAsync(
                request,
                cancellationToken);

            var result = await response.Content
                .ReadFromJsonAsync<ApiResponse<DoctorDto>>(
                    JsonOptions,
                    cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                throw new NotFoundException(
                    ErrorCodes.DoctorNotFound,
                    "Врач не найден.");
            }

            if (!response.IsSuccessStatusCode ||
                result?.Success != true ||
                result.Data is null)
            {
                throw new ServiceUnavailableException(
                    "Не удалось получить данные врача.");
            }

            return result.Data;
        }
        catch (HttpRequestException)
        {
            throw new ServiceUnavailableException(
                "Сервис врачей временно недоступен.");
        }
        catch (TaskCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            throw new ServiceUnavailableException(
                "Сервис врачей не ответил за отведённое время.");
        }
    }
}