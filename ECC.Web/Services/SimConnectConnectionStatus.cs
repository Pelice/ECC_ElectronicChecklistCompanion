namespace ECC.Web.Services
{
    public sealed class SimConnectConnectionStatus
    {
        private int _isConnected;

        public bool IsConnected => Volatile.Read(ref _isConnected) == 1;

        public event Action? Changed;

        public void SetConnected(bool value)
        {
            var newValue = value ? 1 : 0;
            if (Interlocked.Exchange(ref _isConnected, newValue) == newValue)
                return;

            Changed?.Invoke();
        }
    }
}
