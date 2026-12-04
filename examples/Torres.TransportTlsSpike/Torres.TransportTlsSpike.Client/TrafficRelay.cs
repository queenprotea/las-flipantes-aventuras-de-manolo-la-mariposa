using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Torres.TransportTlsSpike.Client
{
    internal sealed class TrafficRelay : IDisposable
    {
        private const int BufferBytes = 16384;

        private readonly TcpListener _listener = new TcpListener(IPAddress.Loopback, 0);
        private readonly MemoryStream _captured = new MemoryStream();
        private readonly Lock _capturedLock = new Lock();
        private readonly string _targetHost;
        private readonly int _targetPort;

        internal TrafficRelay(string targetHost, int targetPort)
        {
            _targetHost = targetHost;
            _targetPort = targetPort;
            _listener.Start();
            _ = AcceptLoopAsync();
        }

        internal int LocalPort => ((IPEndPoint)_listener.LocalEndpoint).Port;

        internal long CapturedBytes
        {
            get
            {
                lock (_capturedLock)
                {
                    return _captured.Length;
                }
            }
        }

        internal bool ContainsText(string text)
        {
            byte[] utf8Text = Encoding.UTF8.GetBytes(text);
            byte[] snapshot;
            lock (_capturedLock)
            {
                snapshot = _captured.ToArray();
            }

            bool found = snapshot.AsSpan().IndexOf(utf8Text) >= 0;

            return found;
        }

        public void Dispose()
        {
            _listener.Stop();
        }

        private async Task AcceptLoopAsync()
        {
            while (true)
            {
                TcpClient incoming;
                try
                {
                    incoming = await _listener.AcceptTcpClientAsync();
                }
                catch (ObjectDisposedException)
                {
                    return;
                }
                catch (SocketException)
                {
                    return;
                }

                var outgoing = new TcpClient();
                await outgoing.ConnectAsync(_targetHost, _targetPort);
                _ = PumpAsync(incoming.GetStream(), outgoing.GetStream());
                _ = PumpAsync(outgoing.GetStream(), incoming.GetStream());
            }
        }

        private async Task PumpAsync(NetworkStream source, NetworkStream destination)
        {
            byte[] buffer = new byte[BufferBytes];
            try
            {
                int read;
                while ((read = await source.ReadAsync(buffer)) > 0)
                {
                    lock (_capturedLock)
                    {
                        _captured.Write(buffer, 0, read);
                    }

                    await destination.WriteAsync(buffer.AsMemory(0, read));
                }
            }
            catch (IOException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
        }
    }
}
