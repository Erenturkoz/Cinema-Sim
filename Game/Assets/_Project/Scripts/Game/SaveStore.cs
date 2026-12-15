using System;
using System.IO;
using System.Security;
using System.Text;
using Cinema.Core;
using UnityEngine;

namespace Cinema.Game
{
    public enum LoadResult { None, Ok, FromBackup, Unreadable }

    public class SaveStore
    {
        private enum FileState { Missing, Valid, Broken, Newer, Inaccessible }
        private readonly string folder;
        private readonly string main;
        private readonly string backup;
        private readonly string temporary;
        private static readonly Encoding Utf8 = new UTF8Encoding(false, true);

        public static string DefaultFolder => Application.persistentDataPath;

        public SaveStore(string folder)
        {
            this.folder = folder;
            main = Path.Combine(folder, "save.json");
            backup = Path.Combine(folder, "save.bak");
            temporary = Path.Combine(folder, "save.tmp");
        }

        public LoadResult Load(out SaveData data)
        {
            data = null;
            FileState mainState = Read(main, out var loaded);
            if (mainState == FileState.Valid)
            {
                data = loaded;
                return LoadResult.Ok;
            }
            if (mainState == FileState.Newer)
            {
                // Leave the main in place as well, so another store cannot write over it.
                Keep(main, false);
                return LoadResult.Unreadable;
            }
            if (mainState == FileState.Broken) Keep(main, true);

            FileState backupState = Read(backup, out loaded);
            if (backupState == FileState.Valid)
            {
                data = loaded;
                return LoadResult.FromBackup;
            }
            if (backupState == FileState.Broken) Keep(backup, true);
            if (backupState == FileState.Newer) Keep(backup, false);
            return mainState == FileState.Missing && backupState == FileState.Missing
                ? LoadResult.None : LoadResult.Unreadable;
        }

        public bool Write(SaveData data)
        {
            try
            {
                if (data == null || data.Version != SaveData.CurrentVersion)
                {
                    Warn("Cannot write an unsupported save version.");
                    return false;
                }
                FileState mainState = Read(main, out _);
                FileState backupState = Read(backup, out _);
                if (mainState == FileState.Newer || backupState == FileState.Newer)
                {
                    Warn("Cannot overwrite a save from a newer game version. Clear it explicitly to start again.");
                    return false;
                }
                if (mainState == FileState.Inaccessible || backupState == FileState.Inaccessible)
                    return false;

                Directory.CreateDirectory(folder);
                byte[] bytes = Utf8.GetBytes(JsonUtility.ToJson(data, true));
                using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }

                // Do not rotate corrupt bytes over a usable backup after recovery.
                if (mainState == FileState.Broken && !Keep(main, true)) return false;
                if (File.Exists(main)) File.Replace(temporary, main, backup);
                else File.Move(temporary, main);
                return true;
            }
            catch (Exception ex) when (IsFileError(ex))
            {
                Warn("Save write failed: " + ex.Message);
                return false;
            }
        }

        public void Clear()
        {
            foreach (string path in new[] { main, backup, temporary })
            {
                try { File.Delete(path); }
                catch (Exception ex) when (IsFileError(ex))
                {
                    Warn("Save clear failed: " + ex.Message);
                }
            }
        }

        private static FileState Read(string path, out SaveData data)
        {
            data = null;
            string json;
            try { json = File.ReadAllText(path, Utf8); }
            catch (FileNotFoundException) { return FileState.Missing; }
            catch (DirectoryNotFoundException) { return FileState.Missing; }
            catch (DecoderFallbackException) { return FileState.Broken; }
            catch (Exception ex) when (IsFileError(ex))
            {
                Warn("Save read failed: " + ex.Message);
                return FileState.Inaccessible;
            }

            try
            {
                if (string.IsNullOrWhiteSpace(json)) return FileState.Broken;
                data = JsonUtility.FromJson<SaveData>(json);
                if (data == null || data.Version < 1) return FileState.Broken;
                if (data.Version > SaveData.CurrentVersion) return FileState.Newer;
                data.EnsureCollections();
                return FileState.Valid;
            }
            catch (ArgumentException) { return FileState.Broken; }
        }

        private static bool Keep(string path, bool move)
        {
            try
            {
                // Both operations refuse to overwrite an existing destination.
                string kept = path + ".broken-" + Guid.NewGuid().ToString("N");
                if (move) File.Move(path, kept);
                else File.Copy(path, kept, false);
                return true;
            }
            catch (Exception ex) when (IsFileError(ex))
            {
                Warn("Could not keep unreadable save: " + ex.Message);
                return false;
            }
        }

        private static bool IsFileError(Exception ex) => ex is IOException
            || ex is UnauthorizedAccessException || ex is SecurityException
            || ex is ArgumentException || ex is NotSupportedException;

        private static void Warn(string message) => Debug.LogWarning("[Cinema] " + message);
    }
}
