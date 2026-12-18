using System;
using UnityEngine;

namespace NightCafe.Services
{
    /// <summary>
    /// 1.3.0: the two system sheets the game opens over itself - Android's share sheet and
    /// Google Play's in-app review card. Both are best effort: a failure is logged, never shown.
    /// </summary>
    public static class AndroidSheets
    {
        public const string StoreLink = "https://play.google.com/store/apps/details?id=com.mikoch81.nightcafe";

        /// <summary>Hands a line of text to whatever the player picks (messenger, mail, clipboard).</summary>
        public static void Share(string text)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using AndroidJavaObject activity = Activity();
                using var intentClass = new AndroidJavaClass("android.content.Intent");
                using var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND");
                intent.Call<AndroidJavaObject>("setType", "text/plain").Dispose();
                intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", text).Dispose();
                using AndroidJavaObject chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, "Night Café");
                activity.Call("startActivity", chooser);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[NightCafe] Share failed: {e.Message}");
            }
#else
            GUIUtility.systemCopyBuffer = text;
            Debug.Log($"[NightCafe] Share (copied): {text}");
#endif
        }

        /// <summary>
        /// Asks Play for its review card (com.google.android.play:review, see mainTemplate.gradle).
        /// Play decides whether it really shows - quota, and never outside a Store install.
        /// </summary>
        public static void AskForReview()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                AndroidJavaObject activity = Activity();
                using var factory = new AndroidJavaClass("com.google.android.play.core.review.ReviewManagerFactory");
                AndroidJavaObject manager = factory.CallStatic<AndroidJavaObject>("create", activity);
                using AndroidJavaObject request = manager.Call<AndroidJavaObject>("requestReviewFlow");
                request.Call<AndroidJavaObject>("addOnCompleteListener", new OnComplete(task =>
                {
                    try
                    {
                        if (!task.Call<bool>("isSuccessful"))
                            return;

                        using AndroidJavaObject info = task.Call<AndroidJavaObject>("getResult");
                        manager.Call<AndroidJavaObject>("launchReviewFlow", activity, info).Dispose();
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning($"[NightCafe] Review card failed: {e.Message}");
                    }
                })).Dispose();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[NightCafe] Review request failed: {e.Message}");
            }
#else
            Debug.Log("[NightCafe] Review card requested (Android only).");
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject Activity()
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            return player.GetStatic<AndroidJavaObject>("currentActivity");
        }

        sealed class OnComplete : AndroidJavaProxy
        {
            readonly Action<AndroidJavaObject> _done;

            public OnComplete(Action<AndroidJavaObject> done) : base("com.google.android.gms.tasks.OnCompleteListener") => _done = done;

            // Called by name from Java.
            public void onComplete(AndroidJavaObject task) => _done(task);
        }
#endif
    }
}
