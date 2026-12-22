using Microsoft.AspNetCore.Components;
using dashboard_sc.Services;
using dashboard_sc.Components.Layout;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.Json;

namespace dashboard_sc.Components.Pages
{
    public partial class Setup
    {
        private static readonly JsonSerializerOptions SerializerOptions = new()
        {
            WriteIndented = true
        };

        [Inject] private LayoutService LayoutService { get; set; } = null!;

        [CascadingParameter] public MainLayout Layout { get; set; } = null!;

        [Inject] private NavigationManager NavigationManager { get; set; } = null!;


        public List<string> WebServerUrls { get; set; } = [];

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            await base.OnAfterRenderAsync(firstRender);
            if (firstRender)
            {

                //StateHasChanged();
            }
        }

      
        
        protected override async Task OnInitializedAsync()
        {
            Layout.Title = "MQTT Universal Display Manager Setup";

            var port = Program.ConfigurationRoot.GetValue<int>("Port");

            var externalHost = Environment.GetEnvironmentVariable("EXTERNAL_HOST");

            foreach (var item in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (!item.Description.Contains("virtual", StringComparison.OrdinalIgnoreCase) &&
                    item.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                    item.OperationalStatus == OperationalStatus.Up)
                {
                    foreach (var ip in item.GetIPProperties().UnicastAddresses)
                    {
                        if (ip.Address.AddressFamily == AddressFamily.InterNetwork)
                        {
                            WebServerUrls.Add(externalHost ?? $"http://{ip.Address}:{port}");
                        }
                    }
                }
            }

            //RedirectUrlList = Program.ConfigurationRoot.GetSection("RedirectUrl").Get<List<RedirectItem>>() ?? [];

            await base.OnInitializedAsync();

        }

        private async Task UpdateAppSettings()
        {
#if DEBUG
            var path = Path.Combine(Environment.CurrentDirectory, "appsettings.json");
#else
            var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
#endif

            var configJson = await File.ReadAllTextAsync(path);
            var config = JsonSerializer.Deserialize<Dictionary<string, object>>(configJson);

            if (config != null)
            {
                var updatedConfigJson =
                    JsonSerializer.Serialize(config, SerializerOptions);
                await File.WriteAllTextAsync(path, updatedConfigJson);

                Program.ConfigurationRoot.Reload();
            }
        }

       
    }
}
