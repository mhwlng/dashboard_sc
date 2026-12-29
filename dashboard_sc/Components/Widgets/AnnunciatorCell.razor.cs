using dashboard_sc.Components.Layout;
using dashboard_sc.Models;
using dashboard_sc.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using System.Globalization;


namespace dashboard_sc.Components.Widgets
{
    public partial class AnnunciatorCell
    {
        [Inject] private TelemetryService TelemetryService { get; set; } = null!;

        [Inject] private LayoutService LayoutService { get; set; } = null!;

        [CascadingParameter] public MainLayout Layout { get; set; } = null!;

        [Inject] private NavigationManager NavigationManager { get; set; } = null!;

        private TelemetrySnapshot? Snap { get; set; } = null!;

        [Parameter] public required string Key { get; set; }
        [Parameter] public required string Label { get; set; }

        private AnnunciatorLevel? Current { get; set; } = AnnunciatorLevel.Off;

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

            /*
               <div class="ann-cell ann-nominal"><span class="ann-label">PWR</span></div>
               <div class="ann-cell ann-caution"><span class="ann-label">WPN</span></div>
               <div class="ann-cell"><span class="ann-label">COOL</span></div>
               <div class="ann-cell"><span class="ann-label">QDRV</span></div>

             */


            Current = Key switch
            {
                "pwr" => Snap?.Annunciators?.Pwr,
                "wpn"  => Snap?.Annunciators?.Wpn,
                "thr" => Snap?.Annunciators?.Thr,
                "shld" => Snap?.Annunciators?.Shld,
                "cool" => Snap?.Annunciators?.Cool,
                "qdrv" => Snap?.Annunciators?.Qdrv,
                "radr" => Snap?.Annunciators?.Radr,
                "prox" => Snap?.Annunciators?.Prox,
                "hit" => Snap?.Annunciators?.Hit,
                "misl" => Snap?.Annunciators?.Misl,
                _ => AnnunciatorLevel.Off
            };

            this.InvokeAsync(this.StateHasChanged);
        }

        public void Dispose()
        {
            TelemetryService.SlowSnapshotUpdated -= OnTelemetrySlowSnapshotUpdated;
        }

    }
}
