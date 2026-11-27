using Astraeus.Blazor.Components.Modules;
using Astraeus.Blazor.Components.Pages.Project.Tables;
using Astraeus.Blazor.Services;
using Astraeus.Shared.Dtos.Responses;
using Astraeus.Shared.Enums;
using BlazorBootstrap;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Astraeus.Blazor.Components.Pages.Project.TablesNew
{
    public partial class TablesNewPage : IAsyncDisposable
    {
        [Inject] protected ApiService ApiService { get; set; } = default!;
        [Inject] protected ToastService ToastService { get; set; } = default!;
        [Inject] protected IJSRuntime JSRuntime { get; set; } = default!;

        [Parameter] public required ProjectResponse Project { get; set; }

        private OffcanvasResponsive sidebarOffcanvas = default!;
        private ContextMenu contextMenu = default!;
        private StructureModal StructureModal = default!;

        private bool loading = true;
        private Timer statusTimer { get; set; } = default!;

        private List<DatabaseResponse> Databases = [];
        private string SelectedDatabaseId = string.Empty;

        private List<string> DbTables = [];
        private string? SelectedTableName;

        protected override async Task OnInitializedAsync()
        {
            statusTimer = new Timer(async _ =>
            {
                var statusResponse = await ApiService.GetProjectContainerStatus(Project.Id);
                if (statusResponse.Success)
                {
                    var state = statusResponse.Data?.State ?? ContainerState.Pending;
                    if (state != ContainerState.Pending && state != ContainerState.Starting)
                    {
                        await InvokeAsync(LoadTables);
                        await InvokeAsync(StateHasChanged);
                        statusTimer.Dispose();
                    }
                }
            }, null, TimeSpan.Zero, TimeSpan.FromSeconds(1));
        }

        private async Task LoadTables()
        {
            var response = await ApiService.GetProjectDatabases(Project.Id);
            if (response.Success)
            {
                Databases = response.Data ?? [];
                SelectedDatabaseId = Databases.First().Id.ToString();

                var tablesResponse = await ApiService.GetDatabaseTables(Project.Id, Guid.Parse(SelectedDatabaseId));
                if (tablesResponse.Success)
                {
                    DbTables = tablesResponse.Data ?? [];
                }
            }
            loading = false;
        }

        private async Task OnDatabaseChanged(string selectedDbId)
        {
            SelectedDatabaseId = selectedDbId;
            SelectedTableName = null;

            var tablesResponse = await ApiService.GetDatabaseTables(Project.Id, Guid.Parse(SelectedDatabaseId));
            if (tablesResponse.Success)
            {
                DbTables = tablesResponse.Data ?? [];
            }
        }

        private async Task OnTableSelected(string table)
        {
            await HideSidebarOffcanvas().ConfigureAwait(false);

            SelectedTableName = table;
        }

        public ValueTask DisposeAsync()
        {
            statusTimer?.Dispose();
            return ValueTask.CompletedTask;
        }

        private async Task ShowSidebarOffcanvas()
        {
            await sidebarOffcanvas.ShowAsync();
        }

        private async Task HideSidebarOffcanvas()
        {
            await sidebarOffcanvas.HideAsync();
        }

        private async Task ShowStructureModal(string table)
        {
            var tableStructureResponse = await ApiService.GetTableStructure(Project.Id, Guid.Parse(SelectedDatabaseId), table);
            if (tableStructureResponse.Success)
            {
                //await HideSidebarOffcanvas().ConfigureAwait(false);
                await StructureModal.ShowAsync(table, tableStructureResponse.Data);
            }
        }
    }
}
