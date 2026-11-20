using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Nilly.GameUiKit.Tests
{
    public class UiFeedbackTests
    {
        private readonly List<UiCue> _heard = new List<UiCue>();
        private Action<UiCue> _listener;

        [SetUp]
        public void Listen()
        {
            _heard.Clear();
            _listener = _heard.Add;
            UiFeedback.Cue += _listener;
        }

        [TearDown]
        public void StopListening() => UiFeedback.Cue -= _listener;

        [Test]
        public void Raise_TellsListenersWhichCue()
        {
            UiFeedback.Raise(UiCue.Press);
            UiFeedback.Raise(UiCue.Back);

            CollectionAssert.AreEqual(new[] { UiCue.Press, UiCue.Back }, _heard);
        }

        [Test]
        public void Raise_WhileMuted_TellsNobody()
        {
            using (UiFeedback.Mute())
            {
                UiFeedback.Raise(UiCue.Focus);
            }

            CollectionAssert.IsEmpty(_heard);
        }

        [Test]
        public void Raise_AfterTheMuteEnds_IsHeardAgain()
        {
            using (UiFeedback.Mute())
            {
                UiFeedback.Raise(UiCue.Focus);
            }

            UiFeedback.Raise(UiCue.Change);

            CollectionAssert.AreEqual(new[] { UiCue.Change }, _heard);
        }

        [Test]
        public void NestedMutes_StayMutedUntilTheOuterOneEnds()
        {
            using (UiFeedback.Mute())
            {
                using (UiFeedback.Mute())
                {
                }

                UiFeedback.Raise(UiCue.Open);
            }

            CollectionAssert.IsEmpty(_heard);
        }
    }
}
