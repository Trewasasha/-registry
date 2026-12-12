using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Appointment.Api.DTO;
using Registry.Contracts.Api;

namespace Appointment.Api.Clients;

public class PatientsClient(HttpClient httpClient)
{
    
    public async Task<PatientDto> GetPatientAsync(
        Guid patientId,
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                $"/api/v1/patients/{patientId}");

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);

            using var response = await httpClient.SendAsync(
                request,
                cancellationToken);

            var result = await response.Content
                .ReadFromJsonAsync<ApiResponse<PatientDto>>(
                    cancellationToken: cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                throw new NotFoundException(
                    ErrorCodes.PatientNotFound,
                    "Пациент не найден.");
            }

            if (!response.IsSuccessStatusCode || result?.Success != true
                                              || result.Data is null)
            {
                throw new ServiceUnavailableException(
                    "Не удалось получить данные пациента.");
            }

            return result.Data;
        }
        catch (HttpRequestException)
        {
            throw new ServiceUnavailableException(
                "Сервис пациентов временно недоступен.");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ServiceUnavailableException(
                "Сервис пациентов не ответил за отведённое время.");
        }
    }

}