using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Pokedex.Services;

// Persists raw API responses and images between runs so repeat visits need no network at all
public static class DiskCache
{
    private static readonly string Dir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PokedexApp", "cache");

    private static string PathFor(string key) =>
        Path.Combine(Dir, Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(key))));

    public static byte[]? Read(string key, TimeSpan? maxAge = null)
    {
        try {
            string path = PathFor(key);
            if (!File.Exists(path)) return null;
            if (maxAge != null && DateTime.UtcNow - File.GetLastWriteTimeUtc(path) > maxAge) return null;
            return File.ReadAllBytes(path);
        } catch (IOException) { return null; }
    }

    public static void Delete(string key)
    {
        try { File.Delete(PathFor(key)); } catch (IOException) { }
    }

    // Keeps the cache bounded: drops anything older than 90 days, then the oldest files until it is under the cap
    public static void Prune(long maxBytes = 400L * 1024 * 1024)
    {
        try {
            if (!Directory.Exists(Dir)) return;
            var files = new DirectoryInfo(Dir).GetFiles().OrderBy(f => f.LastWriteTimeUtc).ToList();
            long total = files.Sum(f => f.Length);
            foreach (var f in files) {
                if (total <= maxBytes && f.LastWriteTimeUtc > DateTime.UtcNow.AddDays(-90)) break;
                total -= f.Length;
                f.Delete();
            }
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    public static void Write(string key, byte[] bytes)
    {
        try {
            Directory.CreateDirectory(Dir);
            string path = PathFor(key);
            string tmp = path + ".tmp" + Environment.CurrentManagedThreadId;
            File.WriteAllBytes(tmp, bytes);
            File.Move(tmp, path, true);
        } catch (IOException) { /* a cache write failing must never break the app */ }
    }
}
