using System;
using UnityEngine;
#if HAS_PLAY_GAMES_V2
using GooglePlayGames;
using GooglePlayGames.BasicApi;
#endif

namespace MonkeyKing.Services
{
    /// <summary>
    /// Google Play Games Services v2 sign-in integration.
    /// Automatically checks silent sign-in on launch without blocking offline play.
    /// Add scripting define symbol `HAS_PLAY_GAMES_V2` after importing the official
    /// Google Play Games plugin for Unity (v2) from GitHub.
    /// </summary>
    public sealed class PgsAuthService : IAuthService
    {
        public bool IsSignedIn { get; private set; }
        public string DisplayStatus { get; private set; } = "Guest (Offline)";
        public event Action<bool> OnAuthStateChanged;

        public void CheckAutomaticSignIn()
        {
#if UNITY_ANDROID && !UNITY_EDITOR && HAS_PLAY_GAMES_V2
            DisplayStatus = "Checking Google Play Games...";
            PlayGamesPlatform.Instance.Authenticate(HandleAuthResult);
#else
            IsSignedIn = false;
            DisplayStatus = "Guest Mode (Editor/No PGS v2)";
            OnAuthStateChanged?.Invoke(false);
#endif
        }

        public void SignInManually()
        {
#if UNITY_ANDROID && !UNITY_EDITOR && HAS_PLAY_GAMES_V2
            DisplayStatus = "Signing in...";
            PlayGamesPlatform.Instance.ManuallyAuthenticate(HandleAuthResult);
#else
            Debug.Log("[PgsAuthService] Mock manual sign-in succeeded (Editor/offline preview).");
            IsSignedIn = true;
            DisplayStatus = "Mock Player (Editor)";
            OnAuthStateChanged?.Invoke(true);
#endif
        }

        public void RequestServerAuthCode(Action<string> onCodeReceived)
        {
#if UNITY_ANDROID && !UNITY_EDITOR && HAS_PLAY_GAMES_V2
            if (!IsSignedIn)
            {
                onCodeReceived?.Invoke(null);
                return;
            }
            PlayGamesPlatform.Instance.RequestServerSideAccess(
                forceRefreshToken: false,
                callback: code => onCodeReceived?.Invoke(code)
            );
#else
            onCodeReceived?.Invoke(null);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR && HAS_PLAY_GAMES_V2
        private void HandleAuthResult(SignInStatus status)
        {
            IsSignedIn = (status == SignInStatus.Success);
            DisplayStatus = IsSignedIn ? "Signed in (Play Games)" : "Guest (Tap Sign In)";
            OnAuthStateChanged?.Invoke(IsSignedIn);
        }
#endif
    }
}
