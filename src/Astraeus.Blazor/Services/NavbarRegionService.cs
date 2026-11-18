using Microsoft.AspNetCore.Components;

namespace Astraeus.Blazor.Services
{
    public sealed class NavbarRegionService
    {
        private readonly List<RenderFragment> _items = new();

        public IReadOnlyList<RenderFragment> Items => _items;

        public void Add(RenderFragment fragment)
        {
            _items.Add(fragment);
            NotifyOnChange();
        }

        public void Update()
        {
            NotifyOnChange();
        }

        public void Remove(RenderFragment fragment)
        {
            _items.Remove(fragment);
            NotifyOnChange();
        }

        // Notification event to notify subscribers when the items change
        public event Action? OnChange;

        private void NotifyOnChange()
        {
            OnChange?.Invoke();
        }
    }
}
