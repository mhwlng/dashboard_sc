using System.Globalization;
using dashboard_sc.Components.Layout;
using dashboard_sc.Models;
using dashboard_sc.Services;
using Google.Protobuf.WellKnownTypes;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;


namespace dashboard_sc.Components.Widgets
{
    public partial class AltitudeTape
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
                            .InvokeAsync<IJSObjectReference>("import", "./Components/Widgets/AltitudeTape.razor.js")
                            .AsTask();
                }
                catch
                {
                    // do nothing
                }

                return null;
            }
        }


        private static string FormatNumber(float num)
        {
            if (num >= 1000000)
            {
                return (num / 1000000D).ToString("0.#M", CultureInfo.InvariantCulture);
            }
            else if (num >= 10000)
            {
                return (num / 1000D).ToString("0.#k", CultureInfo.InvariantCulture);
            }

            return num.ToString("#,0", CultureInfo.InvariantCulture);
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
                        Snap?.AltitudeM ?? 0,
                        Snap?.RadarAltitudeM ?? 0,
                        Snap?.VerticalSpeedMs ?? 0,
                        FormatNumber(Snap?.AltitudeM ?? 0),
                        (Snap?.RadarAltitudeM ?? 0).ToString("0.0", CultureInfo.InvariantCulture) ?? "0",
                        ((Snap?.VerticalSpeedMs ?? 0)+ 0.001).ToString("0.0", CultureInfo.InvariantCulture) ?? "0"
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
