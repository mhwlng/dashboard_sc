using dashboard_sc.Components.Layout;
using dashboard_sc.Models;
using dashboard_sc.Services;
using Google.Protobuf.WellKnownTypes;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor.Extensions;
using System.Globalization;


namespace dashboard_sc.Components.Widgets
{
    public partial class GForceDial
    {
        [Inject] private TelemetryService TelemetryService { get; set; } = null!;

        [Inject] private LayoutService LayoutService { get; set; } = null!;

        [CascadingParameter] public MainLayout Layout { get; set; } = null!;

        [Inject] private NavigationManager NavigationManager { get; set; } = null!;

        private TelemetrySnapshot? Snap { get; set; } = null!;

        [Inject] private IJSRuntime? MyJsRuntime { get; set; }

        [Parameter] public required string Id { get; set; }

        private Task<IJSObjectReference>? _moduleReference;
        private Task<IJSObjectReference>? ModuleReference
        {
            get
            {
                try
                {
                    if (MyJsRuntime != null)
                        return _moduleReference ??= MyJsRuntime
                            .InvokeAsync<IJSObjectReference>("import", "./Components/Widgets/GForceDial.razor.js")
                            .AsTask();
                }
                catch
                {
                    // do nothing
                }

                return null;
            }
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            await base.OnAfterRenderAsync(firstRender);
            if (firstRender)
            {
                await Init(
                    Id
                );
                
                //StateHasChanged();
            }

            try
            {
                if (ModuleReference != null)
                {
                    var module = await ModuleReference;

                    await module.InvokeVoidAsync("SetValues", 
                       Id,
                       Snap?.CurrentG ?? 0,
                       Snap?.PeakG ?? 0,
                       (Snap?.CurrentG ?? 0).ToString("0.0", CultureInfo.InvariantCulture) ?? "0.0",
                       ((Snap?.PeakG ?? 0).ToString("0.0", CultureInfo.InvariantCulture) ?? "0.0") + " G"
                    );
                }
            }
            catch
            {
                // do nothing
            }
        }

        async Task Init(string id)
        {
            try
            {
                if (ModuleReference != null)
                {
                    var module = await ModuleReference;

                    await module.InvokeVoidAsync("Init",
                        id

                    );
                }
            }
            catch
            {
                // do nothing
            }
        }

        protected override void OnInitialized()
        {
            TelemetryService.FastSnapshotUpdated += OnTelemetryFastSnapshotUpdated;
        }

        private void OnTelemetryFastSnapshotUpdated(TelemetrySnapshot? snap)
        {
            Snap = snap;

            this.InvokeAsync(this.StateHasChanged);
        }

        public void Dispose()
        {
            TelemetryService.FastSnapshotUpdated -= OnTelemetryFastSnapshotUpdated;
        }

        public async ValueTask DisposeAsync()
        {
            if (_moduleReference != null)
            {
                var module = await _moduleReference;
                await module.DisposeAsync();
            }
        }
    }
}
