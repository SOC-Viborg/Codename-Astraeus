namespace Astraeus.Api.Models.Encrypted
{
    public class DatabaseValues
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;

        public static DatabaseValues GenerateRandom()
        {
            var random = new Random();
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";

            var username = new string(Enumerable.Repeat(chars, 10)
                .Select(s => s[random.Next(s.Length)]).ToArray());
            var password = new string(Enumerable.Repeat(chars, 10)
                .Select(s => s[random.Next(s.Length)]).ToArray());

            return new DatabaseValues { Username = username, Password = password };
        }
    }
}
