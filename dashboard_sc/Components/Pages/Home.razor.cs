using dashboard_sc.Components.Layout;
using dashboard_sc.Models;
using dashboard_sc.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Serilog;

namespace dashboard_sc.Components.Pages
{
    public partial class Home
    {

        [Inject] private TelemetryService TelemetryService { get; set; } = null!;

        [Inject] private LayoutService LayoutService { get; set; } = null!;

        [CascadingParameter] public MainLayout Layout { get; set; } = null!;

        [Inject] private NavigationManager NavigationManager { get; set; } = null!;

        private TelemetrySnapshot? Data { get; set; } = null!;

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            await base.OnAfterRenderAsync(firstRender);
            if (firstRender)
            {
                //var ls = TelemetryService.LatestSnapshot;


                //StateHasChanged();
            }
         

        }

        private async Task<ActionResultInfo?> Action(string actionName, uint holdMs = 0)
        {
            if (!string.IsNullOrEmpty(actionName))
            {
                return await TelemetryService.TriggerActionAsync(actionName, holdMs);
            }

            return null;
        }

        private async Task ListActions()
        {
            var actions = await TelemetryService.ListTriggerableActionsAsync();
            if (actions.Count == 0)
            {

                return;
            }

            foreach (var a in actions)
            {
                Log.Information($"{a.Category} {a.ActionName} {(a.Holdable ? "(holdable)" : "")}");
            }
        }


        protected override void OnInitialized()
        {
            TelemetryService.FastSnapshotUpdated += OnTelemetryFastSnapshotUpdated;

        }


        private void OnTelemetryFastSnapshotUpdated(TelemetrySnapshot? snap)
        {
            Data = snap;

            this.InvokeAsync(this.StateHasChanged);
        }
        public void Dispose()
        {
            TelemetryService.FastSnapshotUpdated -= OnTelemetryFastSnapshotUpdated;
        }


        private async Task ToggleLights()
        {
            await Action("v_lights");


        }


      
    }
}
