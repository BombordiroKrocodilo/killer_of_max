using SQLite;
using Killer_Of_MAX.Models;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.IO;
using Microsoft.Maui.Storage;

namespace Killer_Of_MAX.Data
{
    public class ChatDatabase
    {
        readonly SQLiteAsyncConnection _database;

        public ChatDatabase()
        {
            var dbPath = Path.Combine(FileSystem.AppDataDirectory, "chat.db3");
            _database = new SQLiteAsyncConnection(dbPath);
            _database.CreateTableAsync<ChatMessage>().Wait();
            _database.CreateTableAsync<PeerName>().Wait();
        }

        public Task<List<ChatMessage>> GetMessagesAsync(string peerId)
        {
            return _database.Table<ChatMessage>()
                .Where(m => m.PeerId == peerId)
                .OrderBy(m => m.TimestampUtc)
                .ToListAsync();
        }

        public Task<int> SaveMessageAsync(ChatMessage message)
        {
            return _database.InsertAsync(message);
        }

        public Task<List<PeerName>> GetPeerNamesAsync()
        {
            return _database.Table<PeerName>().ToListAsync();
        }

        public Task<int> SavePeerNameAsync(PeerName name)
        {
            return _database.InsertOrReplaceAsync(name);
        }
    }
}