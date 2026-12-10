using Astraeus.Blazor.Components.Modules;
using Astraeus.Blazor.Services;
using Astraeus.Shared.Dtos.Requests;
using Astraeus.Shared.Dtos.Responses;
using Astraeus.Shared.Enums;
using BlazorBootstrap;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using FilterOperator = Astraeus.Shared.Enums.FilterOperator;

namespace Astraeus.Blazor.Components.Pages.Project.TablesNew
{
    public partial class DatabaseTable
    {
        [Inject] protected ApiService ApiService { get; set; } = default!;
        [Inject] protected ToastService ToastService { get; set; } = default!;
        [Inject] protected IJSRuntime JSRuntime { get; set; } = default!;
        [Inject] protected BrowserTimeProvider TimeProvider { get; set; } = default!;

        [Parameter] public Guid ProjectId { get; set; }
        [Parameter] public ProjectPermissionType PermissionType { get; set; }
        //[Parameter] public required ProjectResponse Project { get; set; }
        [Parameter] public Guid DatabaseId { get; set; }
        [Parameter] public string TableName { get; set; } = default!;
        [Parameter] public EventCallback OnNavToggle { get; set; }

        public TableStructureResult? TableStructure { get; set; }
        public TableContentResult? TableContent { get; set; }
        private ContextMenu contextMenu = default!;
        private QuickEdit quickEdit = default!;
        private RemoveRowModal removeRowModal = default!;

        private ElementReference? tableContainer;
        private IJSObjectReference? jsModule;
        private bool markedForUpdate = false;
        private bool Loading = false;

        private readonly TableFilterRequest filterRequest = new()
        {
            Filter = new(),
            Take = 10,
            Skip = 0
        };
        private int CurrentPageNumber => (filterRequest.Skip ?? 0) + 1;
        private int TotalPages = 1;

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                jsModule = await JSRuntime.InvokeAsync<IJSObjectReference>(
                "import",
                "./Components/Pages/Project/TablesNew/DatabaseTable.razor.js");
            }
            if (markedForUpdate)
            {
                await jsModule!.InvokeVoidAsync(
                    "initialize",
                    tableContainer);
                markedForUpdate = false;
            }
        }

        protected override async Task OnParametersSetAsync()
        {
            TableStructure = null;
            TableContent = null;
            filterRequest.Skip = 0;
            filterRequest.Filter = new();
            await InvokeAsync(StateHasChanged);
            await UpdateTableContent();
            markedForUpdate = true;
        }

        private async Task UpdateTableContent()
        {
            if (Loading)
                return;

            Loading = true;
            await InvokeAsync(StateHasChanged);

            var tableStructureResponse = await ApiService.GetTableStructure(ProjectId, DatabaseId, TableName);
            if (tableStructureResponse.Success)
            {
                TableStructure = tableStructureResponse.Data;

                var tableCountResponse = await ApiService.GetTableCount(ProjectId, DatabaseId, TableName, filterRequest);
                if (tableCountResponse.Success)
                {
                    TotalPages = (int)Math.Ceiling((double)tableCountResponse.Data / (filterRequest.Take ?? 1));

                    var tableContentResponse = await ApiService.GetTableContent(ProjectId, DatabaseId, TableName, filterRequest);
                    if (tableContentResponse.Success)
                    {
                        TableContent = tableContentResponse.Data;
                    }
                }
            }

            Loading = false;
            await InvokeAsync(StateHasChanged);
        }

        private async Task OnPageChangedAsync(int newPageNumber)
        {
            await UpdateTableContent();
            filterRequest.Skip = newPageNumber - 1;
        }

        private async Task OnTakeChanged(int? take)
        {
            take = Math.Max(1, take ?? 1);
            filterRequest.Take = take;
            await UpdateTableContent();
        }

        private async Task AddFilter()
        {
            filterRequest.Filter ??= new();
            var field = TableStructure?.Columns.FirstOrDefault()?.ColumnName ?? string.Empty;

            if (filterRequest.Filter.Rules.Count >= 5)
                return;

            filterRequest.Filter.Rules.Add(new FilterRule
            {
                Field = field,
                Operator = FilterOperator.Equals,
                Value = string.Empty
            });
            //await UpdateTableContent();
        }

        private async Task RemoveFilter(FilterRule rule)
        {
            if (filterRequest.Filter != null)
            {
                filterRequest.Filter.Rules.Remove(rule);
                await UpdateTableContent();

                if (filterRequest.Filter.Rules.Count == 1)
                    filterRequest.Filter.Operator = LogicalOperator.And;
            }
        }

        private async Task ShowRowEdit(TableRow row)
        {
            if (!PermissionType.HasPermission(ProjectPermissionType.Write))
                return;

            // await RowEdit.ShowAsync(row);
        }

        private async Task ShowQuickEdit(Dictionary<string, object?> primaryKeys, TableRowEntry rowEntry, string elementId)
        {
            if (!PermissionType.HasPermission(ProjectPermissionType.Write))
                return;

            var columnDefinition = TableStructure?.Columns.FirstOrDefault(c => c.ColumnName == rowEntry.ColumnName);

            if (columnDefinition != null)
            {
                await quickEdit.ShowAsync(primaryKeys, rowEntry, columnDefinition, elementId);
            }
        }

        private async Task ShowRowRemove(TableRow row)
        {
            if (!PermissionType.HasPermission(ProjectPermissionType.Write))
                return;

            await removeRowModal.ShowAsync();
        }

        private async Task OnRowValueChanged()
        {
            await UpdateTableContent();
        }

        private async Task CopyToClipboard(string text, string Message)
        {
            await JSRuntime.InvokeVoidAsync("navigator.clipboard.writeText", text);
            ToastService.Notify(new ToastMessage
            {
                Type = ToastType.Success,
                Title = "Copy Success",
                HelpText = TimeProvider.GetLocalNow().ToString("f"),
                Content = new RenderFragment(builder =>
                {
                    builder.AddMarkupContent(1, Message);
                })
            });
        }

        private async Task ToggleNavigation()
        {
            if (OnNavToggle.HasDelegate)
            {
                await OnNavToggle.InvokeAsync();
            }
        }
    }
}
