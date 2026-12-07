using Astraeus.Api.Services.Docker;
using Astraeus.Shared.Dtos.Requests;
using Astraeus.Shared.Dtos.Responses;

namespace Astraeus.Api.Services.Database
{
    /// <summary>
    /// Defines the contract for database interpreter implementations that handle database setup and readiness checks.
    /// </summary>
    public interface IDatabaseInterpreter
    {
        /// <summary>
        /// Checks if the database is ready to accept connections.
        /// </summary>
        /// <param name="p">Queue parameters containing configuration data.</param>
        /// <param name="port">The port number the database service is running on.</param>
        /// <param name="ct">Cancellation token to cancel the operation.</param>
        /// <returns>True if the database is ready; otherwise, false.</returns>
        Task<bool> IsReadyAsync(QueueParameters p, int port, CancellationToken ct);

        /// <summary>
        /// Creates the default database and user with initial configuration.
        /// </summary>
        /// <param name="p">Queue parameters containing configuration data.</param>
        /// <param name="port">The port number the database service is running on.</param>
        /// <param name="ct">Cancellation token to cancel the operation.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        Task CreateDefaultDatabaseAndUserAsync(QueueParameters p, int port, CancellationToken ct);

        Task CreateUserAsync(string newUsername, string newPassword, string adminUsername, string adminPassword, int port, CancellationToken ct);

        Task RemoveUserAsync(string usernameToRemove, string adminUsername, string adminPassword, int port, CancellationToken ct);

        Task CreateDatabaseAsync(string ownerUsername, string newDatabaseName, string adminUsername, string adminPassword, int port, CancellationToken ct);

        Task RemoveDatabaseAsync(string databaseName, string ownerUsername, string adminUsername, string adminPassword, int port, CancellationToken ct);

        Task<IReadOnlyList<string>> GetTablesAsync(int port, string databaseName, string adminUsername, string adminPassword);

        Task<TableContentResultOld> GetTableContentWithStructureAsync(
            int port,
            string databaseName,
            string adminUsername,
            string adminPassword,
            string tableName);

        Task<TableStructureResult> GetTableStructureAsync(
            int port,
            string databaseName,
            string adminUsername,
            string adminPassword,
            string tableName);

        [Obsolete("Use GetTableCountAsync with FilterGroup instead.")]
        Task<int> GetTableCountAsync(
            int port,
            string databaseName,
            string adminUsername,
            string adminPassword,
            string tableName,
            string? filterSql);

        Task<int> GetTableCountAsync(
            int port,
            string databaseName,
            string adminUsername,
            string adminPassword,
            string tableName,
            FilterGroup? filter);

        [Obsolete("Use GetTableContentAsync with FilterGroup instead.")]
        Task<TableContentResult> GetTableContentAsync(
            int port,
            string databaseName,
            string adminUsername,
            string adminPassword,
            string tableName,
            string? filterSql,
            int? skip,
            int? take);

        Task<TableContentResult> GetTableContentAsync(
            int port,
            string databaseName,
            string adminUsername,
            string adminPassword,
            string tableName,
            FilterGroup? filter,
            int? skip,
            int? take);

        Task UpdateTableRowEntryAsync(
            int port,
            string databaseName,
            string adminUsername,
            string adminPassword,
            TableRowEntryUpdateRequest request);
    }
}
