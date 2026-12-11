using System;
using System.Collections.Generic;
using HoldTheHill.Core.Save;
using UnityEngine;

namespace HoldTheHill.Features.Tutorial
{
    /// <summary>Where the lessons a player has seen are kept. The game uses the save file; tests use memory.</summary>
    public interface ILessonStore
    {
        bool HasLesson(string key);
        bool HasCard(string key);
        void AddLesson(string key);
        void AddCard(string key);
    }

    /// <summary>
    /// The one door for "teach this once". Any package calls <see cref="ShowOnce"/> with a key from
    /// <see cref="LessonStrings"/> the first time its thing appears: a line key makes the Queen say
    /// it, a card key shows the name card (which pauses once) and then her line, a coach key shows a
    /// bubble with a pointer. What was shown is kept in the save file (<c>seenLessons</c>,
    /// <c>seenCards</c>), so nothing is taught twice. The HUD pieces that draw all this listen to the
    /// events here; with none listening (a level scene opened alone) nothing pauses.
    /// </summary>
    public static class Lessons
    {
        private static readonly Queue<CardRequest> s_cards = new Queue<CardRequest>();
        private static readonly HashSet<string> s_runFlags = new HashSet<string>();
        private static ILessonStore s_store;
        private static bool s_cardShowing;
        private static CardRequest s_card;

        /// <summary>A name card waiting to be shown, with its picture if the caller had one.</summary>
        public readonly struct CardRequest
        {
            public CardRequest(LessonText text, Sprite art, bool lineAfter)
            {
                Text = text;
                Art = art;
                LineAfter = lineAfter;
            }

            public LessonText Text { get; }
            public Sprite Art { get; }
            public bool LineAfter { get; }
        }

        /// <summary>A coach mark: the lesson and the screen point it marks (null: no pointer).</summary>
        public readonly struct CoachRequest
        {
            public CoachRequest(LessonText text, Vector2? screenPoint, RectTransform target)
            {
                Text = text;
                ScreenPoint = screenPoint;
                Target = target;
            }

            public LessonText Text { get; }
            public Vector2? ScreenPoint { get; }
            public RectTransform Target { get; }
        }

        /// <summary>The Queen should say this line (queen corner, a few seconds, nothing pauses).</summary>
        public static event Action<string> LineRequested;

        /// <summary>A name card opened, or closed (<see cref="CardOpen"/> says which).</summary>
        public static event Action CardChanged;

        /// <summary>A coach mark should show.</summary>
        public static event Action<CoachRequest> CoachRequested;

        /// <summary>A run flag was raised (see <see cref="RaiseFlag"/>).</summary>
        public static event Action<string> FlagRaised;

        /// <summary>Where seen lessons are kept. The save file unless a test put something else here.</summary>
        public static ILessonStore Store
        {
            get => s_store ??= new SaveLessonStore();
            set => s_store = value;
        }

        /// <summary>True while a name card is on screen. The run is held meanwhile.</summary>
        public static bool CardOpen => s_cardShowing;

        /// <summary>The card on screen. Only meaningful while <see cref="CardOpen"/>.</summary>
        public static CardRequest CurrentCard => s_card;

        /// <summary>
        /// What has happened in the run being played, by name ("enemy:Enemy_Wasp", "hazard:Hazard_BirdShadow",
        /// "held:RoyalGift", "siege", ...). Boot Camp's lesson triggers read it. Cleared by <see cref="BeginRun"/>.
        /// </summary>
        public static HashSet<string> RunFlags => s_runFlags;

        /// <summary>True when the player has already been taught <paramref name="key"/>.</summary>
        public static bool IsSeen(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return false;
            }

            bool card = LessonStrings.TryGet(key, out LessonText text) && text.Kind == LessonKind.Card;
            return card ? Store.HasCard(key) && Store.HasLesson(key) : Store.HasLesson(key);
        }

        /// <summary>Remembers <paramref name="key"/> as taught, without showing anything.</summary>
        public static void MarkSeen(string key)
        {
            if (!string.IsNullOrEmpty(key))
            {
                Store.AddLesson(key);
            }
        }

        /// <summary>
        /// Teaches <paramref name="key"/> if the player has not seen it: the Queen's line, or for a card
        /// key the name card and then her line. Does nothing for a key already seen or not in
        /// <see cref="LessonStrings"/>. True when something was shown.
        /// </summary>
        /// <param name="art">The picture for a name card (the enemy's sprite, the hazard's, the power-up's icon); may be null.</param>
        /// <param name="args">Values for a line with a format slot.</param>
        public static bool ShowOnce(string key, Sprite art = null, params object[] args)
        {
            return ShowOnce(key, art, null, args);
        }

