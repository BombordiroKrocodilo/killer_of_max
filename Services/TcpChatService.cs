using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Killer_Of_MAX.Models;
using System.IO;

namespace Killer_Of_MAX.Services
{
    public class TcpChatService : IDisposable
    {
        private TcpListener _listener;
        private readonly string _myName;
        private readonly string _myUserId;
        private bool _running;

        public event Action<ChatMessage> MessageReceived;

        public TcpChatService(string myName)
        {
            _myName = myName;
            _myUserId = UserIdentityService.GetOrCreateUserId();
            StartListener();
        }

        void StartListener()
        {
            _listener = new TcpListener(IPAddress.Any, 9999);
            _listener.Start();
            _running = true;

            Task.Run(async () =>
            {
                while (_running)
                {
                    try
                    {
                        var client = await _listener.AcceptTcpClientAsync();
                        _ = HandleClient(client);
                    }
                    catch { }
                }
            });
        }

        async Task HandleClient(TcpClient client)
        {
            try
            {
                using (client)
                {
                    var stream = client.GetStream();
                    var buffer = new byte[65536];
                    var bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);

                    if (bytesRead > 0)
                    {
                        var json = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                        var envelope = JsonSerializer.Deserialize<MessageEnvelope>(json);

                        if (envelope != null)
                        {
                            var msg = new ChatMessage
                            {
                                PeerId = envelope.SenderId,
                                From = envelope.SenderName,
                                IsLocal = false,
                                Type = envelope.Type,
                                Text = envelope.Text,
                                ImageBytes = envelope.ImageBytes,
                                TimestampUtc = envelope.Timestamp
                            };

                            MessageReceived?.Invoke(msg);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error handling client: {ex.Message}");
            }
        }

        public async Task SendTextAsync(Peer peer, string text)
        {
            try
            {
                var envelope = new MessageEnvelope
                {
                    SenderId = _myUserId,
                    SenderName = _myName,
                    Type = ChatMessageType.Text,
                    Text = text,
                    Timestamp = DateTime.UtcNow
                };

                await SendEnvelope(peer, envelope);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error sending text: {ex.Message}");
            }
        }

        public async Task SendImageAsync(Peer peer, byte[] imageBytes)
        {
            try
            {
                var envelope = new MessageEnvelope
                {
                    SenderId = _myUserId,
                    SenderName = _myName,
                    Type = ChatMessageType.Image,
                    ImageBytes = imageBytes,
                    Timestamp = DateTime.UtcNow
                };

                await SendEnvelope(peer, envelope);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error sending image: {ex.Message}");
            }
        }

        private async Task SendEnvelope(Peer peer, MessageEnvelope envelope)
        {
            try
            {
                using (var client = new TcpClient())
                {
                    await client.ConnectAsync(peer.EndPoint.Address, peer.EndPoint.Port);
                    var stream = client.GetStream();

                    var json = JsonSerializer.Serialize(envelope);
                    var data = Encoding.UTF8.GetBytes(json);

                    await stream.WriteAsync(data, 0, data.Length);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error sending envelope: {ex.Message}");
                throw;
            }
        }

        public void Dispose()
        {
            _running = false;
            _listener?.Stop();
        }
    }

    public class MessageEnvelope
    {
        public string SenderId { get; set; }
        public string SenderName { get; set; }
        public ChatMessageType Type { get; set; }
        public string Text { get; set; }
        public byte[] ImageBytes { get; set; }
        public DateTime Timestamp { get; set; }
    }
}