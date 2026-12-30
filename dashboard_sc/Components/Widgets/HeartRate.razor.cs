using dashboard_sc.Components.Layout;
using dashboard_sc.Models;
using dashboard_sc.Services;
using Google.Protobuf.WellKnownTypes;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.JSInterop;
using MudBlazor.Extensions;
using System.Globalization;
using static System.Runtime.InteropServices.JavaScript.JSType;


namespace dashboard_sc.Components.Widgets
{
    public partial class HeartRate
    {
        [Inject] private TelemetryService TelemetryService { get; set; } = null!;

        [Inject] private LayoutService LayoutService { get; set; } = null!;

        [CascadingParameter] public MainLayout Layout { get; set; } = null!;

        [Inject] private NavigationManager NavigationManager { get; set; } = null!;


        [Inject] private IJSRuntime? MyJsRuntime { get; set; }

        [Parameter] public required string Id { get; set; }

        [Parameter] public required TelemetrySnapshot? Data { get; set; } = null!;

        private Task<IJSObjectReference>? _moduleReference;
        private Task<IJSObjectReference>? ModuleReference
        {
            get
            {
                try
                {
                    if (MyJsRuntime != null)
                        return _moduleReference ??= MyJsRuntime
                            .InvokeAsync<IJSObjectReference>("import", "./Components/Widgets/HeartRate.razor.js")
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
                        Data?.HeartRate ?? 0,
                        ((Data?.HeartRate ?? 0).ToString("0", CultureInfo.InvariantCulture) ?? "0") + " BPM"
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


    }
}
