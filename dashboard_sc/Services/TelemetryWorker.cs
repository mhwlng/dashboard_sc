using dashboard_sc.Models;
using dashboard_sc.Setup;
using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;
using Microsoft.AspNetCore.Components;
using Serilog;
using Serilog.Core;
using System.Text;
using static MudBlazor.CategoryTypes;

namespace dashboard_sc.Services
{

    public class TelemetryWorker(TelemetryService telemetryService) : BackgroundService
    {

        private StarCitizenInstallation? _installation;

        private GameChannel? _setupChannel;

        private string? _passPhrase;


        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            Log.Information("Init Telemetry Worker");

            try
            {
                _installation = await StarCitizenLocator.FindAsync(stoppingToken);

                if (_installation is null || _installation.Channels.Count == 0)
                {
                    Log.Error("star citizen directory not found");
                    return;
                }

                var names = _installation.Channels.Select(c => c.Name).ToArray();
                var preferred = Array.FindIndex(names, n => n.Equals("LIVE", StringComparison.OrdinalIgnoreCase));
                _setupChannel = _installation.Channels[preferred < 0 ? 0 : preferred];

                if (_setupChannel == null)
                {
                    Log.Error("no channel found");
                    return;
                }

                // <Attr name="GameTelemetryPassphrase" value="marble-nugget-torque"/>
                // C:\Program Files\Roberts Space Industries\StarCitizen\LIVE\user\client\0\Profiles\default\attributes.xml

                _passPhrase = TelemetryProfilePassphrase.Read(_setupChannel)?.Passphrase;

                if (string.IsNullOrEmpty(_passPhrase))
                {
                    Log.Error("no passphrase found");
                    return;
                }

                telemetryService.ConnectionStateChanged += OnTelemetryConnectionStateChanged;
                telemetryService.SnapshotUpdated += OnTelemetrySnapshotUpdated;
                
                while (!stoppingToken.IsCancellationRequested)
                {
                    if (telemetryService.ConnectionState == TelemetryConnectionState.Disconnected ||
                        telemetryService.ConnectionState == TelemetryConnectionState.AuthFailed)
                    {
                        telemetryService.ConfigureAndStart(
                            "127.0.0.1",
                            2942,
                            _passPhrase);

                    }

                    await Task.Delay(100, stoppingToken);
                }

                telemetryService.ConnectionStateChanged -= OnTelemetryConnectionStateChanged;
                telemetryService.SnapshotUpdated -= OnTelemetrySnapshotUpdated; telemetryService.Stop();

                telemetryService.Stop();
            }
            catch (Exception ex)
            {
                Log.Error(ex, "ExecuteAsync");

            }
        }

        private void OnTelemetrySnapshotUpdated(TelemetrySnapshot? snap)
        {
            if (snap == null) return;
           //!!!! Log.Information($"OnTelemetrySnapshotUpdated {snap.PlayerName}");

        }

        private void OnTelemetryConnectionStateChanged(TelemetryConnectionState state, string message)
        {
            var text = state switch
            {
                TelemetryConnectionState.Connected => "LIVE TELEMETRY",
                TelemetryConnectionState.Connecting or TelemetryConnectionState.Unavailable => "WAITING FOR GAME",
                TelemetryConnectionState.AuthFailed => "AUTH FAILED",
                TelemetryConnectionState.RateLimited => "RATE LIMITED",
                _ => "DISCONNECTED"
            };

            Log.Information($"OnTelemetryConnectionStateChanged {text} {message}");

        }



    }
}
