using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>The HUD's queen corner: every kingdom has a queen to show, and her clips play and fall back to idle.</summary>
    public class QueenPortraitTests
    {
        private const string RosterPath = "Assets/_Game/Features/Kingdoms/Data/KingdomRoster.asset";

        [Test]
        public void EveryKingdom_HasAQueenWithIdleTalkAndHurt_At96Px()
        {
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(RosterPath);
            Assert.IsNotNull(roster, "No roster; run Build Kingdom Select.");
            Assert.AreEqual(3, roster.Kingdoms.Count, "the Beta has three playable kingdoms (owner, 2026-12-09; it was 5, and 19)");
            foreach (KingdomData kingdom in roster.Kingdoms)
            {
                foreach (QueenClip clip in new[] { kingdom.QueenIdle, kingdom.QueenTalk, kingdom.QueenHurt })
                {
                    Assert.IsTrue(clip != null && clip.HasFrames, $"{kingdom.Id} is missing a queen clip; run Build Queen Portraits.");
                    for (int i = 0; i < clip.Count; i++)
                    {
                        Sprite frame = clip.Frame(i);
                        Assert.IsNotNull(frame, $"{kingdom.Id} queen frame {i} is missing.");
                        Assert.AreEqual(new Vector2(96f, 96f), frame.rect.size, $"{kingdom.Id} queen frame {i}.");
                        Assert.Greater(clip.Seconds(i), 0f);
                    }
                }
            }
        }

        [Test]
        public void Animator_LoopsIdle_PlaysTalkTwice_ThenIdlesAgain()
        {
            Sprite[] idleFrames = Frames(2);
            Sprite[] talkFrames = Frames(3);
            var idle = new QueenClip(idleFrames, new[] { 0.1f, 0.1f });
            var talk = new QueenClip(talkFrames, new[] { 0.1f, 0.1f, 0.1f });
            var animator = new QueenAnimator();

            animator.SetIdle(idle);
            Assert.AreEqual(idleFrames[0], animator.Current);
            animator.Tick(0.25f);
            Assert.AreEqual(idleFrames[0], animator.Current, "Idle wraps round.");

            animator.Play(talk, 2);
            Assert.IsTrue(animator.Busy);
            Assert.AreEqual(talkFrames[0], animator.Current);
            for (int i = 0; i < 5; i++)
            {
                animator.Tick(0.1f);
            }

            Assert.AreEqual(talkFrames[2], animator.Current, "Second play, last frame.");
            animator.Tick(0.1f);
            Assert.IsFalse(animator.Busy);
            Assert.AreEqual(idleFrames[0], animator.Current, "Back to idle after two plays.");

            foreach (Sprite sprite in idleFrames)
            {
                Object.DestroyImmediate(sprite);
            }

            foreach (Sprite sprite in talkFrames)
            {
                Object.DestroyImmediate(sprite);
            }
        }

        [Test]
        public void Animator_IgnoresAnEmptyClip_AndALongStepDoesNotSpin()
        {
            Sprite[] idleFrames = Frames(2);
            var idle = new QueenClip(idleFrames, new[] { 0.1f, 0.1f });
            var animator = new QueenAnimator();
            animator.SetIdle(idle);

            animator.Play(new QueenClip(new Sprite[0], null), 3);
            Assert.IsFalse(animator.Busy);

            animator.Tick(1000f);
            Assert.IsNotNull(animator.Current);

            foreach (Sprite sprite in idleFrames)
            {
                Object.DestroyImmediate(sprite);
            }
        }

        private static Sprite[] Frames(int count)
        {
            var frames = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                frames[i] = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
            }

            return frames;
        }
    }
}
