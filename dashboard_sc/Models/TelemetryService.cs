using Grpc.Core;
using Grpc.Net.Client;
using MudBlazor.Services;
using Sc.Game.Telemetry.V1;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

// from https://github.com/NiteForge/StarCitizen-Telemetry/blob/main/TelemetryService.cs

namespace dashboard_sc.Models
{
    public class TelemetryService : IDisposable
    {
        private const int UiThrottleMs = 250;

        private readonly Lock _syncLock = new();
        private CancellationTokenSource? _cts;
        private Task? _loopTask;
        private GrpcChannel? _channel;
        private GameTelemetryService.GameTelemetryServiceClient? _client;

        private string _host = "127.0.0.1";
        private int _port = 2942;
        private string _passphrase = string.Empty;

        private TelemetryConnectionState _connectionState = TelemetryConnectionState.Disconnected;
        private string _statusMessage = "Disconnected";
        private TelemetrySnapshot? _latestSnapshot;

        // Tracked contract cache (API only sends details when revision changes)
        private uint _lastContractRevision;
        private ContractDetails? _cachedContractDetails;

        // Rolling recent discrete game events
        private readonly List<TelemetryEventEntry> _recentEvents = [];
        private const int MaxRecentEvents = 15;

        // Active flight session accumulator
        public TelemetryConnectionState ConnectionState
        {
            get { lock (_syncLock) return _connectionState; }
        }

        public string StatusMessage
        {
            get { lock (_syncLock) return _statusMessage; }
        }

        public TelemetrySnapshot? LatestSnapshot
        {
            get { lock (_syncLock) return _latestSnapshot; }
        }

        public event Action<TelemetryConnectionState, string>? ConnectionStateChanged;
        public event Action<TelemetrySnapshot>? SnapshotUpdated;

        public void ConfigureAndStart(string host, int port, string passphrase)
        {
            Stop();

            _host = string.IsNullOrWhiteSpace(host) ? "127.0.0.1" : host.Trim();
            _port = (port > 0 && port <= 65535) ? port : 2942;
            _passphrase = (passphrase ?? string.Empty).Trim();

            _cts = new CancellationTokenSource();
            var token = _cts.Token;
            _loopTask = Task.Run(() => RunStreamLoopAsync(token), token);
        }

        public void Stop()
        {
            CancellationTokenSource? cts;
            GrpcChannel? channel;
            lock (_syncLock)
            {
                cts = _cts;
                _cts = null;
                channel = _channel;
                _channel = null;
                _client = null;
            }

            try { cts?.Cancel(); } catch { }
            try { channel?.ShutdownAsync().Wait(1500); } catch { }
            try { cts?.Dispose(); } catch { }

            SetConnectionState(TelemetryConnectionState.Disconnected, "Telemetry disconnected.");
        }


        public async Task<ActionResultInfo> TriggerActionAsync(string actionName, uint holdMs = 0)
        {
            if (string.IsNullOrWhiteSpace(actionName))
            {
                return new ActionResultInfo { Success = false, Status = "INVALID", Message = "Action name is empty." };
            }

            GameTelemetryService.GameTelemetryServiceClient? client;
            lock (_syncLock)
            {
                client = _client;
            }

            if (client == null || ConnectionState != TelemetryConnectionState.Connected)
            {
                return new ActionResultInfo { Success = false, Status = "DISCONNECTED", Message = "Not connected to Star Citizen Telemetry API." };
            }

            try
            {
                var req = new TriggerGameActionRequest { ActionName = actionName.Trim() };
                if (holdMs > 0)
                {
                    req.HoldMs = Math.Min(holdMs, 10000u);
                }

                var headers = BuildAuthMetadata();
                var deadline = DateTime.UtcNow.AddSeconds(3);
                var resp = await client.TriggerGameActionAsync(req, headers, deadline);
                var ok = resp.Status == TriggerGameActionStatus.Ok;
                return new ActionResultInfo
                {
                    Success = ok,
                    Status = resp.Status.ToString(),
                    Message = string.IsNullOrWhiteSpace(resp.Message) ? resp.Status.ToString() : resp.Message
                };
            }
            catch (RpcException rpcEx)
            {
                return new ActionResultInfo
                {
                    Success = false,
                    Status = rpcEx.StatusCode.ToString(),
                    Message = rpcEx.Status.Detail
                };
            }
            catch (Exception ex)
            {
                return new ActionResultInfo
                {
                    Success = false,
                    Status = "ERROR",
                    Message = ex.Message
                };
            }
        }

