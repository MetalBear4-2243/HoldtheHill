using System.Collections.Generic;
using HoldTheHill.Core;
using TMPro;
using UnityEngine;

namespace HoldTheHill.Features.Hazards
{
    /// <summary>
    /// The stand-in hazard warning: a boxed line of text near the top of the map that names the
    /// hazard, counts down to it and says what to do ("Bird in 3 s / Press B to burrow ..."). Made in
    /// code by <see cref="HazardAnnouncer"/>, in the world (not on the HUD canvas), so it works before
    /// the HUD rail's forecast exists. Runs on scaled time, like the hazards, so a pause holds it.
    /// Switched off by <see cref="HazardAnnouncer.ShowOwnBanner"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public class HazardWarningBanner : MonoBehaviour
    {
        /// <summary>Seconds the banner stays after the hazard has landed.</summary>
        public const float LingerSeconds = 2.5f;

        /// <summary>The same hazard is not announced again by a banner within this many seconds (wasps drop stingers in streams).</summary>
        public const float RepeatSeconds = 8f;

        private static readonly Vector2 Size = new Vector2(9f, 1.1f);
        private const float FontSize = 3.6f;
        private const int SortingOrder = 220;
        private const float RowGap = 1.3f;
        private const float TopViewportY = 0.9f;

        private static readonly List<HazardWarningBanner> s_live = new List<HazardWarningBanner>();
        private static readonly Dictionary<HazardKind, float> s_lastShown = new Dictionary<HazardKind, float>();

        private TextMeshPro _text;
        private HazardNotice _notice;
        private float _untilHit;
        private float _linger;
        private int _secondsShown = -1;

        /// <summary>How many banners are up.</summary>
        public static int LiveCount
        {
            get
            {
                Prune();
                return s_live.Count;
            }
        }

        /// <summary>The words on the newest banner, or null when none is up. For tests.</summary>
        public static string NewestText
        {
            get
            {
                Prune();
                return s_live.Count > 0 ? s_live[s_live.Count - 1]._text.text : null;
            }
        }

        /// <summary>
        /// True when a banner for <paramref name="kind"/> may show at <paramref name="now"/>, given
        /// when one was last shown (<paramref name="lastShown"/>, below 0 for never).
        /// </summary>
        public static bool MayShow(float now, float lastShown)
        {
            return lastShown < 0f || now - lastShown >= RepeatSeconds;
        }

        /// <summary>
        /// The banner's two lines: "<c>Bird in 3 s</c>" (or "<c>Bird!</c>" once it has landed) over the answer.
        /// </summary>
        public static string TextFor(string name, string answer, int wholeSecondsLeft)
        {
            string first = wholeSecondsLeft > 0
                ? string.Format(HazardStrings.WarningFormat, name, wholeSecondsLeft)
                : string.Format(HazardStrings.LandedFormat, name);
            return "<b>" + first + "</b>\n<size=75%>" + answer + "</size>";
        }

        /// <summary>Puts a banner up for <paramref name="notice"/>, unless the same hazard had one a moment ago.</summary>
        public static HazardWarningBanner Show(HazardNotice notice)
        {
            float last = s_lastShown.TryGetValue(notice.Kind, out float shown) ? shown : -1f;
            // A new level starts its clock again; a "last shown" from the future is from the level before.
            if (last > Time.time)
            {
                last = -1f;
            }

            if (!MayShow(Time.time, last))
            {
                return null;
            }

            s_lastShown[notice.Kind] = Time.time;
            Prune();

            Camera camera = Camera.main;
            Vector3 top = camera != null
                ? camera.ViewportToWorldPoint(new Vector3(0.5f, TopViewportY, Mathf.Abs(camera.transform.position.z)))
                : new Vector3(0f, 4f, 0f);
            top.z = 0f;
            top.y -= s_live.Count * RowGap;

            TextMeshPro text = WorldLabel.Make("Hazard Warning: " + notice.Name, top, Size, FontSize, SortingOrder, boxed: true);
            var banner = text.gameObject.AddComponent<HazardWarningBanner>();
            banner._text = text;
            banner._notice = notice;
            banner._untilHit = notice.SecondsUntilHit;
            banner._linger = LingerSeconds;
            banner.Write();
            s_live.Add(banner);
            return banner;
        }

        private void Update()
        {
            if (_untilHit > 0f)
            {
                _untilHit -= Time.deltaTime;
            }
            else
            {
                _linger -= Time.deltaTime;
                if (_linger <= 0f)
                {
                    Destroy(gameObject);
                    return;
                }
            }

            Write();
        }

        // Only when the shown second changes: no string is built per frame.
        private void Write()
        {
            int seconds = _untilHit > 0f ? Mathf.CeilToInt(_untilHit) : 0;
            if (seconds == _secondsShown)
            {
                return;
            }

            _secondsShown = seconds;
            _text.text = TextFor(_notice.Name, _notice.Answer, seconds);
        }

        private void OnDestroy()
        {
            s_live.Remove(this);
        }

        private static void Prune()
        {
            for (int i = s_live.Count - 1; i >= 0; i--)
            {
                if (s_live[i] == null)
                {
                    s_live.RemoveAt(i);
                }
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_live.Clear();
            s_lastShown.Clear();
        }
    }
}
