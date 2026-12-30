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
    public partial class StatusCell
    {
        [Inject] private TelemetryService TelemetryService { get; set; } = null!;

        [Inject] private LayoutService LayoutService { get; set; } = null!;

        [CascadingParameter] public MainLayout Layout { get; set; } = null!;

        [Inject] private NavigationManager NavigationManager { get; set; } = null!;

        [Parameter] public required TelemetrySnapshot? Data { get; set; } = null!;

        [Parameter] public required string Key { get; set; }
        [Parameter] public required string Label { get; set; }

        private AvailabilitySnapshot? Current { get; set; } = new AvailabilitySnapshot() { Active = false, Enabled = false};

        private bool? CurrentStyle { get; set; } = false;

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
                "powerplants" => new AvailabilitySnapshot() { Active = Data?.PowerPlantsOn ?? false, Enabled = Data?.PowerPlantsOn ?? false },
                "engines" => new AvailabilitySnapshot() { Active = Data?.EnginesOn ?? false, Enabled = Data?.EnginesOn ?? false },
                "weapons" => new AvailabilitySnapshot() { Active = Data?.WeaponsPowerOn ?? false, Enabled = Data?.WeaponsPowerOn ?? false },
                "coolers" => new AvailabilitySnapshot() { Active = Data?.CoolersOn ?? false, Enabled = Data?.CoolersOn ?? false },
                "lifesupport" => new AvailabilitySnapshot() { Active = Data?.LifeSupportOn ?? false, Enabled = Data?.LifeSupportOn ?? false },
                "gravitygen" => new AvailabilitySnapshot() { Active = Data?.GravityGeneratorsOn ?? false, Enabled = Data?.GravityGeneratorsOn ?? false },
                "sensors" => new AvailabilitySnapshot() { Active = Data?.SensorsOn ?? false, Enabled = Data?.SensorsOn ?? false },
                "shieldgen" => new AvailabilitySnapshot() { Active = Data?.ShieldsPowerOn ?? false, Enabled = Data?.ShieldsPowerOn ?? false },
                "shieldemit" => new AvailabilitySnapshot() { Active = Data?.ShieldEmittersOn ?? false, Enabled = Data?.ShieldEmittersOn ?? false },
                "coupled" => Data?.FlightSettings?.IfcsCoupled,
                "esp" => Data?.FlightSettings?.IfcsEsp,
                "gravcomp" => Data?.FlightSettings?.IfcsGravityComp,
                "gsafe" => Data?.FlightSettings?.IfcsGSafe,
                "cruise" => Data?.FlightSettings?.IfcsCruiseMode,
                "spacebrakeboost" => new AvailabilitySnapshot() { Active = Data?.FlightSettings?.SpacebrakeEnablesBoost ?? false, Enabled = Data?.FlightSettings?.SpacebrakeEnablesBoost ?? false },
                "speedlimiter" => Data?.FlightSettings?.IfcsSpeedLimiter,
                "proxassist" => Data?.FlightSettings?.IfcsProximityAssist,
                "proxlanding" => Data?.FlightSettings?.IfcsProximityAssistLanding,
                "stability" => Data?.FlightSettings?.IfcsStability,
                "core" => Data?.FlightSettings?.IfcsCore,
                "hudscm" => new AvailabilitySnapshot() { Active = Data?.FlightSettings?.AdvancedHudScm ?? false, Enabled = Data?.FlightSettings?.AdvancedHudScm ?? false },
                "hudnav" => new AvailabilitySnapshot() { Active = Data?.FlightSettings?.AdvancedHudNav ?? false, Enabled = Data?.FlightSettings?.AdvancedHudNav ?? false },
                "hudlabels" => new AvailabilitySnapshot() { Active = Data?.FlightSettings?.AdvancedHudLabels ?? false, Enabled = Data?.FlightSettings?.AdvancedHudLabels ?? false },
                "coursepred" => new AvailabilitySnapshot() { Active = Data?.FlightSettings?.CoursePrediction ?? false, Enabled = Data?.FlightSettings?.CoursePrediction ?? false },
                "windcomp" => Data?.FlightSettings?.IfcsWindComp,
                "gsafeboostoff" => new AvailabilitySnapshot() { Active = Data?.FlightSettings?.GSafeDisabledByBoost ?? false, Enabled = Data?.FlightSettings?.GSafeDisabledByBoost ?? false },
                "cmdbehaviour" => Data?.FlightSettings?.IfcsCommandBehaviour,

                "fallbackconvergencedistance" => new AvailabilitySnapshot() { Active = Data?.WeaponsSettings?.FallbackConvergenceDistance ?? false, Enabled = Data?.WeaponsSettings?.FallbackConvergenceDistance ?? false },
                "magnifiedui" => new AvailabilitySnapshot() { Active = Data?.WeaponsSettings?.MagnifiedUi ?? false, Enabled = Data?.WeaponsSettings?.MagnifiedUi ?? false },
                "precisionlines" => new AvailabilitySnapshot() { Active = Data?.WeaponsSettings?.PrecisionLines ?? false, Enabled = Data?.WeaponsSettings?.PrecisionLines ?? false },
                "staggeredfire" => new AvailabilitySnapshot() { Active = Data?.WeaponsSettings?.StaggeredFire ?? false, Enabled = Data?.WeaponsSettings?.StaggeredFire ?? false },
                "uselagpips" => new AvailabilitySnapshot() { Active = Data?.WeaponsSettings?.UseLagPips ?? false, Enabled = Data?.WeaponsSettings?.UseLagPips ?? false },
                "usesinglepips" => new AvailabilitySnapshot() { Active = Data?.WeaponsSettings?.UseSinglePips ?? false, Enabled = Data?.WeaponsSettings?.UseSinglePips ?? false },
                "usefadingpips" => new AvailabilitySnapshot() { Active = Data?.WeaponsSettings?.UseFadingPips ?? false, Enabled = Data?.WeaponsSettings?.UseFadingPips ?? false },
                "gimbalslocked" => new AvailabilitySnapshot() { Active = Data?.WeaponsSettings?.GimbalsLocked ?? false, Enabled = Data?.WeaponsSettings?.GimbalsLocked ?? false },

                _ => new AvailabilitySnapshot() { Active = false, Enabled = false }
            };


            return base.SetParametersAsync(ParameterView.Empty);
        }

    }
}
