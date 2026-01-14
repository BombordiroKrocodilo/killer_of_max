using System;
using System.IO;
using Microsoft.Maui.Storage;

namespace Killer_Of_MAX.Services
{
    public static class UserIdentityService
    {
        private static string _userId;
        private const string UserIdFileName = "user_id.txt";

        public static string GetOrCreateUserId()
        {
            if (!string.IsNullOrEmpty(_userId))
                return _userId;

            try
            {
                var path = Path.Combine(FileSystem.AppDataDirectory, UserIdFileName);

                if (File.Exists(path))
                {
                    _userId = File.ReadAllText(path).Trim();
                }
                else
                {
                    _userId = Guid.NewGuid().ToString();
                    File.WriteAllText(path, _userId);
                }

                return _userId;
            }
            catch
            {
                return Guid.NewGuid().ToString();
            }
        }

        public static string GetOrCreateUserName()
        {
            const string UserNameFileName = "user_name.txt";

            try
            {
                var path = Path.Combine(FileSystem.AppDataDirectory, UserNameFileName);

                if (File.Exists(path))
                {
                    return File.ReadAllText(path).Trim();
                }
                else
                {
                    var name = $"User-{Environment.MachineName}";
                    File.WriteAllText(path, name);
                    return name;
                }
            }
            catch
            {
                return $"User-{Environment.MachineName}";
            }
        }

        public static void SetUserName(string name)
        {
            const string UserNameFileName = "user_name.txt";

            try
            {
                var path = Path.Combine(FileSystem.AppDataDirectory, UserNameFileName);
                File.WriteAllText(path, name);
            }
            catch { }
        }
    }
}
