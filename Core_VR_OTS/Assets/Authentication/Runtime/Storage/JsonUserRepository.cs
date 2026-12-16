using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace VRCore.Authentication
{
    /// <summary>
    /// JSON file repository under Application.persistentDataPath. Re-reads the file when it changes on disk
    /// (so the Editor window and a running game see each other's edits) and writes atomically.
    /// Local file storage is NOT tamper-proof; see the limitations in the documentation.
    /// </summary>
    public sealed class JsonUserRepository : IUserRepository
    {
        private readonly string m_path;
        private readonly object m_lock = new object();
        private UserDatabase m_db = new UserDatabase();
        private long m_stamp = long.MinValue;

        public event Action Changed;
        public string LastWarning { get; private set; } = string.Empty;
        public string FilePath => m_path;

        public JsonUserRepository(string filePath = null)
        {
            m_path = string.IsNullOrEmpty(filePath)
                ? Path.Combine(Application.persistentDataPath, "Authentication", "users.json")
                : filePath;
        }

        public AuthResult Refresh()
        {
            AuthResult result;
            lock (m_lock)
            {
                result = LoadFromDisk();
            }
            if (result.Success) Changed?.Invoke();
            return result;
        }

        public IReadOnlyList<UserData> GetAll()
        {
            lock (m_lock)
            {
                EnsureFresh();
                var copy = new List<UserData>(m_db.users.Count);
                foreach (var u in m_db.users) copy.Add(u.Clone());
                return copy;
            }
        }

        public UserData FindById(string userId)
        {
            if (string.IsNullOrEmpty(userId)) return null;
            lock (m_lock)
            {
                EnsureFresh();
                int i = IndexOfId(userId);
                return i >= 0 ? m_db.users[i].Clone() : null;
            }
        }

        public UserData FindByUsername(string username)
        {
            if (string.IsNullOrWhiteSpace(username)) return null;
            lock (m_lock)
            {
                EnsureFresh();
                int i = IndexOfUsername(username.Trim(), null);
                return i >= 0 ? m_db.users[i].Clone() : null;
            }
        }

        public AuthResult Add(UserData user)
        {
            if (user == null) return AuthResult.Fail(AuthError.ValidationFailed, "No user supplied.");

            AuthResult result;
            lock (m_lock)
            {
                EnsureFresh();
                if (IndexOfUsername(user.username, null) >= 0)
                    return AuthResult.Fail(AuthError.DuplicateUsername, "That username is already taken.", "username");
                if (IndexOfId(user.userId) >= 0)
                    return AuthResult.Fail(AuthError.StorageError, "Duplicate user id.");

                m_db.users.Add(user.Clone());
                result = SaveOrRollback(() => m_db.users.RemoveAt(m_db.users.Count - 1), user);
            }
            if (result.Success) Changed?.Invoke();
            return result;
        }

        public AuthResult Update(UserData user)
        {
            if (user == null) return AuthResult.Fail(AuthError.ValidationFailed, "No user supplied.");

            AuthResult result;
            lock (m_lock)
            {
                EnsureFresh();
                int index = IndexOfId(user.userId);
                if (index < 0)
                    return AuthResult.Fail(AuthError.NotFound, "User no longer exists.");
                if (IndexOfUsername(user.username, user.userId) >= 0)
                    return AuthResult.Fail(AuthError.DuplicateUsername, "That username is already taken.", "username");

                UserData previous = m_db.users[index];
                m_db.users[index] = user.Clone();
                result = SaveOrRollback(() => m_db.users[index] = previous, user);
            }
            if (result.Success) Changed?.Invoke();
            return result;
        }

        public AuthResult Remove(string userId)
        {
            AuthResult result;
            lock (m_lock)
            {
                EnsureFresh();
                int index = IndexOfId(userId);
                if (index < 0)
                    return AuthResult.Fail(AuthError.NotFound, "User no longer exists.");

                UserData removed = m_db.users[index];
                m_db.users.RemoveAt(index);
                result = SaveOrRollback(() => m_db.users.Insert(index, removed), null);
            }
            if (result.Success) Changed?.Invoke();
            return result;
        }

        // ---------------------------------------------------------------- internals

        private int IndexOfId(string id)
        {
            if (string.IsNullOrEmpty(id)) return -1;
            for (int i = 0; i < m_db.users.Count; i++)
                if (string.Equals(m_db.users[i].userId, id, StringComparison.Ordinal)) return i;
            return -1;
        }

        private int IndexOfUsername(string username, string ignoreId)
        {
            if (string.IsNullOrEmpty(username)) return -1;
            for (int i = 0; i < m_db.users.Count; i++)
            {
                var u = m_db.users[i];
                if (ignoreId != null && u.userId == ignoreId) continue;
                if (string.Equals(u.username, username, StringComparison.OrdinalIgnoreCase)) return i;
            }
            return -1;
        }

        private void EnsureFresh()
        {
            if (m_stamp != CurrentStamp())
                LoadFromDisk();
        }

        private long CurrentStamp()
        {
            try
            {
                var info = new FileInfo(m_path);
                return info.Exists ? info.LastWriteTimeUtc.Ticks ^ info.Length : 0;
            }
            catch
            {
                return 0;
            }
        }

        private AuthResult LoadFromDisk()
        {
            LastWarning = string.Empty;
            try
            {
                string tmp = m_path + ".tmp";
                // Recover from a crash between delete and move during a previous save.
                if (!File.Exists(m_path) && File.Exists(tmp))
                    File.Move(tmp, m_path);

                if (!File.Exists(m_path))
                {
                    m_db = new UserDatabase();
                    m_stamp = CurrentStamp();
                    return AuthResult.Ok();
                }

                string json = File.ReadAllText(m_path);
                if (string.IsNullOrWhiteSpace(json))
                {
                    m_db = new UserDatabase();
                    m_stamp = CurrentStamp();
                    return AuthResult.Ok();
                }

                UserDatabase parsed = null;
                try { parsed = JsonUtility.FromJson<UserDatabase>(json); }
                catch (Exception) { parsed = null; }

                if (parsed == null || parsed.users == null)
                {
                    QuarantineCorruptFile();
                    return AuthResult.Ok();
                }

                m_db = Sanitize(parsed);
                m_stamp = CurrentStamp();
                return AuthResult.Ok();
            }
            catch (Exception e)
            {
                m_db = new UserDatabase();
                m_stamp = long.MinValue; // retry on next access
                LastWarning = "Could not read the user file: " + e.Message;
                Debug.LogWarning("[Auth] " + LastWarning);
                return AuthResult.Fail(AuthError.StorageError, LastWarning);
            }
        }

        private UserDatabase Sanitize(UserDatabase source)
        {
            var clean = new UserDatabase { version = source.version };
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int dropped = 0;

            foreach (var u in source.users)
            {
                bool valid = u != null &&
                             !string.IsNullOrEmpty(u.userId) && !string.IsNullOrWhiteSpace(u.username) &&
                             !string.IsNullOrEmpty(u.passwordHash) && !string.IsNullOrEmpty(u.passwordSalt) &&
                             u.hashIterations > 0;
                if (!valid || !ids.Add(u.userId) || !names.Add(u.username.Trim()))
                {
                    dropped++;
                    continue;
                }
                if (u.fullName == null) u.fullName = string.Empty;
                clean.users.Add(u);
            }

            if (dropped > 0)
            {
                LastWarning = $"{dropped} invalid or duplicate user record(s) were ignored.";
                Debug.LogWarning("[Auth] " + LastWarning);
            }
            return clean;
        }

        private void QuarantineCorruptFile()
        {
            m_db = new UserDatabase();
            try
            {
                string backup = Path.Combine(Path.GetDirectoryName(m_path) ?? string.Empty,
                    "users.corrupt-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss") + ".json");
                File.Move(m_path, backup);
                LastWarning = "The user file was corrupted and has been moved aside: " + Path.GetFileName(backup);
            }
            catch (Exception e)
            {
                LastWarning = "The user file is corrupted and could not be moved aside: " + e.Message;
            }
            Debug.LogWarning("[Auth] " + LastWarning);
            m_stamp = CurrentStamp();
        }

        private AuthResult SaveOrRollback(Action rollback, UserData returned)
        {
            try
            {
                string dir = Path.GetDirectoryName(m_path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

                string tmp = m_path + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(m_db, true));

                if (File.Exists(m_path))
                {
                    try { File.Replace(tmp, m_path, null); }
                    catch (Exception)
                    {
                        File.Delete(m_path);
                        File.Move(tmp, m_path);
                    }
                }
                else
                {
                    File.Move(tmp, m_path);
                }

                m_stamp = CurrentStamp();
                return AuthResult.Ok(returned?.ToPublicCopy());
            }
            catch (Exception e)
            {
                rollback();
                Debug.LogError("[Auth] Failed to save users: " + e.Message);
                return AuthResult.Fail(AuthError.StorageError, "Could not save user data: " + e.Message);
            }
        }
    }
}
