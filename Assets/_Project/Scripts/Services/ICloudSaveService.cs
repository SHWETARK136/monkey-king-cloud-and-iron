using System;

namespace MonkeyKing.Services
{
    public interface ICloudSaveService
    {
        void LoadCloudSave(string slotName, Action<bool, string> onComplete);
        void SaveCloudSave(string slotName, string jsonPayload, string description, Action<bool> onComplete);
    }
}
