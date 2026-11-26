#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace KnotLoose
{
    /// <summary>
    /// The iOS bridge in Assets/Plugins/iOS/KnotLooseNative.mm. Everywhere else these calls return safe defaults,
    /// so callers don't need their own platform checks.
    /// </summary>
    public static class IosNative
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern int KnotLoose_TrackingStatus();
        [DllImport("__Internal")] private static extern void KnotLoose_RequestTracking();
        [DllImport("__Internal")] private static extern int KnotLoose_TrackingResult();
        [DllImport("__Internal")] [return: MarshalAs(UnmanagedType.I1)] private static extern bool KnotLoose_ReduceMotion();
        [DllImport("__Internal")] [return: MarshalAs(UnmanagedType.I1)] private static extern bool KnotLoose_IsPad();

        public static int TrackingStatus() => KnotLoose_TrackingStatus();
        public static void RequestTracking() => KnotLoose_RequestTracking();
        public static int TrackingResult() => KnotLoose_TrackingResult();
        public static bool ReduceMotion() => KnotLoose_ReduceMotion();
        /// <summary>An iPad, or a Mac running the iPad version: played either way round, like an Android tablet.</summary>
        public static bool IsPad() => KnotLoose_IsPad();
#else
        public static int TrackingStatus() => Tracking.Authorized;
        public static void RequestTracking() { }
        public static int TrackingResult() => Tracking.Authorized;
        public static bool ReduceMotion() => false;
        public static bool IsPad() => false;
#endif
    }
}