        public async Task<List<TriggerableActionInfo>> ListTriggerableActionsAsync()
        {
            GameTelemetryService.GameTelemetryServiceClient? client;
            lock (_syncLock)
            {
                client = _client;
            }

            if (client == null || ConnectionState != TelemetryConnectionState.Connected)
            {
                return [];
            }

            try
            {
                var resp = await client.ListTriggerableActionsAsync(
                    new ListTriggerableActionsRequest(),
                    BuildAuthMetadata(),
                    DateTime.UtcNow.AddSeconds(3));

                return
                [
                    .. resp.Actions
                        .Select(a => new TriggerableActionInfo
                        {
                            ActionName = a.ActionName,
                            Category = a.Category,
                            Holdable = a.Holdable
                        })
                        .OrderBy(a => a.Category)
                        .ThenBy(a => a.ActionName)
                ];
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Failed to list triggerable Star Citizen telemetry actions.");
                return [];
            }
        }

        private Metadata BuildAuthMetadata()
        {
            var metadata = new Metadata();
            if (!string.IsNullOrEmpty(_passphrase))
            {
                metadata.Add("authorization", "Bearer " + _passphrase);
            }
            return metadata;
        }

        private void SetConnectionState(TelemetryConnectionState state, string message)
        {
            bool changed;
            lock (_syncLock)
            {
                changed = _connectionState != state || _statusMessage != message;
                _connectionState = state;
                _statusMessage = message;
            }

            if (changed)
            {
                try { ConnectionStateChanged?.Invoke(state, message); } catch { }
            }
        }

        public static GrpcChannel CreateChannel(string endpoint)
        {
            var handler = new SocketsHttpHandler
            {
                EnableMultipleHttp2Connections = true,
                KeepAlivePingDelay = TimeSpan.FromSeconds(30),
                KeepAlivePingTimeout = TimeSpan.FromSeconds(10),
                ConnectTimeout = TimeSpan.FromSeconds(3)
            };

            return GrpcChannel.ForAddress(endpoint, new GrpcChannelOptions
            {
                HttpHandler = handler
            });
        }


