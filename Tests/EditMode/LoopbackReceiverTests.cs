using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using NUnit.Framework;

namespace GDF.ConfigImport.Tests
{
    /// <summary>CI-12: a connection that sends nothing does not stop the sign-in redirect from being received.</summary>
    public sealed class LoopbackReceiverTests
    {
        [Test]
        public void SilentConnection_IsSkipped_AndTheRedirectIsRead()
        {
            TcpListener listener = new(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            using TcpClient silent = new();
            silent.Connect(IPAddress.Loopback, port);
            Task redirect = Task.Run(() =>
            {
                System.Threading.Thread.Sleep(200);
                using TcpClient browser = new();
                browser.Connect(IPAddress.Loopback, port);
                byte[] request = Encoding.ASCII.GetBytes("GET /?state=s1&code=abc HTTP/1.1\r\nHost: 127.0.0.1\r\n\r\n");
                browser.GetStream().Write(request, 0, request.Length);
                browser.GetStream().ReadByte();
            });

            try
            {
                string code = LoopbackReceiver.WaitForCode(listener, "s1", TimeSpan.FromSeconds(20), null, out string error);

                Assert.That(code, Is.EqualTo("abc"), error);
            }
            finally
            {
                listener.Stop();
                redirect.Wait(TimeSpan.FromSeconds(5));
            }
        }

        [Test]
        public void NoRedirect_TimesOut()
        {
            TcpListener listener = new(IPAddress.Loopback, 0);
            listener.Start();
            try
            {
                Assert.That(LoopbackReceiver.WaitForCode(listener, "s1", TimeSpan.FromMilliseconds(300), null, out string error), Is.Null);
                Assert.That(error, Does.Contain("Timed out"));
            }
            finally
            {
                listener.Stop();
            }
        }
    }
}
