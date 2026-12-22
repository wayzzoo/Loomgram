using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Loomgram.Telegram
{
    internal sealed class TelegramProfile
    {
        private readonly string directory;
        private readonly byte[] entropy;

        internal TelegramProfile() : this(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)) {}

        internal TelegramProfile(string root)
        {
            if (string.IsNullOrEmpty(root) || !Path.IsPathRooted(root))
                throw new ArgumentException("Expected a local application data path.");
#if DEBUG
            const string channel = "development";
#else
            const string channel = "release";
#endif
            directory = Path.Combine(root, "Loomgram", channel);
            entropy = Encoding.UTF8.GetBytes("Loomgram/tdlib/" + channel);
        }

        internal string Database { get { return Path.Combine(directory, "database"); } }
        internal string Files { get { return Path.Combine(directory, "files"); } }

        // Never silently replace a lost database key on an existing profile.
        internal byte[] OpenKey()
        {
            string path = Path.Combine(directory, "database.dpapi");
            if (!File.Exists(path))
            {
                if (Directory.Exists(Database) || Directory.Exists(Files))
                    throw new CryptographicException("Missing Telegram profile key.");

                Directory.CreateDirectory(directory);
                byte[] key = new byte[32];
                try
                {
                    using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(key);
                    byte[] blob = ProtectedData.Protect(key, entropy, DataProtectionScope.CurrentUser);
                    using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        output.Write(blob, 0, blob.Length);
                        output.Flush(true);
                    }
                }
                finally { Array.Clear(key, 0, key.Length); }
            }

            var result = ProtectedData.Unprotect(File.ReadAllBytes(path), entropy, DataProtectionScope.CurrentUser);
            if (result.Length == 32) return result;
            Array.Clear(result, 0, result.Length);
            throw new CryptographicException("Invalid Telegram profile key.");
        }
    }
}
