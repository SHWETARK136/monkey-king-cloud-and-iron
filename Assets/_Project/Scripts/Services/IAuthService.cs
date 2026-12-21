using System;

namespace MonkeyKing.Services
{
    public interface IAuthService
    {
        bool IsSignedIn { get; }
        string DisplayStatus { get; }
        event Action<bool> OnAuthStateChanged;

        void CheckAutomaticSignIn();
        void SignInManually();
        void RequestServerAuthCode(Action<string> onCodeReceived);
    }
}
