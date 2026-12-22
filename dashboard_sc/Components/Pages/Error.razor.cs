
using System.Diagnostics;
using Microsoft.AspNetCore.Components;
using dashboard_sc.Services;
using dashboard_sc.Components.Layout;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.Json;

namespace dashboard_sc.Components.Pages
{
    public partial class Error
    {
        [CascadingParameter]
        private HttpContext? HttpContext { get; set; }

        private string? RequestId { get; set; }

        private bool ShowRequestId => !string.IsNullOrEmpty(RequestId);

        protected override void OnInitialized() => RequestId = Activity.Current?.Id ?? HttpContext?.TraceIdentifier;
    }
}

