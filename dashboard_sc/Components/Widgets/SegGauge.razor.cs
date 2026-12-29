using dashboard_sc.Components.Layout;
using dashboard_sc.Models;
using dashboard_sc.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using System.Globalization;


namespace dashboard_sc.Components.Widgets
{
    public partial class SegGauge
    {
        [Inject] private TelemetryService TelemetryService { get; set; } = null!;

        [Inject] private LayoutService LayoutService { get; set; } = null!;

        [CascadingParameter] public MainLayout Layout { get; set; } = null!;

        [Inject] private NavigationManager NavigationManager { get; set; } = null!;

        private TelemetrySnapshot? Snap { get; set; } = null!;

        [Parameter] public required string Id { get; set; }

        [Parameter] public required string Key { get; set; }
        [Parameter] public required string Label { get; set; }

        [Parameter] public string Scale { get; set; } = "level";

        private float? Current { get; set; } = null;
        private string? Text { get; set; } = "0";


        private const int NumSegments = 20;


        public static class Colors
        {
            public const string Nominal = "#00eebc";
            public const string Caution = "#f0b430";
            public const string Warning = "#ef4442";
        }

        private static string FillColor(string scale, double v) => scale switch
        {
            "level" => v > 0.6 ? Colors.Nominal : v > 0.3 ? Colors.Caution : Colors.Warning,
            "load" => v < 0.6 ? Colors.Nominal : v < 0.85 ? Colors.Caution : Colors.Warning,
            "progress" => v >= 0.999 ? Colors.Nominal : Colors.Caution,
            _ => throw new ArgumentOutOfRangeException(nameof(scale), scale, null)
        };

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
                "hull" => Snap?.HullHealthPct ?? 0,
                "shield" => Snap?.ShieldLevelPct ?? 0,
                "output" => Snap?.BoostOutputPct ?? 0,
                "reserves" => Snap?.BoostReservesPct ?? 0,
                _ => (float)0.0
            };

            Text = ((Current ?? 0).ToString("0", CultureInfo.InvariantCulture) ?? "0") + "%";

            Current = (float?)(Current / 100.0);

            this.InvokeAsync(this.StateHasChanged);
        }

        public void Dispose()
        {
            TelemetryService.SlowSnapshotUpdated -= OnTelemetrySlowSnapshotUpdated;
        }

    }
}
