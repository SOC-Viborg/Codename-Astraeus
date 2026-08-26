using Astraeus.Shared.Dtos.Responses;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Text.Json;

namespace Astraeus.Blazor.Services
{
    public class ApiService(HttpClient httpClient)
    {
        public async Task<ApiResponse<List<ProjectResponse>>> GetProjects()
        {
            var response = await httpClient.GetAsync("Project/MyProjects");
            if (!response.IsSuccessStatusCode)
            {
                return await HandleErrorResponse<List<ProjectResponse>>(response);
            }
            var projects = await response.Content.ReadFromJsonAsync<List<ProjectResponse>>();

            return new ApiResponse<List<ProjectResponse>>
            {
                Success = true,
                Data = projects,
                StatusCode = response.StatusCode
            };
        }

        public async Task<ApiResponse<ProjectResponse>> GetProjectByIdOrCodename(string projectId)
        {
            var response = await httpClient.GetAsync($"Project/{projectId}");
            if (!response.IsSuccessStatusCode)
            {
                return await HandleErrorResponse<ProjectResponse>(response);
            }
            var project = await response.Content.ReadFromJsonAsync<ProjectResponse>();
            
            return new ApiResponse<ProjectResponse>
            {
                Success = true,
                Data = project,
                StatusCode = response.StatusCode
            };
        }

        private async Task<ApiResponse<T>> HandleErrorResponse<T>(HttpResponseMessage response)
        {
            var responseContent = await response.Content.ReadAsStringAsync();
            string? errorMessage = null;
            try
            {
                var problemDetails = JsonSerializer.Deserialize<ProblemDetails>(responseContent, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
                errorMessage = problemDetails?.Detail;
            }
            catch
            {
                // Ignore deserialization errors and fallback to a generic error message
                errorMessage = "Unauthorized";
            }

            return new ApiResponse<T>
            {
                Success = false,
                StatusCode = response.StatusCode,
                ErrorMessage = errorMessage
            };
        }
    }

    public class ApiResponse<T>
    {
        public T? Data { get; set; }
        public bool Success { get; set; }
        public HttpStatusCode StatusCode { get; set; }
        public string? ErrorMessage { get; set; }
    }
}