        // As above; a card's "what it does" is replaced by <paramref name="what"/> when it is given.
        private static bool ShowOnce(string key, Sprite art, string what, object[] args)
        {
            if (!LessonStrings.TryGet(key, out LessonText text))
            {
                return false;
            }

            if (!string.IsNullOrEmpty(what))
            {
                text = text.WithWhat(what);
            }

            if (text.Kind == LessonKind.Coach)
            {
                return Coach(key);
            }

            // A Boot Camp level that teaches this itself (with a pointer and maybe a gate) says the line.
            TutorialRunner runner = TutorialRunner.Current;
            bool lineElsewhere = runner != null && runner.Teaches(key);
            bool lineNew = !Store.HasLesson(key) && !lineElsewhere;

            if (text.Kind == LessonKind.Card)
            {
                if (Store.HasCard(key))
                {
                    return false;
                }

                Store.AddCard(key);
                if (lineNew)
                {
                    Store.AddLesson(key);
                }

                if (text.Quiet)
                {
                    return false;
                }

                // Nothing on screen to draw (or close) a card: don't hold a run nobody can let go.
                if (CardChanged == null)
                {
                    if (lineNew)
                    {
                        LineRequested?.Invoke(text.Line);
                    }

                    return lineNew;
                }

                s_cards.Enqueue(new CardRequest(text, art, lineNew));
                ShowNextCard();
                return true;
            }

            if (!lineNew)
            {
                return false;
            }

            Store.AddLesson(key);
            LineRequested?.Invoke(args != null && args.Length > 0 ? string.Format(text.Line, args) : text.Line);
            return true;
        }

        /// <summary>Teaches the card for an enemy or hazard prefab name, or a PowerUpKind name, if it has one.</summary>
        public static bool ShowOnceFor(string prefabOrKindName, Sprite art = null)
        {
            string key = LessonStrings.KeyFor(prefabOrKindName);
            return key != null && ShowOnce(key, art);
        }

        /// <summary>
        /// As <see cref="ShowOnceFor(string, Sprite)"/>, with the card's "what it does" given by the caller: a power-up's
        /// card reads <c>PowerUpStrings.Description</c> with the level's own numbers, so it can't disagree with the slot.
        /// </summary>
        public static bool ShowOnceFor(string prefabOrKindName, Sprite art, string what)
        {
            string key = LessonStrings.KeyFor(prefabOrKindName);
            return key != null && ShowOnce(key, art, what, null);
        }

        /// <summary>Makes the Queen say <paramref name="line"/> now, seen before or not. For a seen Boot Camp lesson.</summary>
        public static void Say(string line)
        {
            if (!string.IsNullOrEmpty(line))
            {
                LineRequested?.Invoke(line);
            }
        }

        /// <summary>
        /// Shows the coach mark <paramref name="key"/> once, pointing at a screen point or a UI object
        /// (both optional). True when it was shown.
        /// </summary>
        public static bool Coach(string key, Vector2? screenPoint = null, RectTransform target = null)
        {
            if (!LessonStrings.TryGet(key, out LessonText text) || Store.HasLesson(key))
            {
                return false;
            }

            Store.AddLesson(key);
            CoachRequested?.Invoke(new CoachRequest(text, screenPoint, target));
            return true;
        }

        /// <summary>Closes the name card on screen; the next one waiting (if any) opens.</summary>
        public static void CloseCard()
        {
            if (!s_cardShowing)
            {
                return;
            }

            CardRequest closed = s_card;
            s_cardShowing = false;
            if (s_cards.Count > 0)
            {
                ShowNextCard();
            }
            else
            {
                CardChanged?.Invoke();
            }

            if (closed.LineAfter)
            {
                LineRequested?.Invoke(closed.Text.Line);
            }
        }

        /// <summary>
        /// Notes that something happened in this run, for Boot Camp's triggers and anyone listening:
        /// "siege" when a siege starts, "charged" when Charge is pressed, "boss:&lt;phase&gt;" from a boss.
        /// </summary>
        public static void RaiseFlag(string flag)
        {
            if (!string.IsNullOrEmpty(flag) && s_runFlags.Add(flag))
            {
                FlagRaised?.Invoke(flag);
            }
        }

        /// <summary>A new run starts: its flags are cleared and any card left open is dropped.</summary>
        public static void BeginRun()
        {
            s_runFlags.Clear();
            DropCards();
        }

        /// <summary>
        /// The run went away (Pause > Home, a restart, the level unloading): the card on screen and
        /// the ones waiting are dropped, so none is left over the nest or opens in the next run.
        /// (A card is noted as seen when it is asked for, so a dropped one does not come back.)
        /// </summary>
        public static void DropCards()
        {
            s_cards.Clear();
            if (s_cardShowing)
            {
                s_cardShowing = false;
                CardChanged?.Invoke();
            }
        }

        private static void ShowNextCard()
        {
            if (s_cardShowing || s_cards.Count == 0)
            {
                return;
            }

            s_card = s_cards.Dequeue();
            s_cardShowing = true;
            CardChanged?.Invoke();
        }

        // Statics outlive a level and a PlayMode test run; start each Play clean.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_cards.Clear();
            s_runFlags.Clear();
            s_store = null;
            s_cardShowing = false;
            s_card = default;
            LineRequested = null;
            CardChanged = null;
            CoachRequested = null;
            FlagRaised = null;
        }

        private sealed class SaveLessonStore : ILessonStore
        {
            public bool HasLesson(string key) => SaveStore.Data.seenLessons.Contains(key);

            public bool HasCard(string key) => SaveStore.Data.seenCards.Contains(key);

            public void AddLesson(string key)
            {
                if (!SaveStore.Data.seenLessons.Contains(key))
                {
                    SaveStore.Data.seenLessons.Add(key);
                    SaveStore.Save();
                }
            }

            public void AddCard(string key)
            {
                if (!SaveStore.Data.seenCards.Contains(key))
                {
                    SaveStore.Data.seenCards.Add(key);
                    SaveStore.Save();
                }
            }
        }
    }
}
