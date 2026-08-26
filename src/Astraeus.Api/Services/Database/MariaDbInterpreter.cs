using Astraeus.Api.Models.Configuration;
using Microsoft.Extensions.Options;

namespace Astraeus.Api.Services.Database
{
    public class MariaDbInterpreter(IOptions<NetworkSettings> network) : MySqlInterpreter(network)
    {
        // Can be empty – inherits everything from MySqlInterpreter
        // This is because MariaDB is compatible with MySQL, so the same logic applies.
        // If there are any MariaDB-specific behaviors in the future, they can be added here.
    }
}
