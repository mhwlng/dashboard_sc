# dashboard-sc

INITIAL TEST (work in progress)

Open the game (>= version 5) options, go to FOIP, and scroll to the telemetry settings:

Game Telemetry : Yes

Game Telemetry Actions : Yes

Game Telemetry Debug Info : Yes

This application automatically finds out the location of the star citizen files (prefers LIVE channel, if it exists) and then retrieves the passphrase from attributes.xml

    <Attr name="GameTelemetryPassphrase" value="xxx-yyy-zzz"/>
     
    C:\Program Files\Roberts Space Industries\StarCitizen\LIVE\user\client\0\Profiles\default\attributes.xml

The default endpoint is http://127.0.0.1:2942

Thanks to :


https://github.com/ROBdk97/star-citizen-local-telemetry  (GRPC functionality, MIT license)

https://github.com/NiteForge/StarCitizen-Telemetry  (passphrase lookup functionality, GNU license)
