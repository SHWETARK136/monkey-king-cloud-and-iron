using System;
using System.Collections.Generic;

namespace MonkeyKing.Core
{
    /// <summary>
    /// Lightweight service locator for runtime services (Auth, Cloud Save, Billing, SaveManager).
    /// Supports swapping real Android SDK implementations with Editor mocks seamlessly.
    /// </summary>
    public static class ServiceRegistry
    {
        private static readonly Dictionary<Type, object> Services = new Dictionary<Type, object>();

        public static void Register<T>(T service) where T : class
        {
            if (service == null)
            {
                throw new ArgumentNullException(nameof(service));
            }
            Services[typeof(T)] = service;
        }

        public static T Get<T>() where T : class
        {
            return Services.TryGetValue(typeof(T), out var service) ? (T)service : null;
        }

        public static bool TryGet<T>(out T service) where T : class
        {
            if (Services.TryGetValue(typeof(T), out var obj))
            {
                service = (T)obj;
                return true;
            }
            service = null;
            return false;
        }

        public static void Clear()
        {
            Services.Clear();
        }
    }
}
