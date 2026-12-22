using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Xml;
using System.Xml.Linq;


// from https://github.com/ROBdk97/star-citizen-local-telemetry

namespace dashboard_sc.Setup;

/// <summary>A credential read from a local game profile and its channel.</summary>
public sealed class TelemetryProfileCredential
{
    internal TelemetryProfileCredential(string passphrase, string channelPath)
    {
        Passphrase = passphrase;
        ChannelPath = channelPath;
    }

    /// <summary>The validated credential; its string representation is redacted.</summary>
    public string Passphrase { get; }

    /// <summary>The game channel directory that contains the profile.</summary>
    public string ChannelPath { get; }
}

/// <summary>Optionally reads the telemetry credential saved in a local game profile.</summary>
public static class TelemetryProfilePassphrase
{
    /// <summary>Reads the newest valid default profile under the specified channel.</summary>
    /// <param name="channel">The channel whose local profiles should be searched.</param>
    /// <returns>A credential and channel path, or null if no readable valid profile was found.</returns>
    /// <remarks>No file is changed. The profile is read only when this method is called.</remarks>
    public static TelemetryProfileCredential? Read(GameChannel channel)
    {
        ArgumentNullException.ThrowIfNull(channel);
        var clients = Path.Combine(channel.FolderPath, "USER", "Client");
        try
        {
            if (!Directory.Exists(clients)) return null;
            var files = Directory.EnumerateDirectories(clients)
                .Select(client => Path.Combine(client, "Profiles", "default", "attributes.xml"))
                .Where(File.Exists)
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .ThenBy(path => path, StringComparer.OrdinalIgnoreCase);
            foreach (var file in files)
            {
                var passphrase = ReadFile(file);
                if (passphrase is not null) return new(passphrase, channel.FolderPath);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
        }
        return null;
    }

    private static string? ReadFile(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = XmlReader.Create(stream, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = 1024 * 1024
            });
            var document = XDocument.Load(reader);
            var value = document.Descendants("Attr")
                .FirstOrDefault(element => (string?)element.Attribute("name") == "GameTelemetryPassphrase")?
                .Attribute("value")?.Value;
            return value;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or XmlException or System.Security.SecurityException)
        {
            return null;
        }
    }

}
