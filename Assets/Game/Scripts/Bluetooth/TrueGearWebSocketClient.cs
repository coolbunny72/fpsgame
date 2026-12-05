using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace FPSGame.Bluetooth
{
    /// <summary>
    /// Client for Truegear_player's local WebSocket server
    /// (<see cref="TrueGearProtocol.DefaultWebSocketUrl"/>).
    /// Sends <c>play_no_registered</c> envelopes to drive vest vibration / EMS.
    /// </summary>
    public sealed class TrueGearWebSocketClient : IDisposable
    {
        readonly string m_Url;
        readonly object m_Gate = new object();
        ClientWebSocket m_Socket;
        CancellationTokenSource m_Cts;
        Task m_ReceiveLoop;
        bool m_Disposed;

        public string Url => m_Url;
        public bool IsConnected
        {
            get
            {
                lock (m_Gate)
                    return m_Socket != null && m_Socket.State == WebSocketState.Open;
            }
        }

        public string LastError { get; private set; } = "";
        public string LastStatus { get; private set; } = "Idle";

        public TrueGearWebSocketClient(string url = null)
        {
            m_Url = string.IsNullOrWhiteSpace(url)
                ? TrueGearProtocol.DefaultWebSocketUrl
                : url.Trim();
        }

        public async Task<bool> ConnectAsync(int timeoutMs = 4000)
        {
            ThrowIfDisposed();
            await DisconnectAsync().ConfigureAwait(false);

            var socket = new ClientWebSocket();
            var cts = new CancellationTokenSource(Mathf.Max(500, timeoutMs));
            try
            {
                LastStatus = "Connecting to Truegear_player…";
                await socket.ConnectAsync(new Uri(m_Url), cts.Token).ConfigureAwait(false);

                lock (m_Gate)
                {
                    m_Socket = socket;
                    m_Cts = new CancellationTokenSource();
                    m_ReceiveLoop = Task.Run(() => ReceiveLoopAsync(m_Cts.Token));
                }

                LastError = "";
                LastStatus = "Connected to Truegear_player";
                Debug.Log($"[TrueGear] WebSocket open → {m_Url}");
                return true;
            }
            catch (Exception e)
            {
                LastError = e.Message;
                LastStatus = "Connect failed — is Truegear_player running?";
                Debug.LogWarning($"[TrueGear] Connect failed ({m_Url}): {e.Message}");
                try { socket.Dispose(); } catch { /* ignore */ }
                return false;
            }
            finally
            {
                cts.Dispose();
            }
        }

        /// <summary>
        /// Probe whether Truegear_player accepts a WebSocket handshake (used by Scan).
        /// Opens then closes immediately.
        /// </summary>
        public static async Task<bool> ProbeServerAsync(string url = null, int timeoutMs = 1500)
        {
            string target = string.IsNullOrWhiteSpace(url)
                ? TrueGearProtocol.DefaultWebSocketUrl
                : url.Trim();
            using (var socket = new ClientWebSocket())
            using (var cts = new CancellationTokenSource(Mathf.Max(300, timeoutMs)))
            {
                try
                {
                    await socket.ConnectAsync(new Uri(target), cts.Token).ConfigureAwait(false);
                    if (socket.State == WebSocketState.Open)
                    {
                        try
                        {
                            await socket.CloseAsync(
                                WebSocketCloseStatus.NormalClosure, "probe", CancellationToken.None)
                                .ConfigureAwait(false);
                        }
                        catch { /* ignore */ }
                        return true;
                    }
                }
                catch
                {
                    return false;
                }
            }
            return false;
        }

        public async Task DisconnectAsync()
        {
            ClientWebSocket socket;
            CancellationTokenSource cts;
            Task receive;
            lock (m_Gate)
            {
                socket = m_Socket;
                cts = m_Cts;
                receive = m_ReceiveLoop;
                m_Socket = null;
                m_Cts = null;
                m_ReceiveLoop = null;
            }

            if (cts != null)
            {
                try { cts.Cancel(); } catch { /* ignore */ }
            }

            if (socket != null)
            {
                try
                {
                    if (socket.State == WebSocketState.Open)
                    {
                        using (var closeCts = new CancellationTokenSource(1000))
                        {
                            await socket.CloseAsync(
                                    WebSocketCloseStatus.NormalClosure, "bye", closeCts.Token)
                                .ConfigureAwait(false);
                        }
                    }
                }
                catch { /* ignore */ }
                try { socket.Dispose(); } catch { /* ignore */ }
            }

            if (receive != null)
            {
                try { await receive.ConfigureAwait(false); } catch { /* ignore */ }
            }

            if (cts != null)
            {
                try { cts.Dispose(); } catch { /* ignore */ }
            }

            LastStatus = "Disconnected";
        }

        /// <summary>Send a raw WebSocket text frame (already-built Method/Body envelope).</summary>
        public async Task<bool> SendRawAsync(string envelopeJson)
        {
            ThrowIfDisposed();
            if (string.IsNullOrEmpty(envelopeJson))
            {
                LastError = "Empty envelope";
                return false;
            }

            ClientWebSocket socket;
            lock (m_Gate) socket = m_Socket;
            if (socket == null || socket.State != WebSocketState.Open)
            {
                LastError = "Not connected";
                LastStatus = "Send skipped: not connected";
                return false;
            }

            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(envelopeJson);
                await socket.SendAsync(
                        new ArraySegment<byte>(bytes),
                        WebSocketMessageType.Text,
                        true,
                        CancellationToken.None)
                    .ConfigureAwait(false);
                LastError = "";
                LastStatus = "Effect sent";
                return true;
            }
            catch (Exception e)
            {
                LastError = e.Message;
                LastStatus = "Send failed: " + e.Message;
                Debug.LogWarning("[TrueGear] Send failed: " + e.Message);
                return false;
            }
        }

        public Task<bool> SendPlayByContentAsync(string effectJson)
            => SendRawAsync(TrueGearProtocol.BuildPlayMessageFromEffectJson(effectJson));

        public Task<bool> SendHitAsync(float damageNormalized, int durationMs = 180)
            => SendRawAsync(TrueGearProtocol.BuildHitPlayMessage(damageNormalized, durationMs));

        public Task<bool> SendTestAsync()
            => SendRawAsync(TrueGearProtocol.BuildTestPlayMessage());

        async Task ReceiveLoopAsync(CancellationToken token)
        {
            var buffer = new byte[4096];
            while (!token.IsCancellationRequested)
            {
                ClientWebSocket socket;
                lock (m_Gate) socket = m_Socket;
                if (socket == null || socket.State != WebSocketState.Open)
                    break;

                try
                {
                    using (var ms = new MemoryStream())
                    {
                        WebSocketReceiveResult result;
                        do
                        {
                            result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), token)
                                .ConfigureAwait(false);
                            if (result.MessageType == WebSocketMessageType.Close)
                            {
                                LastStatus = "Server closed connection";
                                return;
                            }
                            ms.Write(buffer, 0, result.Count);
                        } while (!result.EndOfMessage);

                        if (ms.Length > 0)
                        {
                            string text = Encoding.UTF8.GetString(ms.GetBuffer(), 0, (int)ms.Length);
                            Debug.Log("[TrueGear] recv: " + text);
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception e)
                {
                    if (!token.IsCancellationRequested)
                    {
                        LastError = e.Message;
                        LastStatus = "Receive error: " + e.Message;
                        Debug.LogWarning("[TrueGear] Receive error: " + e.Message);
                    }
                    break;
                }
            }
        }

        void ThrowIfDisposed()
        {
            if (m_Disposed) throw new ObjectDisposedException(nameof(TrueGearWebSocketClient));
        }

        public void Dispose()
        {
            if (m_Disposed) return;
            m_Disposed = true;
            try
            {
                // Fire-and-forget disconnect on dispose — avoid sync-over-async deadlocks.
                _ = DisconnectAsync();
            }
            catch { /* ignore */ }
        }
    }
}
