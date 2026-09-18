namespace Astraeus.Blazor.Helpers
{
    public class ClassBuilder
    {
        public static string Build(params string[] classes)
        {
            return string.Join(" ", classes.Where(c => !string.IsNullOrWhiteSpace(c)));
        }
    }
}
