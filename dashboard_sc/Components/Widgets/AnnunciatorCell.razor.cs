using dashboard_sc.Components.Layout;
using dashboard_sc.Models;
using dashboard_sc.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using System.Buffers;
using System.Globalization;


namespace dashboard_sc.Components.Widgets
{
    public partial class AnnunciatorCell
    {
        [Inject] private TelemetryService TelemetryService { get; set; } = null!;

        [Inject] private LayoutService LayoutService { get; set; } = null!;

        [CascadingParameter] public MainLayout Layout { get; set; } = null!;

        [Inject] private NavigationManager NavigationManager { get; set; } = null!;

        [Parameter] public required TelemetrySnapshot? Data { get; set; } = null!;

        [Parameter] public required string Key { get; set; }
        [Parameter] public required string Label { get; set; }

        private AnnunciatorLevel? Current { get; set; } = AnnunciatorLevel.Unspecified;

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
                "pwr" => Data?.Annunciators?.Pwr,
                "wpn" => Data?.Annunciators?.Wpn,
                "thr" => Data?.Annunciators?.Thr,
                "shld" => Data?.Annunciators?.Shld,
                "cool" => Data?.Annunciators?.Cool,
                "qdrv" => Data?.Annunciators?.Qdrv,
                "radr" => Data?.Annunciators?.Radr,
                "prox" => Data?.Annunciators?.Prox,
                "hit" => Data?.Annunciators?.Hit,
                "misl" => Data?.Annunciators?.Misl,

                "gear" =>
                    Data?.LandingGearState switch
                    {
                        "" => AnnunciatorLevel.Unspecified,
                        "Deploying" => AnnunciatorLevel.MinorFlashing,
                        "Retracting" => AnnunciatorLevel.MinorFlashing,
                        "Down" => AnnunciatorLevel.Nominal,
                        _ => AnnunciatorLevel.Off
                    }, //   "Up",  "Deploying",  "Down", "Retracting",
                "vtol" =>
                    Data?.VtolState switch
                    {
                        "" => AnnunciatorLevel.Unspecified,
                        "Deploying" => AnnunciatorLevel.MinorFlashing,
                        "Retracting" => AnnunciatorLevel.MinorFlashing,
                        "Down" => AnnunciatorLevel.Nominal,
                        _ => AnnunciatorLevel.Off
                    }, //   "Up",  "Deploying",  "Down", "Retracting",
                "xform" =>
                    Data?.TransformationState switch
                    {
                        "" => AnnunciatorLevel.Unspecified,
                        "Deploying" => AnnunciatorLevel.MinorFlashing,
                        "Retracting" => AnnunciatorLevel.MinorFlashing,
                        "Down" => AnnunciatorLevel.Nominal,
                        _ => AnnunciatorLevel.Off
                    }, //   "Up",  "Deploying",  "Down", "Retracting",

                "doors" => Data?.DoorsOpenState == "Open" ? AnnunciatorLevel.Nominal : AnnunciatorLevel.Off, //  "Open" : "Closed";
                "locks" => Data?.DoorsLockState == "Locked" ? AnnunciatorLevel.Nominal : AnnunciatorLevel.Off, // "Locked" : "Unlocked";

                "lamp" => Data?.FlightSettings?.FlightLightAmplification == true ? AnnunciatorLevel.Nominal : AnnunciatorLevel.Off,
                "lights" => Data?.LightsEnabled == true ? AnnunciatorLevel.Nominal : AnnunciatorLevel.Off,

                _ => AnnunciatorLevel.Off
            };

            return base.SetParametersAsync(ParameterView.Empty);
        }

    }
}
