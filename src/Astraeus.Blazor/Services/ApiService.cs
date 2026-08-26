using Astraeus.Shared.Dtos.Responses;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Text.Json;

namespace Astraeus.Blazor.Services
{
    public class ApiService(HttpClient httpClient)
    {
        public async Task<ApiResponse<T>> GetAsync<T>(string endpoint, Dictionary<string, string>? queryParams = null, CancellationToken cancellationToken = default)
        {
            var url = endpoint;
            if (queryParams != null && queryParams.Count > 0)
            {
                var queryString = string.Join("&", queryParams.Select(kvp => $"{WebUtility.UrlEncode(kvp.Key)}={WebUtility.UrlEncode(kvp.Value)}"));
                url += "?" + queryString;
            }
            var response = await httpClient.GetAsync(url, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return await HandleErrorResponse<T>(response);
            }
            var projects = await response.Content.ReadFromJsonAsync<T>();

            return new ApiResponse<T>
            {
                Success = true,
                Data = projects,
                StatusCode = response.StatusCode
            };
        }

        public async Task<ApiResponse<List<ProjectResponse>>> GetProjects()
        {
            return await GetAsync<List<ProjectResponse>>("Project/MyProjects");
        }

        public async Task<ApiResponse<ProjectResponse>> GetProjectByIdOrCodename(string projectId)
        {
            return await GetAsync<ProjectResponse>($"Project/{projectId}");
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
