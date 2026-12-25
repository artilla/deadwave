using System;
using System.IO;
using System.Text;
using UnityEngine;

// A successful commit replaces one complete snapshot. Never combine a new
// balance with an old list of outstanding deliveries.
internal static class LocalSave
{
#if DEADWAVE_WALLET_TEST && (UNITY_EDITOR || DEVELOPMENT_BUILD)
    const string Wallet = "wallet.dwtest.v1";
    const string Progress = "progress.dwtest.v1";
#elif UNITY_EDITOR || DEVELOPMENT_BUILD || DEADWAVE_WEEKLY_TEST
    const string Wallet = "wallet.dwweekly.v1";
    const string Progress = "progress.dwweekly.v1";
#else
    const string Wallet = "wallet.v1";
    const string Progress = "progress.v1";
#endif
    public static string ReadWallet() => Read(Wallet);
    public static void WriteWallet(string json) => Write(Wallet, json);
    public static T LoadProgress<T>(Func<T> legacy)
    {
        var data = Read(Progress);
        return data == null ? legacy() : ES3.Deserialize<T>(Convert.FromBase64String(data));
    }
    public static void SaveProgress<T>(T value) =>
        Write(Progress, Convert.ToBase64String(ES3.Serialize(value)));

    public static void ArchiveInventory(string snapshot)
    {
        if (!string.IsNullOrEmpty(snapshot))
            Store(Wallet + ".inventory.damaged." + DateTime.UtcNow.Ticks, snapshot);
    }

    public static void ArchiveProgress()
    {
        foreach (string name in new[] { Progress, Progress + ".backup" })
        {
            var data = Fetch(name);
            if (data != null) Store(name + ".damaged." + DateTime.UtcNow.Ticks, data);
        }
    }

    static string Read(string name)
    {
        // An inaccessible primary is not proof of corruption. Never overwrite it
        // with a possibly older mirror after a permissions or Keychain failure.
        string primary = Fetch(name);
        Exception fault = null;
        try
        {
            if (primary != null) return Unpack(primary);
        }
        catch (InvalidDataException e) { fault = e; }
        var mirror = Fetch(name + ".backup");
        if (mirror == null)
        {
            if (fault != null) throw fault;
            return null;
        }
        var restored = Unpack(mirror);
        if (primary != null) Store(name + ".damaged." + DateTime.UtcNow.Ticks, primary);
        Store(name, mirror);
        Debug.LogWarning("Recovered " + name + " from local backup.");
        return restored;
    }

    static string Checksum(string body)
    {
        using var hash = System.Security.Cryptography.SHA256.Create();
        return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(body)));
    }

    static string Unpack(string data)
    {
        if (data.Length < 46 || data[44] != ':' || data.Substring(0,44) != Checksum(data.Substring(45)))
            throw new InvalidDataException("Damaged save");
        return data.Substring(45);
    }

    static void Write(string name, string body)
    {
        string snapshot = Checksum(body) + ":" + body;
        Store(name, snapshot);
        if (name == Wallet)
        {
            // Never acknowledge a paid order when only one copy was written.
            Store(name + ".backup", snapshot);
            if (Fetch(name) != snapshot || Fetch(name + ".backup") != snapshot)
                throw new IOException("Wallet verification failed");
            return;
        }
        try { Store(name + ".backup", snapshot); }
        catch (Exception e) { Debug.LogWarning("Backup failed: " + e.Message); }
    }

#if UNITY_IOS && !UNITY_EDITOR
    // The wallet (including paid transaction IDs) stays in the app's Keychain.
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern int DWRead(string name, [System.Runtime.InteropServices.Out] byte[] bytes, int capacity);
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern int DWWrite(string name, byte[] bytes, int size);
#endif
    static string Fetch(string name)
    {
#if UNITY_IOS && !UNITY_EDITOR
        if (name.StartsWith(Wallet, StringComparison.Ordinal))
        {
            int size = DWRead(name, null, 0);
            if (size == 0) return null;
            if (size < 0) throw new IOException("Wallet unavailable");
            var bytes = new byte[size];
            if (DWRead(name, bytes, size) != size) throw new IOException("Wallet read failed");
            return Encoding.UTF8.GetString(bytes);
        }
#endif
        string path = Path.Combine(Application.persistentDataPath, name);
        try { return File.ReadAllText(path); }
        catch (FileNotFoundException) { return null; }
    }

    static void Store(string name, string data)
    {
#if UNITY_IOS && !UNITY_EDITOR
        if (name.StartsWith(Wallet, StringComparison.Ordinal))
        {
            var bytes = Encoding.UTF8.GetBytes(data);
            if (DWWrite(name, bytes, bytes.Length) != 0) throw new IOException("Wallet save failed");
            return;
        }
#endif
        string path = Path.Combine(Application.persistentDataPath, name);
        string temp = path + ".tmp";
        File.WriteAllText(temp, data);
        if (File.Exists(path)) File.Replace(temp, path, null);
        else File.Move(temp, path);
    }
}
