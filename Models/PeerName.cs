using SQLite;

namespace Killer_Of_MAX.Models
{
    public class PeerName
    {
        [PrimaryKey]
        public string PeerId { get; set; }
        public string DisplayName { get; set; }
    }
}