using UnityEngine;

namespace BoardGames.UI
{
    public class GameFeedback : MonoBehaviour
    {
        private static GameFeedback _instance;
        private AudioSource _audio;
        private AudioClip _click, _capture, _card, _win;

        private static GameFeedback Ensure()
        {
            if (_instance == null)
            {
                var go = new GameObject("GameFeedback");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<GameFeedback>();
                _instance._audio = go.AddComponent<AudioSource>();
                _instance._audio.playOnAwake = false;

                _instance._click   = Resources.Load<AudioClip>("Audio/click");
                _instance._capture = Resources.Load<AudioClip>("Audio/capture");
                _instance._card    = Resources.Load<AudioClip>("Audio/card");
                _instance._win     = Resources.Load<AudioClip>("Audio/win");
            }
            return _instance;
        }

        public static void PlayClick()
        {
            var inst = Ensure();
            if (inst._click != null) inst._audio.PlayOneShot(inst._click, 0.7f);
        }

        public static void PlayCard()
        {
            var inst = Ensure();
            if (inst._card != null) inst._audio.PlayOneShot(inst._card, 0.7f);
        }

        public static void PlayCapture(bool vibrate = true)
        {
            var inst = Ensure();
            if (inst._capture != null) inst._audio.PlayOneShot(inst._capture, 0.9f);
            if (vibrate) VibrateShort();
        }

        public static void PlayWin()
        {
            var inst = Ensure();
            if (inst._win != null) inst._audio.PlayOneShot(inst._win, 0.9f);
            VibrateShort();
        }

        public static void VibrateShort()
        {
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }

        public static void SetScale(Transform t, bool selected)
        {
            if (t != null)
                t.localScale = selected ? Vector3.one * 1.08f : Vector3.one;
        }
    }
}