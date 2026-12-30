using System.Net;
using System.Net.Sockets;

namespace Doomer.Tests
{
    // Answers every request on a free localhost port with respond, on a background thread.
    internal sealed class LocalServer : IDisposable
    {
        private readonly HttpListener _listener = new();

        public string Url { get; }

        public LocalServer(Action<HttpListenerResponse> respond)
        {
            Url = $"http://localhost:{FreePort()}/image/";
            _listener.Prefixes.Add(Url);
            _listener.Start();

            _ = Task.Run(async () =>
            {
                while (_listener.IsListening)
                {
                    try
                    {
                        var context = await _listener.GetContextAsync();
                        _ = Task.Run(() => respond(context.Response));
                    }
                    catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException)
                    {
                        return;
                    }
                }
            });
        }

        private static int FreePort()
        {
            using var socket = new TcpListener(IPAddress.Loopback, 0);
            socket.Start();
            return ((IPEndPoint)socket.LocalEndpoint).Port;
        }

        public void Dispose() => _listener.Close();
    }
}
