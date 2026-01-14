using SQLite;
using System;

namespace Killer_Of_MAX.Models
{
    public class ChatMessage
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [Indexed]
        public string PeerId { get; set; }

        public string From { get; set; }

        public bool IsLocal { get; set; }

        public ChatMessageType Type { get; set; }

        [MaxLength(500)]
        public string Text { get; set; }

        public byte[] ImageBytes { get; set; }

        public DateTime TimestampUtc { get; set; }
    }

    public enum ChatMessageType
    {
        Text = 0,
        Image = 1,
        Emoji = 2 
    }
}
