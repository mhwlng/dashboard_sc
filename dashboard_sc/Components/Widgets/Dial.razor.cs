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
    public partial class Dial
    {
        [Inject] private TelemetryService TelemetryService { get; set; } = null!;

        [Inject] private LayoutService LayoutService { get; set; } = null!;

        [CascadingParameter] public MainLayout Layout { get; set; } = null!;

        [Inject] private NavigationManager NavigationManager { get; set; } = null!;
        [Inject] private IJSRuntime? MyJsRuntime { get; set; }

        [Parameter] public required string Id { get; set; }

        [Parameter] public required TelemetrySnapshot? Data { get; set; } = null!;

        [Parameter] public required float Max { get; set; }
        [Parameter] public bool? BodyTemp { get; set; } = false;
        [Parameter] public required string Label { get; set; }
        [Parameter] public required string Unit { get; set; }

        [Parameter] public required string Key { get; set; }

        private float? Current { get; set; } = 0;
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
                            .InvokeAsync<IJSObjectReference>("import", "./Components/Widgets/Dial.razor.js")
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
                        Current,
                        Max,
                        BodyTemp,
                        Label,
                        Text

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

        protected override void OnParametersSet()
        {

            Current = Key switch
            {
                "health" => Data?.HealthPct ?? 0,
                "oxygen" => Data?.OxygenPct ?? 0,
                "hunger" => Data?.HungerPct ?? 0,
                "thirst" => Data?.ThirstPct ?? 0,
                "bodytemp" => Data?.BodyTempC ?? 0,
                _ => (float)0.0
            };

            Text = ((Current ?? 0).ToString("0.0", CultureInfo.InvariantCulture) ?? "0.0") + Unit;


        }
    }
}
