using System;
using System.IO;
using MonkeyKing.Core;
using UnityEngine;

namespace MonkeyKing.Progression
{
    /// <summary>
    /// Atomic, offline-safe JSON persistence (writes save.tmp -> rotates save.bak -> replaces save.json)
    /// so sudden Android app termination cannot corrupt player progress.
    /// </summary>
    public sealed class SaveManager
    {
        public SaveData Data { get; private set; }
        public event Action<SaveData> OnSaveLoaded;

        private readonly string _savePath;
        private readonly string _tempPath;
        private readonly string _backupPath;

        public SaveManager()
        {
            string dir = Application.persistentDataPath;
            _savePath = Path.Combine(dir, "wukong_save.json");
            _tempPath = Path.Combine(dir, "wukong_save.tmp");
            _backupPath = Path.Combine(dir, "wukong_save.bak");
            LoadOrCreate();
        }

        public SaveData LoadOrCreate()
        {
            SaveData loaded = TryReadFile(_savePath) ?? TryReadFile(_backupPath);
            if (loaded == null)
            {
                loaded = new SaveData
                {
                    schemaVersion = GameConfig.CurrentSaveSchemaVersion,
                    profileId = Guid.NewGuid().ToString("N"),
                    lastModifiedUtcIso = DateTime.UtcNow.ToString("O")
                };
            }
            Data = loaded;
            OnSaveLoaded?.Invoke(Data);
            return Data;
        }

        public void SaveLocal(bool markPendingCloudSync = true)
        {
            if (Data == null) return;
            Data.schemaVersion = GameConfig.CurrentSaveSchemaVersion;
            Data.lastModifiedUtcIso = DateTime.UtcNow.ToString("O");
            if (markPendingCloudSync) Data.pendingCloudSync = true;

            string json = JsonUtility.ToJson(Data, prettyPrint: false);
            try
            {
                File.WriteAllText(_tempPath, json);
                if (File.Exists(_savePath))
                {
                    File.Copy(_savePath, _backupPath, overwrite: true);
                }
                if (File.Exists(_savePath))
                {
                    File.Delete(_savePath);
                }
                File.Move(_tempPath, _savePath);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] Local save failed: {ex.Message}");
            }
        }

        public void ApplyCloudJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return;
            try
            {
                var cloud = JsonUtility.FromJson<SaveData>(json);
                if (cloud != null)
                {
                    Data = cloud;
                    Data.pendingCloudSync = false;
                    SaveLocal(markPendingCloudSync: false);
                    OnSaveLoaded?.Invoke(Data);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] Failed to parse cloud save JSON: {ex.Message}");
            }
        }

        public string ExportJson()
        {
            return JsonUtility.ToJson(Data, prettyPrint: false);
        }

        public void ResetLocalProgress()
        {
            try
            {
                if (File.Exists(_savePath)) File.Delete(_savePath);
                if (File.Exists(_backupPath)) File.Delete(_backupPath);
                if (File.Exists(_tempPath)) File.Delete(_tempPath);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] Reset warning: {ex.Message}");
            }
            LoadOrCreate();
        }

        private static SaveData TryReadFile(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                string json = File.ReadAllText(path);
                return string.IsNullOrWhiteSpace(json) ? null : JsonUtility.FromJson<SaveData>(json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] Could not read {path}: {ex.Message}");
                return null;
            }
        }
    }
}
