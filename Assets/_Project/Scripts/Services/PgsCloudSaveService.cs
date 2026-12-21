using System;
using System.Text;
using UnityEngine;
#if HAS_PLAY_GAMES_V2
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using GooglePlayGames.BasicApi.SavedGame;
#endif

namespace MonkeyKing.Services
{
    /// <summary>
    /// Google Play Games Services v2 Cloud Save wrapper (ISavedGameClient).
    /// Add `HAS_PLAY_GAMES_V2` after importing the official Play Games v2 Unity plugin.
    /// </summary>
    public sealed class PgsCloudSaveService : ICloudSaveService
    {
        private readonly IAuthService _auth;

        public PgsCloudSaveService(IAuthService auth)
        {
            _auth = auth;
        }

        public void LoadCloudSave(string slotName, Action<bool, string> onComplete)
        {
            if (_auth == null || !_auth.IsSignedIn)
            {
                onComplete?.Invoke(false, null);
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR && HAS_PLAY_GAMES_V2
            ISavedGameClient savedGameClient = PlayGamesPlatform.Instance.SavedGame;
            savedGameClient.OpenWithAutomaticConflictResolution(
                slotName,
                DataSource.ReadCacheOrNetwork,
                ConflictResolutionStrategy.UseLongestPlaytime,
                (status, metadata) =>
                {
                    if (status != SavedGameRequestStatus.Success)
                    {
                        onComplete?.Invoke(false, null);
                        return;
                    }
                    savedGameClient.ReadBinaryData(metadata, (readStatus, bytes) =>
                    {
                        if (readStatus == SavedGameRequestStatus.Success && bytes != null)
                        {
                            string json = Encoding.UTF8.GetString(bytes);
                            onComplete?.Invoke(true, json);
                        }
                        else
                        {
                            onComplete?.Invoke(false, null);
                        }
                    });
                });
#else
            onComplete?.Invoke(false, null);
#endif
        }

        public void SaveCloudSave(string slotName, string jsonPayload, string description, Action<bool> onComplete)
        {
            if (_auth == null || !_auth.IsSignedIn || string.IsNullOrEmpty(jsonPayload))
            {
                onComplete?.Invoke(false);
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR && HAS_PLAY_GAMES_V2
            ISavedGameClient savedGameClient = PlayGamesPlatform.Instance.SavedGame;
            savedGameClient.OpenWithAutomaticConflictResolution(
                slotName,
                DataSource.ReadCacheOrNetwork,
                ConflictResolutionStrategy.UseLongestPlaytime,
                (status, metadata) =>
                {
                    if (status != SavedGameRequestStatus.Success)
                    {
                        onComplete?.Invoke(false);
                        return;
                    }
                    var update = new SavedGameMetadataUpdate.Builder()
                        .WithUpdatedDescription(description)
                        .Build();
                    byte[] bytes = Encoding.UTF8.GetBytes(jsonPayload);
                    savedGameClient.CommitUpdate(metadata, update, bytes, (commitStatus, _) =>
                    {
                        onComplete?.Invoke(commitStatus == SavedGameRequestStatus.Success);
                    });
                });
#else
            Debug.Log($"[PgsCloudSaveService] Mock cloud save skipped ({jsonPayload.Length} bytes).");
            onComplete?.Invoke(true);
#endif
        }
    }
}
