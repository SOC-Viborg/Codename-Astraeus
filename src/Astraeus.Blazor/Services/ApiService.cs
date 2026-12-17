using Astraeus.Shared.Dtos.Requests;
using Astraeus.Shared.Dtos.Responses;
using Astraeus.Shared.Enums;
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

            //await response.Content.ReadFromJsonAsync<T>();
            var result = typeof(T) == typeof(EmptyResponse) ? default : await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken);

            return new ApiResponse<T>
            {
                Success = true,
                Data = result,
                StatusCode = response.StatusCode
            };
        }

        public async Task<ApiResponse<T>> PostAsync<T>(string endpoint, object? content = null, CancellationToken cancellationToken = default)
        {
            HttpContent? httpContent = null;

            if (content != null)
            {
                httpContent = new StringContent(JsonSerializer.Serialize(content), System.Text.Encoding.UTF8, "application/json");
            }

            var response = await httpClient.PostAsync(endpoint, httpContent, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return await HandleErrorResponse<T>(response);
            }

            //var result = await response.Content.ReadFromJsonAsync<T>();
            var result = typeof(T) == typeof(EmptyResponse) ? default : await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken);

            return new ApiResponse<T>
            {
                Success = true,
                Data = result,
                StatusCode = response.StatusCode
            };
        }

        public async Task<ApiResponse<T>> DeleteAsync<T>(string endpoint, object? content = null, CancellationToken cancellationToken = default)
        {
            HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Delete, endpoint);
            if (content != null)
            {
                request.Content = new StringContent(JsonSerializer.Serialize(content), System.Text.Encoding.UTF8, "application/json");
            }
            var response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return await HandleErrorResponse<T>(response);
            }

            //var result = await response.Content.ReadFromJsonAsync<T>();
            var result = typeof(T) == typeof(EmptyResponse) ? default : await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken);

            return new ApiResponse<T>
            {
                Success = true,
                Data = result,
                StatusCode = response.StatusCode
            };
        }

        public async Task<ApiResponse<CreateProjectResponse>> CreateProject(CreateProjectRequest request)
        {
            return await PostAsync<CreateProjectResponse>("Project/Create", request);
        }

        public async Task<ApiResponse<List<ProjectResponse>>> GetMyProjects()
        {
            return await GetAsync<List<ProjectResponse>>("Project/MyProjects");
        }

        public async Task<ApiResponse<List<ProjectResponse>>> GetSharedProjects()
        {
            return await GetAsync<List<ProjectResponse>>("Project/SharedProjects");
        }

        public async Task<ApiResponse<List<ProjectResponse>>> GetAllProjects()
        {
            return await GetAsync<List<ProjectResponse>>("Project/AllProjects");
        }

        public async Task<ApiResponse<ProjectResponse>> GetProjectByIdOrCodename(string projectId)
        {
            return await GetAsync<ProjectResponse>($"Project/{projectId}");
        }

        public async Task<ApiResponse<List<DatabaseResponse>>> GetProjectDatabases(Guid projectId)
        {
            return await GetAsync<List<DatabaseResponse>>($"Database/{projectId}/Databases");
        }

        public async Task<ApiResponse<List<DbUserResponse>>> GetProjectDatabaseUsers(Guid projectId)
        {
            return await GetAsync<List<DbUserResponse>>($"Database/{projectId}/Users");
        }

        public async Task<ApiResponse<List<string>>> GetDatabaseTables(Guid projectId, Guid databaseId)
        {
            return await GetAsync<List<string>>($"Database/{projectId}/{databaseId}");
        }

        public async Task<ApiResponse<TableContentResultOld>> GetTableContentWithStructure(Guid projectId, Guid databaseId, string tableName)
        {
            return await GetAsync<TableContentResultOld>($"Database/{projectId}/{databaseId}/Table/{tableName}");
        }

        public async Task<ApiResponse<TableStructureResult>> GetTableStructure(Guid projectId, Guid databaseId, string tableName)
        {
            return await GetAsync<TableStructureResult>($"Database/{projectId}/{databaseId}/{tableName}/Structure");
        }

        public async Task<ApiResponse<int>> GetTableCount(Guid projectId, Guid databaseId, string tableName, TableFilterRequest? filterRequest = null)
        {
            filterRequest ??= new TableFilterRequest();
            return await PostAsync<int>($"Database/{projectId}/{databaseId}/{tableName}/Count", filterRequest);
        }

        public async Task<ApiResponse<TableContentResult>> GetTableContent(Guid projectId, Guid databaseId, string tableName, TableFilterRequest? filterRequest = null)
        {
            filterRequest ??= new TableFilterRequest();
            return await PostAsync<TableContentResult>($"Database/{projectId}/{databaseId}/{tableName}/Content", filterRequest);
        }

        public async Task<ApiResponse<EmptyResponse>> UpdateTableRowEntry(TableRowEntryUpdateRequest request)
        {
            return await PostAsync<EmptyResponse>($"Database/UpdateRowEntry", request);
        }

        public async Task<ApiResponse<ConnectionStringsResponse>> GetProjectConnectionStrings(Guid projectId, Guid databaseId)
        {
            return await GetAsync<ConnectionStringsResponse>($"Project/{projectId}/ConnectionStrings/{databaseId}");
        }

        public async Task<ApiResponse<DeleteProjectResponse>> DeleteProject(Guid projectId, string projectName)
        {
            return await DeleteAsync<DeleteProjectResponse>("Project/Delete", new DeleteProjectRequest(projectId, projectName));
        }

        public async Task<ApiResponse<List<PermissionResponse>>> GetPermissions(Guid projectId)
        {
            return await GetAsync<List<PermissionResponse>>($"Permission/{projectId}");
        }

        public async Task<ApiResponse<PermissionResponse>> SetPermissionType(Guid permissionId, ProjectPermissionType permissionType)
        {
            return await PostAsync<PermissionResponse>($"Permission/{permissionId}/SetPermission", new PermissionRequest(permissionType));
        }

        public async Task<ApiResponse<EmptyResponse>> DeletePermission(Guid permissionId)
        {
            return await DeleteAsync<EmptyResponse>($"Permission/{permissionId}/Delete");
        }

        public async Task<ApiResponse<List<InvitationResponse>>> GetInvitations(Guid projectId)
        {
            return await GetAsync<List<InvitationResponse>>($"Invitation/{projectId}");
        }

        public async Task<ApiResponse<InvitationResponse>> Invite(Guid projectId)
        {
            return await PostAsync<InvitationResponse>($"Invitation/{projectId}/Invite");
        }

        public async Task<ApiResponse<AcceptInvitationResponse>> AcceptInvitation(string token)
        {
            return await PostAsync<AcceptInvitationResponse>($"Invitation/Accept/{token}");
        }

        public async Task<ApiResponse<EmptyResponse>> DeleteInvitation(Guid invitationId)
        {
            return await DeleteAsync<EmptyResponse>($"Invitation/{invitationId}");
        }

        public async Task<ApiResponse<EmptyResponse>> CreateDbUser(DatabaseUserCreateRequest request)
        {
            return await PostAsync<EmptyResponse>("Database/CreateUser", request);
        }

        public async Task<ApiResponse<EmptyResponse>> DeleteDbUser(DatabaseUserRemoveRequest request)
        {
            return await DeleteAsync<EmptyResponse>($"Database/RemoveUser", request);
        }

        public async Task<ApiResponse<EmptyResponse>> CreateDatabase(DatabaseCreateRequest request)
        {
            return await PostAsync<EmptyResponse>("Database/CreateDatabase", request);
        }

        public async Task<ApiResponse<EmptyResponse>> DeleteDatabase(DatabaseRemoveRequest request)
        {
            return await DeleteAsync<EmptyResponse>($"Database/RemoveDatabase", request);
        }

        public async Task<ApiResponse<ContainerStatusResponse>> GetProjectContainerStatus(Guid projectId)
        {
            return await GetAsync<ContainerStatusResponse>($"Project/{projectId}/ContainerStatus");
        }

        private static async Task<ApiResponse<T>> HandleErrorResponse<T>(HttpResponseMessage response)
        {
            string? errorMessage;
            try
            {
                var responseContent = await response.Content.ReadAsStringAsync();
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

    public sealed record EmptyResponse();

    public class ApiResponse<T>
    {
        public T? Data { get; set; }
        public bool Success { get; set; }
        public HttpStatusCode StatusCode { get; set; }
        public string? ErrorMessage { get; set; }
    }
}
