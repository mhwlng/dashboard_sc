namespace dashboard_sc.Services
{
    public class MyEventService
    {
        public event Action<string?> OnUrlChange = null!;
        
        public void NavigateToUrl(string? url)
        {
            OnUrlChange?.Invoke(url);

        }


    }


}
