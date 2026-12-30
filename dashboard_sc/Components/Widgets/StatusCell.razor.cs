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

        private TelemetrySnapshot? Snap { get; set; } = null!;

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


        protected override void OnInitialized()
        {
            TelemetryService.SlowSnapshotUpdated += OnTelemetrySlowSnapshotUpdated;
        }

        private void OnTelemetrySlowSnapshotUpdated(TelemetrySnapshot? snap)
        {
            Snap = snap;

            Current = Key switch
            {
                "powerplants" => new AvailabilitySnapshot() { Active = Snap?.PowerPlantsOn ?? false, Enabled = Snap?.PowerPlantsOn ?? false },
                "engines"  => new AvailabilitySnapshot() { Active = Snap?.EnginesOn ?? false, Enabled = Snap?.EnginesOn ?? false },
                "weapons"  => new AvailabilitySnapshot() { Active = Snap?.WeaponsPowerOn ?? false, Enabled = Snap?.WeaponsPowerOn ?? false },
                "coolers"  => new AvailabilitySnapshot() { Active = Snap?.CoolersOn ?? false, Enabled = Snap?.CoolersOn ?? false },
                "lifesupport"  => new AvailabilitySnapshot() { Active = Snap?.LifeSupportOn ?? false, Enabled = Snap?.LifeSupportOn ?? false },
                "gravitygen"  => new AvailabilitySnapshot() { Active = Snap?.GravityGeneratorsOn ?? false, Enabled = Snap?.GravityGeneratorsOn ?? false },
                "sensors"  => new AvailabilitySnapshot() { Active = Snap?.SensorsOn ?? false, Enabled = Snap?.SensorsOn ?? false },
                "shieldgen"  => new AvailabilitySnapshot() { Active = Snap?.ShieldsPowerOn ?? false, Enabled = Snap?.ShieldsPowerOn ?? false },
                "shieldemit" => new AvailabilitySnapshot() { Active = Snap?.ShieldEmittersOn ?? false, Enabled = Snap?.ShieldEmittersOn ?? false },
                "coupled"  => Snap?.FlightSettings?.IfcsCoupled,
                "esp"  => Snap?.FlightSettings?.IfcsEsp,
                "gravcomp"  => Snap?.FlightSettings?.IfcsGravityComp,
                "gsafe"  => Snap?.FlightSettings?.IfcsGSafe,
                "cruise"  => Snap?.FlightSettings?.IfcsCruiseMode,
                "spacebrakeboost" => new AvailabilitySnapshot(){ Active = Snap?.FlightSettings?.SpacebrakeEnablesBoost ?? false, Enabled = Snap?.FlightSettings?.SpacebrakeEnablesBoost ?? false },
                "speedlimiter"  => Snap?.FlightSettings?.IfcsSpeedLimiter,
                "proxassist"  => Snap?.FlightSettings?.IfcsProximityAssist,
                "proxlanding"  => Snap?.FlightSettings?.IfcsProximityAssistLanding,
                "stability"  => Snap?.FlightSettings?.IfcsStability,
                "core"  => Snap?.FlightSettings?.IfcsCore,
                "hudscm"  => new AvailabilitySnapshot() { Active = Snap?.FlightSettings?.AdvancedHudScm ?? false, Enabled = Snap?.FlightSettings?.AdvancedHudScm ?? false },
                "hudnav"  => new AvailabilitySnapshot() { Active = Snap?.FlightSettings?.AdvancedHudNav ?? false, Enabled = Snap?.FlightSettings?.AdvancedHudNav ?? false },
                "hudlabels"  => new AvailabilitySnapshot() { Active = Snap?.FlightSettings?.AdvancedHudLabels ?? false, Enabled = Snap?.FlightSettings?.AdvancedHudLabels ?? false },
                "coursepred"  => new AvailabilitySnapshot() { Active = Snap?.FlightSettings?.CoursePrediction ?? false, Enabled = Snap?.FlightSettings?.CoursePrediction ?? false },
                "windcomp"  => Snap?.FlightSettings?.IfcsWindComp,
                "gsafeboostoff"  => new AvailabilitySnapshot() { Active = Snap?.FlightSettings?.GSafeDisabledByBoost ?? false, Enabled = Snap?.FlightSettings?.GSafeDisabledByBoost ?? false },
                "cmdbehaviour" => Snap?.FlightSettings?.IfcsCommandBehaviour,

                "fallbackconvergencedistance" => new AvailabilitySnapshot() { Active = Snap?.WeaponsSettings?.FallbackConvergenceDistance ?? false, Enabled = Snap?.WeaponsSettings?.FallbackConvergenceDistance ?? false },
                "magnifiedui" => new AvailabilitySnapshot() { Active = Snap?.WeaponsSettings?.MagnifiedUi ?? false, Enabled = Snap?.WeaponsSettings?.MagnifiedUi ?? false },
                "precisionlines" => new AvailabilitySnapshot() { Active = Snap?.WeaponsSettings?.PrecisionLines ?? false, Enabled = Snap?.WeaponsSettings?.PrecisionLines ?? false },
                "staggeredfire" => new AvailabilitySnapshot() { Active = Snap?.WeaponsSettings?.StaggeredFire ?? false, Enabled = Snap?.WeaponsSettings?.StaggeredFire ?? false },
                "uselagpips" => new AvailabilitySnapshot() { Active = Snap?.WeaponsSettings?.UseLagPips ?? false, Enabled = Snap?.WeaponsSettings?.UseLagPips ?? false },
                "usesinglepips" => new AvailabilitySnapshot() { Active = Snap?.WeaponsSettings?.UseSinglePips ?? false, Enabled = Snap?.WeaponsSettings?.UseSinglePips ?? false },
                "usefadingpips" => new AvailabilitySnapshot() { Active = Snap?.WeaponsSettings?.UseFadingPips ?? false, Enabled = Snap?.WeaponsSettings?.UseFadingPips ?? false },
                "gimbalslocked" => new AvailabilitySnapshot() { Active = Snap?.WeaponsSettings?.GimbalsLocked ?? false, Enabled = Snap?.WeaponsSettings?.GimbalsLocked ?? false },

                _ => new AvailabilitySnapshot() { Active = false, Enabled = false }
            };

            
            this.InvokeAsync(this.StateHasChanged);
        }

        public void Dispose()
        {
            TelemetryService.SlowSnapshotUpdated -= OnTelemetrySlowSnapshotUpdated;
        }


    }
}
