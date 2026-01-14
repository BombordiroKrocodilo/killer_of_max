using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Killer_Of_MAX.Models;

namespace Killer_Of_MAX.Services
{
    public class PeerDiscoveryService : IDisposable
    {
        private UdpClient _udpClient;
        private readonly string _userId;
        private readonly string _sessionId;
        private readonly string _userName;
        private const int DiscoveryPort = 8888;
        private bool _running;

        public event Action<Peer> PeerDiscovered;

        public PeerDiscoveryService(string userName)
        {
            _userId = UserIdentityService.GetOrCreateUserId();
            _sessionId = Guid.NewGuid().ToString();
            _userName = userName;
            StartDiscovery();
        }

        void StartDiscovery()
        {
            _udpClient = new UdpClient(DiscoveryPort);
            _udpClient.EnableBroadcast = true;
            _running = true;

            Task.Run(async () =>
            {
                while (_running)
                {
                    await BroadcastPresence();
                    await Task.Delay(5000);
                }
            });

            Task.Run(async () =>
            {
                while (_running)
                {
                    try
                    {
                        var result = await _udpClient.ReceiveAsync();
                        ProcessAnnouncement(result.Buffer, result.RemoteEndPoint);
                    }
                    catch { }
                }
            });
        }

        async Task BroadcastPresence()
        {
            try
            {
                var announcement = new
                {
                    UserId = _userId,
                    SessionId = _sessionId,
                    UserName = _userName,
                    Timestamp = DateTime.UtcNow
                };

                var json = JsonSerializer.Serialize(announcement);
                var data = Encoding.UTF8.GetBytes(json);
                await _udpClient.SendAsync(data, data.Length, new IPEndPoint(IPAddress.Broadcast, DiscoveryPort));
            }
            catch { }
        }

        void ProcessAnnouncement(byte[] data, IPEndPoint endpoint)
        {
            try
            {
                var json = Encoding.UTF8.GetString(data);
                var announcement = JsonSerializer.Deserialize<JsonElement>(json);

                var userId = announcement.GetProperty("UserId").GetString();
                var sessionId = announcement.GetProperty("SessionId").GetString();
                var userName = announcement.GetProperty("UserName").GetString();

                if (userId == _userId)
                    return;

                var peer = new Peer
                {
                    UserId = userId, 
                    SessionId = sessionId,
                    DisplayName = userName,
                    EndPoint = new IPEndPoint(endpoint.Address, 9999),
                    LastSeenUtc = DateTime.UtcNow
                };

                PeerDiscovered?.Invoke(peer);
            }
            catch { }
        }

        public void Dispose()
        {
            _running = false;
            _udpClient?.Close();
        }
    }
}
