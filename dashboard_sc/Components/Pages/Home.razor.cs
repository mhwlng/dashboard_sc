using dashboard_sc.Components.Layout;
using dashboard_sc.Models;
using dashboard_sc.Services;
using Google.Protobuf;
using Microsoft.AspNetCore.Components;
using Serilog;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.Json;

namespace dashboard_sc.Components.Pages
{
    public partial class Home
    {

        [Inject] private TelemetryService TelemetryService { get; set; } = null!;

        [Inject] private LayoutService LayoutService { get; set; } = null!;

        [CascadingParameter] public MainLayout Layout { get; set; } = null!;

        [Inject] private NavigationManager NavigationManager { get; set; } = null!;

        public TelemetrySnapshot? Snap { get; set; } = null!;

        public List<string> WebServerUrls { get; set; } = [];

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
            if (string.IsNullOrEmpty(actionName))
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
            TelemetryService.SnapshotUpdated += OnTelemetrySnapshotUpdated;
        }

        private void OnTelemetrySnapshotUpdated(TelemetrySnapshot? snap)
        {
            Snap = snap;

            this.InvokeAsync(this.StateHasChanged);
        }

        public void Dispose()
        {
            TelemetryService.SnapshotUpdated -= OnTelemetrySnapshotUpdated;
        }



      
 

    }
}
