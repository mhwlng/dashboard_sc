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

        [Parameter] public required TelemetrySnapshot? Data { get; set; } = null!;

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

        public override Task SetParametersAsync(ParameterView parameters)
        {
            parameters.SetParameterProperties(this);

            Current = Key switch
            {
                "mode" => Data?.MasterMode,
                "spool" => Data?.MasterModeSpooled == true ? "READY" : "SPOOLING",
                _ => "-"
            };

            CurrentStyle = Key switch
            {
                "mode" => Data?.MasterMode == "-" ? "off" : "nominal",
                "spool" => Data?.MasterModeSpooled == true ? "nominal" : "caution",
                _ => "-"
            };

            return base.SetParametersAsync(ParameterView.Empty);
        }

      
    }
}
