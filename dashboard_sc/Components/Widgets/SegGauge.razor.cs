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
    public partial class SegGauge
    {
        [Inject] private TelemetryService TelemetryService { get; set; } = null!;

        [Inject] private LayoutService LayoutService { get; set; } = null!;

        [CascadingParameter] public MainLayout Layout { get; set; } = null!;

        [Inject] private NavigationManager NavigationManager { get; set; } = null!;

        private TelemetrySnapshot? Snap { get; set; } = null!;

        [Inject] private IJSRuntime? MyJsRuntime { get; set; }

        [Parameter] public required string Id { get; set; }

        [Parameter] public required string Key { get; set; }
        [Parameter] public required string Label { get; set; }

        [Parameter] public string Scale { get; set; } = "level";

        private float? Current { get; set; } = null;
        private string? Text { get; set; } = "0";


        private Task<IJSObjectReference>? _moduleReference;
        private Task<IJSObjectReference>? ModuleReference
        {
            get
            {
                try
                {
                    if (MyJsRuntime != null)
                        return _moduleReference ??= MyJsRuntime
                            .InvokeAsync<IJSObjectReference>("import", "./Components/Widgets/SegGauge.razor.js")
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
                    Id,
                    Label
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
                       Current,
                       Text,
                       Scale
                    );
                }
            }
            catch
            {
                // do nothing
            }
        }

        async Task Init(string id, string label)
        {
            try
            {
                if (ModuleReference != null)
                {
                    var module = await ModuleReference;

                    await module.InvokeVoidAsync("Init",
                        id,
                        label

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
            TelemetryService.SnapshotUpdated += OnTelemetrySnapshotUpdated;
        }

        private void OnTelemetrySnapshotUpdated(TelemetrySnapshot? snap)
        {
            Snap = snap;

            Current = Key switch
            {
                "Hull" => Snap?.HullHealthPct ?? 0,
                "Shield" => Snap?.ShieldLevelPct ?? 0,
                "Output" => Snap?.BoostOutputPct ?? 0,
                "Reserves" => Snap?.BoostReservesPct ?? 0,
                _ => (float)0.0
            };

            Text = ((Current ?? 0).ToString("0", CultureInfo.InvariantCulture) ?? "0") + "%";

            Current = (float?)(Current / 100.0);

            this.InvokeAsync(this.StateHasChanged);
        }

        public void Dispose()
        {
            TelemetryService.SnapshotUpdated -= OnTelemetrySnapshotUpdated;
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
