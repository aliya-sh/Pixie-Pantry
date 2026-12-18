using UnityEngine;

/// <summary>
/// Short vibrations on phones, switched on/off in Settings (Haptics.Enabled).
/// Android: a short one-shot buzz of a few milliseconds through the phone's Vibrator
/// service, which feels like a tap. (Handheld.Vibrate always buzzes for about half a
/// second, too long for every refused crate.) iOS has only Handheld.Vibrate, so there it
/// is kept for the big moments (win, lose). In the Editor and on PC nothing happens.
/// Using Handheld.Vibrate anywhere in the code also makes Unity add the VIBRATE
/// permission to the Android manifest, which the short buzz needs too.
/// </summary>
public static class Haptics
{
    public static bool Enabled = true;

    /// <summary>A light tap (refused crate, served bowl).</summary>
    public static void Tap() => Buzz(25, false);

    /// <summary>A stronger buzz for a win or a loss.</summary>
    public static void Strong() => Buzz(80, true);

    private static void Buzz(long milliseconds, bool important)
    {
        if (!Enabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!AndroidBuzz(milliseconds) && important) Handheld.Vibrate();
#elif UNITY_IOS && !UNITY_EDITOR
        if (important) Handheld.Vibrate();
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private static AndroidJavaObject vibrator;
    private static int sdk;

    private static bool AndroidBuzz(long ms)
    {
        try
        {
            if (vibrator == null)
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    sdk = version.GetStatic<int>("SDK_INT");
            }
            if (vibrator == null) return false;
            if (sdk >= 26)
            {
                // Android 8+: VibrationEffect.createOneShot(ms, DEFAULT_AMPLITUDE = -1)
                using (var effect = new AndroidJavaClass("android.os.VibrationEffect"))
                using (AndroidJavaObject oneShot = effect.CallStatic<AndroidJavaObject>("createOneShot", ms, -1))
                    vibrator.Call("vibrate", oneShot);
            }
            else
            {
                vibrator.Call("vibrate", ms);
            }
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Haptics: short vibration not available (" + e.Message + ")");
            return false;
        }
    }
#endif
}
