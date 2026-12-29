using dashboard_sc.Components.Layout;
using dashboard_sc.Models;
using dashboard_sc.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using System.Globalization;


namespace dashboard_sc.Components.Widgets
{
    public partial class Chip
    {
        [Inject] private TelemetryService TelemetryService { get; set; } = null!;

        [Inject] private LayoutService LayoutService { get; set; } = null!;

        [CascadingParameter] public MainLayout Layout { get; set; } = null!;

        [Inject] private NavigationManager NavigationManager { get; set; } = null!;

        private TelemetrySnapshot? Snap { get; set; } = null!;

        [Parameter] public required string Key { get; set; }
        [Parameter] public required string Label { get; set; }

        private string CurrentStyle { get; set; } = "-";

        private string? Current { get; set; } = "-";

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            await base.OnAfterRenderAsync(firstRender);
            if (firstRender)
            {
              
                
                //StateHasChanged();
            }

         
        }

        protected override void OnInitialized()
        {
            TelemetryService.SlowSnapshotUpdated += OnTelemetrySlowSnapshotUpdated;
        }

        private void OnTelemetrySlowSnapshotUpdated(TelemetrySnapshot? snap)
        {
            Snap = snap;

            Current = Key switch
            {
                "mode" => Snap?.MasterMode,
                "spool" => Snap?.MasterModeSpooled == true ? "READY" : "SPOOLING",
                _ => "-"
            };

            CurrentStyle = Key switch
            {
                "mode" => Snap?.MasterMode == "-" ? "off" : "nominal",
                "spool" => Snap?.MasterModeSpooled == true ? "nominal" : "caution",
                _ => "-"
            };

            this.InvokeAsync(this.StateHasChanged);
        }

        public void Dispose()
        {
            TelemetryService.SlowSnapshotUpdated -= OnTelemetrySlowSnapshotUpdated;
        }

      
    }
}
