namespace Astraeus.Blazor.Components.Modules
{
    public class ContextActionContext
    {
        public object Item { get; set; } = default!;
        public Func<Task> CloseMenuAsync { get; set; } = default!;
    }
}