        private async Task RunStreamLoopAsync(CancellationToken token)
        {
            int backoffMs = 2000;

            while (!token.IsCancellationRequested)
            {
                if (string.IsNullOrWhiteSpace(_passphrase))
                {
                    SetConnectionState(TelemetryConnectionState.AuthFailed,
                        "Passphrase missing. Copy it in Star Citizen from Options > Comms, FOIP, VR & Head Tracking.");
                    return;
                }

                GrpcChannel? channel = null;
                try
                {
                    SetConnectionState(TelemetryConnectionState.Connecting, $"Connecting to {_host}:{_port}...");

                    var endpoint = $@"http://{_host}:{_port}" ?? "http://127.0.0.1:2942";
                    
                    channel = CreateChannel(endpoint);

                    var client = new GameTelemetryService.GameTelemetryServiceClient(channel);
                    lock (_syncLock)
                    {
                        _channel = channel;
                        _client = client;
                    }

                    using (var call = client.TelemetryStream(new TelemetryStreamRequest(), BuildAuthMetadata(), cancellationToken: token))
                    {
                        var stream = call.ResponseStream;
                        var lastUiPublish = DateTime.MinValue;
                        bool firstFrameReceived = false;

                        while (await stream.MoveNext(token).ConfigureAwait(false))
                        {
                            if (!firstFrameReceived)
                            {
                                firstFrameReceived = true;
                                backoffMs = 2000;
                                SetConnectionState(TelemetryConnectionState.Connected, $"Live telemetry connected ({_host}:{_port})");
                            }

                            var frame = stream.Current;
                            var snapshot = ProcessFrame(frame);

                            var now = DateTime.UtcNow;
                            if ((now - lastUiPublish).TotalMilliseconds >= UiThrottleMs)
                            {
                                lastUiPublish = now;
                                try { SnapshotUpdated?.Invoke(snapshot); } catch { }
                            }
                        }
                    }

                    // Stream closed cleanly (game exited)
                    SetConnectionState(TelemetryConnectionState.Disconnected, "Game stream closed. Waiting for Star Citizen...");
                }
                catch (RpcException rpcEx) when (!token.IsCancellationRequested)
                {

                    switch (rpcEx.StatusCode)
                    {
                        case StatusCode.Unauthenticated:
                            SetConnectionState(TelemetryConnectionState.AuthFailed,
                                "Wrong or expired passphrase. Copy it from Options > Comms, FOIP, VR & Head Tracking.");
                            return; // Stop retrying until user updates passphrase

                        case StatusCode.ResourceExhausted:
                            SetConnectionState(TelemetryConnectionState.RateLimited,
                                "Telemetry rate-limited by game client. Retrying shortly...");
                            backoffMs = 3000;
                            break;

                        case StatusCode.Unavailable:
                            SetConnectionState(TelemetryConnectionState.Unavailable,
                                $"Waiting for Star Citizen Telemetry API on {_host}:{_port}...");
                            break;

                        case StatusCode.Cancelled:
                            if (token.IsCancellationRequested) return;
                            SetConnectionState(TelemetryConnectionState.Disconnected, "Telemetry stream interrupted. Reconnecting...");
                            break;

                        default:
                            Log.Debug($"Telemetry gRPC status {rpcEx.StatusCode}: {rpcEx.Status.Detail}");
                            SetConnectionState(TelemetryConnectionState.Unavailable,
                                $"Telemetry unavailable ({rpcEx.StatusCode}). Retrying...");
                            break;
                    }
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (Exception ex) when (!token.IsCancellationRequested)
                {
                    Log.Warning(ex, "Unexpected error in Star Citizen Telemetry stream.");
                    SetConnectionState(TelemetryConnectionState.Unavailable, $"Telemetry error: {ex.Message}");
                }
                finally
                {
                    lock (_syncLock)
                    {
                        if (_channel == channel)
                        {
                            _channel = null;
                            _client = null;
                        }
                    }
                    try { if (channel != null) await channel.ShutdownAsync().ConfigureAwait(false); } catch { }
                }

                try
                {
                    await Task.Delay(backoffMs, token).ConfigureAwait(false);
                    backoffMs = Math.Min(backoffMs + 2000, 10000);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }

        private TelemetrySnapshot ProcessFrame(TelemetryStreamResponse frame)
        {
            var snap = new TelemetrySnapshot
            {
                TimestampUtc = DateTime.UtcNow,
                Sequence = frame.Header?.Sequence ?? 0,
                GameTimeUnixMs = frame.Header != null && frame.Header.GameTimeUnixMs > 0
                    ? frame.Header.GameTimeUnixMs
                    : (long?)null
            };

            // Game frame
            if (frame.Game != null)
            {
                snap.GameState = FormatGameState(frame.Game.State);
                snap.GameMode = frame.Game.GameMode ?? string.Empty;
                snap.MenuOpen = frame.Game.MenuOpen;

                if (frame.Game.Debug != null)
                {
                    var dbg = frame.Game.Debug;
                    snap.ClientFps = dbg.Fps;
                    snap.FrameTimeMs = dbg.FrameTimeMs;
                    snap.MainThreadMs = dbg.MainThreadMs;
                    snap.RenderThreadMs = dbg.RenderThreadMs;
                    if (dbg.HasGpuMs) snap.GpuMs = dbg.GpuMs;
                    if (dbg.UniverseTimeUnixMs > 0) snap.UniverseTimeUnixMs = dbg.UniverseTimeUnixMs;

                    if (dbg.Server != null)
                    {
                        snap.ServerFps = dbg.Server.Fps;
                        snap.ServerMinFrameTimeMs = dbg.Server.MinFrameTimeMs;
                        snap.ServerMaxFrameTimeMs = dbg.Server.MaxFrameTimeMs;
                        snap.ServerHitchCount = dbg.Server.HitchCount;
                    }

                    if (dbg.Network != null)
                    {
                        snap.PingMs = dbg.Network.PingMs;
                        snap.PacketLossPercent = dbg.Network.PacketLossPercent;
                        snap.BitsPerSecondIn = dbg.Network.BitsPerSecondIn;
                        snap.BitsPerSecondOut = dbg.Network.BitsPerSecondOut;
                    }

                    if (dbg.HasShardId) snap.ShardId = dbg.ShardId;
                    if (dbg.HasShardName) snap.ShardName = dbg.ShardName;
                    else if (dbg.HasShardId) snap.ShardName = dbg.ShardId;

                    if (dbg.Vram != null)
                    {
                        snap.VramUsedMb = dbg.Vram.UsedMb;
                        snap.VramBudgetMb = dbg.Vram.BudgetMb;
                    }
                }
            }

            // Actor frame
            if (frame.Actor != null)
            {
                snap.HasActor = true;

                if (frame.Actor.State != null)
                {
                    var st = frame.Actor.State;
                    snap.PlayerName = st.PlayerName ?? string.Empty;
                    snap.UecBalance = st.UecBalance;
                    snap.Locomotion = FormatLocomotion(st.Locomotion);
                    snap.CrewRole = FormatCrewRole(st.CrewRole);
                    snap.SeatName = st.SeatName ?? string.Empty;
                    snap.OperatorMode = st.HasOperatorMode ? FormatOperatorMode(st.OperatorMode) : string.Empty;
                    snap.CrimeStat = st.CrimeStat;

                    if (st.Location != null)
                    {
                        if (st.Location.Hierarchy.Count > 0)
                        {
                            snap.LocationPath = string.Join(" › ",
                                st.Location.Hierarchy
                                    .Select(h => string.IsNullOrWhiteSpace(h.DisplayName) ? h.Id : h.DisplayName)
                                    .Where(s => !string.IsNullOrWhiteSpace(s)));
                        }
                        if (st.Location.Jurisdiction != null)
                        {
                            snap.Jurisdiction = string.IsNullOrWhiteSpace(st.Location.Jurisdiction.DisplayName)
                                ? st.Location.Jurisdiction.Id
                                : st.Location.Jurisdiction.DisplayName;
                        }
                        snap.ArmisticeZone = st.Location.ArmisticeZone;
                    }

                    if (st.TrackedContract != null)
                    {
                        if (st.TrackedContract.Details != null)
                        {
                            _lastContractRevision = st.TrackedContract.Revision;
                            _cachedContractDetails = st.TrackedContract.Details;
                        }
                        else if (st.TrackedContract.Revision != _lastContractRevision)
                        {
                            _lastContractRevision = st.TrackedContract.Revision;
                        }

                        if (_cachedContractDetails != null)
                        {
                            snap.TrackedContractId = _cachedContractDetails.ContractId ?? string.Empty;
                            snap.TrackedContractTitle = _cachedContractDetails.Title ?? string.Empty;
                            snap.TrackedContractGiver = _cachedContractDetails.GiverName ?? string.Empty;
                            snap.TrackedContractObjective = _cachedContractDetails.CurrentObjective?.Text ?? string.Empty;
                            snap.TrackedContractCompleted = _cachedContractDetails.ObjectivesCompleted;
                            snap.TrackedContractTotal = _cachedContractDetails.ObjectivesTotal;
                            snap.TrackedContractEndsAtUnixMs = _cachedContractDetails.HasEndsAtUnixMs
                                ? _cachedContractDetails.EndsAtUnixMs
                                : (long?)null;
                        }
                    }
                    else
                    {
                        _cachedContractDetails = null;
                        _lastContractRevision = 0;
                    }
                }

                if (frame.Actor.Vitals != null)
                {
                    var v = frame.Actor.Vitals;
                    snap.HealthPct = GaugeToPercent(v.Health);
                    snap.OxygenPct = GaugeToPercent(v.Oxygen);
                    snap.HungerPct = GaugeToPercent(v.Hunger);
                    snap.ThirstPct = GaugeToPercent(v.Thirst);
                    snap.BodyTempC = v.BodyTemperature?.Current ?? 37.0f;
                    snap.HeartRate = v.HeartRate;
                    snap.GravityG = v.Gravity;
                    snap.PressureAtm = v.Pressure;
                    snap.IntoxicationLevel = v.IntoxicationLevel;
                }

                if (frame.Actor.Environment != null)
                {
                    snap.ExternalTempC = frame.Actor.Environment.ExternalTemperature;
                    snap.AmbientRadiationRate = frame.Actor.Environment.AmbientRadiationRate;
                    snap.BreathableAtmosphere = frame.Actor.Environment.BreathableAtmosphere;
                }
            }

            // Vehicle frame
            if (frame.Vehicle?.State != null)
            {
                var vs = frame.Vehicle.State;
                snap.HasVehicle = true;
                snap.VehicleName = string.IsNullOrWhiteSpace(vs.Name) ? vs.ClassName : vs.Name;
                snap.VehicleClassName = vs.ClassName ?? string.Empty;
                snap.VehicleManufacturer = vs.Manufacturer ?? string.Empty;
                snap.VehicleType = FormatVehicleType(vs.Type);
                snap.LightsEnabled = vs.LightsEnabled;

                if (vs.HasHealth) snap.HullHealthPct = ClampPercent(vs.Health * 100f);

                if (vs.Shields != null)
                {
                    snap.ShieldLevelPct = ClampPercent(vs.Shields.Level * 100f);
                    snap.ShieldFacesPct = [.. vs.Shields.Faces.Select(f => ClampPercent(f * 100f))];
                }

                if (vs.MasterMode != null)
                {
                    snap.MasterMode = FormatMasterMode(vs.MasterMode.Mode);
                    snap.MasterModeSpooled = vs.MasterMode.Spooled;
                }

                if (vs.Doors != null)
                {
                    snap.DoorsOpenState = vs.Doors.OpenState == VehicleDoorState.Types.DoorOpenState.Opened ? "Open" : "Closed";
                    snap.DoorsLockState = vs.Doors.LockState == VehicleDoorState.Types.DoorLockState.Locked ? "Locked" : "Unlocked";
                }

                if (vs.Annunciators != null)
                {
                    snap.Annunciators = new VehicleAnnunciatorSnapshot
                    {
                        Pwr = MapAnnunciator(vs.Annunciators.Pwr),
                        Wpn = MapAnnunciator(vs.Annunciators.Wpn),
                        Thr = MapAnnunciator(vs.Annunciators.Thr),
                        Shld = MapAnnunciator(vs.Annunciators.Shld),
                        Cool = MapAnnunciator(vs.Annunciators.Cool),
                        Qdrv = MapAnnunciator(vs.Annunciators.Qdrv),
                        Radr = MapAnnunciator(vs.Annunciators.Radr),
                        Prox = MapAnnunciator(vs.Annunciators.Prox),
                        Hit = MapAnnunciator(vs.Annunciators.Hit),
                        Misl = MapAnnunciator(vs.Annunciators.Misl)
                    };
                }

                if (vs.Flight != null)
                {
                    if (vs.Flight.State != null)
                    {
                        snap.IsLanded = vs.Flight.State.IsLanded;
                        if (vs.Flight.State.HasGear) snap.LandingGearState = FormatDeployment(vs.Flight.State.Gear);
                        if (vs.Flight.State.HasVtol) snap.VtolState = FormatDeployment(vs.Flight.State.Vtol);
                        if (vs.Flight.State.HasTransformation) snap.TransformationState = FormatDeployment(vs.Flight.State.Transformation);
                    }

                    if (vs.Flight.Settings != null)
                    {
                        var fs = vs.Flight.Settings;
                        snap.FlightSettings = new VehicleFlightSettingsSnapshot
                        {
                            IfcsCoupled = MapAvailability(fs.IfcsCoupled),
                            IfcsEsp = MapAvailability(fs.IfcsEsp),
                            IfcsGravityComp = MapAvailability(fs.IfcsGravityCompensation),
                            IfcsGSafe = MapAvailability(fs.IfcsGSafe),
                            IfcsCruiseMode = MapAvailability(fs.IfcsCruiseMode),
                            SpacebrakeEnablesBoost = fs.IfcsSpacebreakEnablesBoost,
                            IfcsSpeedLimiter = MapAvailability(fs.IfcsSpeedLimiter),
                            IfcsProximityAssist = MapAvailability(fs.IfcsProximityAssist),
                            IfcsProximityAssistLanding = MapAvailability(fs.IfcsProximityAssistLanding),
                            IfcsStability = MapAvailability(fs.IfcsStability),
                            IfcsCore = MapAvailability(fs.IfcsCore),
                            AdvancedHudScm = fs.AdvancedHudEnabledScm,
                            AdvancedHudNav = fs.AdvancedHudEnabledNav,
                            AdvancedHudLabels = fs.AdvancedHudLabels,
                            CoursePrediction = fs.CoursePrediction,
                            IfcsWindComp = MapAvailability(fs.IfcsWindCompensation),
                            GSafeDisabledByBoost = fs.IfcsGSafeDisabledByBoost,
                            IfcsCommandBehaviour = MapAvailability(fs.IfcsCommandBehaviour),
                            FlightLightAmplification = fs.FlightLightAmplification
                        };
                    }

                    if (vs.Flight.Instruments != null)
                    {
                        var inst = vs.Flight.Instruments;
                        snap.SpeedMs = inst.Speed;
                        snap.VerticalSpeedMs = inst.VerticalSpeedIndicator;
                        snap.AtmosphericDensity = inst.AtmosphericDensity;
                        snap.HeadingDeg = inst.Heading;
                        if (inst.HasAltitude) snap.AltitudeM = inst.Altitude;
                        snap.RadarAltitudeM = inst.RadarAltitude;
                        snap.HydrogenFuelPct = ClampPercent(inst.HydrogenFuel * 100f);
                        if (inst.HasQuantumFuel) snap.QuantumFuelPct = ClampPercent(inst.QuantumFuel * 100f);
                        if (inst.GMeter != null)
                        {
                            snap.CurrentG = inst.GMeter.Current;
                            snap.PeakG = inst.GMeter.Max;
                        }
                        if (inst.Boost != null)
                        {
                            snap.BoostEngaged = inst.Boost.Engaged;
                            snap.BoostOutputPct = ClampPercent(inst.Boost.Output * 100f);
                            snap.BoostReservesPct = ClampPercent(inst.Boost.Reserves * 100f);
                            snap.BoostCritical = inst.Boost.Critical;
                        }
                    }
                }

                if (vs.Power != null)
                {
                    snap.HasPowerState = true;
                    snap.PowerPlantsOn = vs.Power.Powerplants;
                    snap.EnginesOn = vs.Power.Engines;
                    snap.WeaponsPowerOn = vs.Power.Weapons;
                    snap.ShieldsPowerOn = vs.Power.ShieldGenerators;
                    snap.ShieldEmittersOn = vs.Power.ShieldEmitters;
                    snap.CoolersOn = vs.Power.Coolers;
                    snap.LifeSupportOn = vs.Power.LifeSupport;
                    snap.GravityGeneratorsOn = vs.Power.GravityGenerators;
                    snap.SensorsOn = vs.Power.Sensors;
                }

                if (vs.QuantumTravel != null)
                {
                    snap.QuantumState = FormatQuantumState(vs.QuantumTravel.State);
                    snap.QuantumSpoolPct = ClampPercent(vs.QuantumTravel.SpoolRatio * 100f);
                    snap.QuantumCalibrationPct = ClampPercent(vs.QuantumTravel.CalibrationRatio * 100f);
                    if (vs.QuantumTravel.Destination != null)
                    {
                        snap.QuantumDestination = string.IsNullOrWhiteSpace(vs.QuantumTravel.Destination.DisplayName)
                            ? vs.QuantumTravel.Destination.Id
                            : vs.QuantumTravel.Destination.DisplayName;
                    }
                    if (vs.QuantumTravel.HasEtaSeconds) snap.QuantumEtaSeconds = vs.QuantumTravel.EtaSeconds;
                    if (vs.QuantumTravel.HasRemainingDistanceM) snap.QuantumRemainingKm = vs.QuantumTravel.RemainingDistanceM / 1000.0;
                }
            }

            // Weapons frame
            if (frame.Weapons != null)
            {
                snap.HasWeapons = true;
                snap.WeaponPresetIndex = frame.Weapons.PresetIndex;
                snap.WeaponPresetName = frame.Weapons.PresetName ?? string.Empty;
                snap.WeaponsTotalCount = frame.Weapons.Weapons.Count;
                snap.WeaponsReadyCount = frame.Weapons.Weapons.Count(w => w.ReadyToFire);
                snap.WeaponsList =
                [
                    .. frame.Weapons.Weapons.Select(w => new WeaponItemSnapshot
                    {
                        Name = w.Name ?? string.Empty,
                        IsPowered = w.IsPowered,
                        ReadyToFire = w.ReadyToFire,
                        ContainedInPreset = w.ContainedInPreset
                    })
                ];

                if (frame.Weapons.Settings != null)
                {
                    var ws = frame.Weapons.Settings;
                    snap.WeaponsSettings = new WeaponsSettingsSnapshot
                    {
                        FallbackConvergenceDistance = ws.FallbackConvergenceDistance,
                        MagnifiedUi = ws.MagnifiedUi,
                        PrecisionLines = ws.PrecisionLines,
                        StaggeredFire = ws.StaggeredFire,
                        UseLagPips = ws.UseLagPips,
                        UseSinglePips = ws.UseSinglePips,
                        UseFadingPips = ws.UseFadingPips,
                        GimbalsLocked = ws.GimbalsLocked
                    };
                }

                foreach (var cm in frame.Weapons.Countermeasures)
                {
                    if (cm.Type == Countermeasures.Types.CountermeasureType.Decoy)
                        snap.DecoyCount = (snap.DecoyCount ?? 0) + cm.Amount;
                    else if (cm.Type == Countermeasures.Types.CountermeasureType.Noise)
                        snap.NoiseCount = (snap.NoiseCount ?? 0) + cm.Amount;
                }
            }

            // Turret frame
            if (frame.Turret != null)
            {
                snap.HasTurret = true;
                snap.TurretLightAmplification = frame.Turret.LightAmplification;
            }

            // Force feedback frame
            if (frame.ForceFeedback != null)
            {
                var ffb = frame.ForceFeedback;
                snap.ForceFeedback = new ForceFeedbackSnapshot
                {
                    PitchResistance = ffb.Angular?.X?.Resistance ?? 0f,
                    PitchDamping = ffb.Angular?.X?.Damping ?? 0f,
                    RollResistance = ffb.Angular?.Y?.Resistance ?? 0f,
                    RollDamping = ffb.Angular?.Y?.Damping ?? 0f,
                    YawResistance = ffb.Angular?.Z?.Resistance ?? 0f,
                    YawDamping = ffb.Angular?.Z?.Damping ?? 0f,
                    LateralResistance = ffb.Linear?.X?.Resistance ?? 0f,
                    LateralDamping = ffb.Linear?.X?.Damping ?? 0f,
                    LongitudinalResistance = ffb.Linear?.Y?.Resistance ?? 0f,
                    LongitudinalDamping = ffb.Linear?.Y?.Damping ?? 0f,
                    VerticalResistance = ffb.Linear?.Z?.Resistance ?? 0f,
                    VerticalDamping = ffb.Linear?.Z?.Damping ?? 0f,
                    Gunfire = ffb.Gunfire,
                    StickShaker = ffb.StickShaker
                };
            }

            // Update session accumulator & live event feed
            lock (_syncLock)
            {
                if (frame.Events != null && frame.Events.Events.Count > 0)
                {
                    foreach (var ev in frame.Events.Events)
                    {
                        if (ev.Type == GameEvent.Types.GameEventType.Unspecified) continue;
                        _recentEvents.Insert(0, new TelemetryEventEntry
                        {
                            TimestampUtc = snap.TimestampUtc,
                            EventType = FormatEventType(ev.Type),
                            Description = BuildEventDescription(ev.Type, snap)
                        });
                    }
                    if (_recentEvents.Count > MaxRecentEvents)
                    {
                        _recentEvents.RemoveRange(MaxRecentEvents, _recentEvents.Count - MaxRecentEvents);
                    }
                }
                snap.RecentEvents = [.. _recentEvents];

                _latestSnapshot = snap;

            }

            return snap;
        }

        private static float GaugeToPercent(Gauge? g)
        {
            if (g == null) return 0f;
            if (g.Max <= 0f) return ClampPercent(g.Current * 100f);
            return ClampPercent((g.Current / g.Max) * 100f);
        }

        private static float ClampPercent(float val) => Math.Max(0f, Math.Min(100f, val));

        private static string FormatGameState(Sc.Game.Telemetry.V1.GameState state)
        {
            return state switch
            {
                GameState.FrontEnd => "Main Menu",
                GameState.Loading => "Loading",
                GameState.InGame => "In-Game",
                _ => "Unknown"
            };
        }

        private static string FormatLocomotion(ActorLocomotionState state)
        {
            return state switch
            {
                ActorLocomotionState.OnFoot => "On Foot",
                ActorLocomotionState.Eva => "EVA",
                ActorLocomotionState.Seated => "Seated",
                _ => "—"
            };
        }

        private static string FormatCrewRole(ActorCrewRole role)
        {
            return role switch
            {
                ActorCrewRole.Pilot => "Pilot",
                ActorCrewRole.Gunner => "Gunner",
                ActorCrewRole.Crew => "Crew",
                _ => string.Empty
            };
        }

        private static string FormatOperatorMode(ActorOperatorMode mode)
        {
            return mode switch
            {
                ActorOperatorMode.Flight => "Flight",
                ActorOperatorMode.Combat => "Combat",
                ActorOperatorMode.Turret => "Turret",
                ActorOperatorMode.Missile => "Missile",
                ActorOperatorMode.Scanning => "Scanning",
                ActorOperatorMode.Mining => "Mining",
                ActorOperatorMode.QuantumNavigation => "Quantum Nav",
                ActorOperatorMode.Refuel => "Refuel",
                ActorOperatorMode.Salvage => "Salvage",
                _ => string.Empty
            };
        }

        private static string FormatVehicleType(VehicleType type)
        {
            return type switch
            {
                VehicleType.Spaceship => "Spaceship",
                VehicleType.Ground => "Ground",
                VehicleType.Gravlev => "Gravlev",
                VehicleType.Boat => "Boat",
                _ => "Vehicle"
            };
        }

        private static string FormatMasterMode(VehicleMasterMode mode)
        {
            return mode switch
            {
                VehicleMasterMode.Navigation => "NAV",
                VehicleMasterMode.Scm => "SCM",
                VehicleMasterMode.Stealth => "STEALTH",
                _ => "—"
            };
        }

        private static string FormatDeployment(VehicleComponentDeploymentState state)
        {
            return state switch
            {
                VehicleComponentDeploymentState.Retracted => "Up",
                VehicleComponentDeploymentState.Deploying => "Deploying",
                VehicleComponentDeploymentState.Deployed => "Down",
                VehicleComponentDeploymentState.Retracting => "Retracting",
                _ => "—"
            };
        }

        private static string FormatQuantumState(QuantumTravelState state)
        {
            return state switch
            {
                QuantumTravelState.Off => "Off",
                QuantumTravelState.Idle => "Idle",
                QuantumTravelState.Aligning => "Spooling",
                QuantumTravelState.Traveling => "Quantum Travel",
                QuantumTravelState.Cooldown => "Cooldown",
                _ => string.Empty
            };
        }

        private static AvailabilitySnapshot? MapAvailability(Availability? a)
        {
            if (a == null) return null;
            return new AvailabilitySnapshot { Enabled = a.Enabled, Active = a.Active };
        }

        private static AnnunciatorLevel MapAnnunciator(VehicleAnnunciator.Types.AnnunciatorState state)
        {
            return state switch
            {
                VehicleAnnunciator.Types.AnnunciatorState.Nominal => AnnunciatorLevel.Nominal,
                VehicleAnnunciator.Types.AnnunciatorState.Off => AnnunciatorLevel.Off,
                VehicleAnnunciator.Types.AnnunciatorState.MinorFlashing => AnnunciatorLevel.MinorFlashing,
                VehicleAnnunciator.Types.AnnunciatorState.MinorOn => AnnunciatorLevel.MinorOn,
                VehicleAnnunciator.Types.AnnunciatorState.MajorFlashing => AnnunciatorLevel.MajorFlashing,
                VehicleAnnunciator.Types.AnnunciatorState.MajorOn => AnnunciatorLevel.MajorOn,
                _ => AnnunciatorLevel.Unspecified
            };
        }

        private static string FormatEventType(GameEvent.Types.GameEventType type)
        {
            return type switch
            {
                GameEvent.Types.GameEventType.ActorSpawn => "SPAWN",
                GameEvent.Types.GameEventType.ActorRespawn => "RESPAWN",
                GameEvent.Types.GameEventType.ActorDead => "DEAD",
                GameEvent.Types.GameEventType.ActorDowned => "DOWNED",
                GameEvent.Types.GameEventType.ActorEnterSeat => "SEAT IN",
                GameEvent.Types.GameEventType.ActorLeaveSeat => "SEAT OUT",
                _ => type.ToString()
            };
        }

        private static string BuildEventDescription(GameEvent.Types.GameEventType type, TelemetrySnapshot snap)
        {
            var loc = !string.IsNullOrWhiteSpace(snap.LocationPath) ? $" @ {snap.LocationPath}" : string.Empty;
            switch (type)
            {
                case GameEvent.Types.GameEventType.ActorSpawn: return "Pilot spawned" + loc;
                case GameEvent.Types.GameEventType.ActorRespawn: return "Pilot respawned" + loc;
                case GameEvent.Types.GameEventType.ActorDead: return "Pilot died" + loc;
                case GameEvent.Types.GameEventType.ActorDowned: return "Pilot incapacitated" + loc;
                case GameEvent.Types.GameEventType.ActorEnterSeat:
                    var seat = !string.IsNullOrWhiteSpace(snap.VehicleName) ? snap.VehicleName : snap.SeatName;
                    return string.IsNullOrWhiteSpace(seat) ? "Entered seat" : $"Entered {seat}";
                case GameEvent.Types.GameEventType.ActorLeaveSeat: return "Left seat" + loc;
                default: return type.ToString();
            }
        }

        public void Dispose()
        {
            Stop();
        }

        private class SessionAccumulator(DateTime startUtc)
        {
            public string Id { get; } = Guid.NewGuid().ToString("N");
            public DateTime StartTimeUtc { get; } = startUtc;
            public DateTime LastSeenUtc { get; private set; } = startUtc;
            public string PlayerName { get; private set; } = string.Empty;
            public string ShardName { get; private set; } = string.Empty;

            public bool HasUecData { get; private set; }
            public long StartUec { get; private set; }
            public long EndUec { get; private set; }

            public float PeakSpeedMs { get; private set; }
            public float PeakGForce { get; private set; }
            public int Deaths { get; private set; }
            public int DownedCount { get; private set; }
            public string LastLocation { get; private set; } = string.Empty;

            private readonly Dictionary<string, int> _shipSamples = [with(StringComparer.OrdinalIgnoreCase)];
            private readonly List<string> _locations = [];
            private readonly HashSet<string> _locationSet = [with(StringComparer.OrdinalIgnoreCase)];
            private readonly List<string> _contracts = [];
            private readonly HashSet<string> _contractSet = [with(StringComparer.OrdinalIgnoreCase)];

            public bool IsMeaningful => (LastSeenUtc - StartTimeUtc).TotalSeconds >= 10 || _shipSamples.Count > 0 || HasUecData;

            public void Observe(TelemetrySnapshot snap, EventsFrame? events)
            {
                LastSeenUtc = snap.TimestampUtc;

                if (!string.IsNullOrWhiteSpace(snap.PlayerName)) PlayerName = snap.PlayerName;
                if (!string.IsNullOrWhiteSpace(snap.ShardName)) ShardName = snap.ShardName;

                if (snap.HasActor && snap.UecBalance > 0)
                {
                    if (!HasUecData)
                    {
                        HasUecData = true;
                        StartUec = snap.UecBalance;
                    }
                    EndUec = snap.UecBalance;
                }

                if (snap.HasVehicle && !string.IsNullOrWhiteSpace(snap.VehicleName))
                {
                    if (!_shipSamples.ContainsKey(snap.VehicleName)) _shipSamples[snap.VehicleName] = 0;
                    _shipSamples[snap.VehicleName]++;

                    if (snap.SpeedMs > PeakSpeedMs) PeakSpeedMs = snap.SpeedMs;
                    if (snap.CurrentG.HasValue && Math.Abs(snap.CurrentG.Value) > PeakGForce)
                    {
                        PeakGForce = Math.Abs(snap.CurrentG.Value);
                    }
                }

                if (!string.IsNullOrWhiteSpace(snap.LocationPath))
                {
                    LastLocation = snap.LocationPath;
                    if (_locationSet.Add(snap.LocationPath) && _locations.Count < 25)
                    {
                        _locations.Add(snap.LocationPath);
                    }
                }

                if (!string.IsNullOrWhiteSpace(snap.TrackedContractTitle) && _contractSet.Add(snap.TrackedContractTitle) && _contracts.Count < 25)
                {
                    _contracts.Add(snap.TrackedContractTitle);
                }

                if (events != null)
                {
                    foreach (var ev in events.Events)
                    {
                        if (ev.Type == GameEvent.Types.GameEventType.ActorDead) Deaths++;
                        else if (ev.Type == GameEvent.Types.GameEventType.ActorDowned) DownedCount++;
                    }
                }
            }

       
        }
    }
}
