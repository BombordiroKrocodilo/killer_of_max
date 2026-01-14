using System;
using System.Net;

namespace Killer_Of_MAX.Models
{
    public class Peer
    {
        public string UserId { get; set; }
        public string SessionId { get; set; }

        public string DisplayName { get; set; }
        public IPEndPoint EndPoint { get; set; }
        public DateTime LastSeenUtc { get; set; }
        public string Id => UserId;
    }
}
