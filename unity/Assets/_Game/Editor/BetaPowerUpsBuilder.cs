using HoldTheHill.Features.PowerUps;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// Beta power-ups: brings <c>PowerUpSettings.asset</c> up to the six power-ups (Swarm Frenzy,
    /// Royal Gift, Royal Jelly, Sticky Flood, Acid Rain, Hard Shell): the drop chance of the balance
    /// pass, one weight per kind, and one look entry per kind with a tinted stand-in sprite until
    /// the art package wires the real ones (art names: <see cref="PowerUpStrings.IconKey"/>,
    /// <see cref="PowerUpStrings.PickupKey"/>, <see cref="PowerUpStrings.FxKey"/>).
    /// </summary>
    /// <remarks>
    /// Safe to run again: a look entry that exists keeps its sprites and tint, weights of the right
    /// length are kept, and the drop chance is only moved off the old Alpha default. Touches no scene.
    /// Runs after the Alpha power-ups builder, which makes the asset and the drop prefab.
    /// </remarks>
    internal static class BetaPowerUpsBuilder
    {
        private const string SettingsPath = "Assets/_Game/Features/PowerUps/Data/PowerUpSettings.asset";

        private const float AlphaDropChance = 0.08f;
        private const float BetaDropChance = 0.06f;

        // One weight per kind, in enum order (DESIGN 7.3).
        private static readonly float[] Weights = { 1f, 1f, 1f, 1f, 0.8f, 0.8f };

        // Stand-ins: two shapes and six tints. The drop's tag and the slot carry the name, so the
        // kinds are never told apart by colour alone.
        private static readonly (PowerUpKind kind, bool circle, Color tint)[] StandIns =
        {
            (PowerUpKind.SwarmFrenzy, true, new Color(1f, 0.75f, 0.2f)),
            (PowerUpKind.RoyalGift, false, new Color(0.75f, 0.45f, 1f)),
            (PowerUpKind.RoyalJelly, true, new Color(1f, 0.55f, 0.75f)),
            (PowerUpKind.StickyFlood, false, new Color(0.95f, 0.65f, 0.15f)),
            (PowerUpKind.AcidRain, true, new Color(0.55f, 0.9f, 0.3f)),
            (PowerUpKind.HardShell, false, new Color(0.7f, 0.72f, 0.75f)),
        };

        [MenuItem("Tools/Hold the Hill/Beta/Build Power-ups (six kinds, weights, looks)")]
        private static void Build()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PowerUpSettings>(SettingsPath);
            if (settings == null)
            {
                Debug.LogError($"{SettingsPath} does not exist; run the Alpha power-ups builder first.");
                return;
            }

            Sprite circle = AlphaCoreLoopBuilder.EnsureSprite("Circle", circle: true);
            Sprite square = AlphaCoreLoopBuilder.EnsureSprite("Square", circle: false);
            // EnsureSprite may import: load the asset again so the edits land on the live object.
            settings = AssetDatabase.LoadAssetAtPath<PowerUpSettings>(SettingsPath);

            if (Mathf.Approximately(settings.DropChance, AlphaDropChance))
            {
                settings.DropChance = BetaDropChance;
            }

            if (settings.Weights == null || settings.Weights.Length != Weights.Length)
            {
                settings.Weights = (float[])Weights.Clone();
            }

            for (int i = 0; i < StandIns.Length; i++)
            {
                if (settings.LookFor(StandIns[i].kind) != null)
                {
                    continue;
                }

                Sprite sprite = StandIns[i].circle ? circle : square;
                settings.Looks.Add(new PowerUpSettings.Look
                {
                    Kind = StandIns[i].kind,
                    HudIcon = sprite,
                    PickupSprite = sprite,
                    FxSprite = sprite,
                    Tint = StandIns[i].tint,
                });
            }

            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            ReportAfterReload();
        }

        /// <summary>Entry point for a batch run: <c>-executeMethod HoldTheHill.EditorTools.BetaPowerUpsBuilder.BuildFromCommandLine</c>.</summary>
        public static void BuildFromCommandLine()
        {
            Build();
        }

        // Reads the saved asset back and says what it holds, so a batch log shows the truth.
        private static void ReportAfterReload()
        {
            AssetDatabase.ImportAsset(SettingsPath, ImportAssetOptions.ForceSynchronousImport);
            var settings = AssetDatabase.LoadAssetAtPath<PowerUpSettings>(SettingsPath);
            if (settings == null)
            {
                Debug.LogError("PowerUpSettings: MISSING after save.");
                return;
            }

            var text = new System.Text.StringBuilder();
            text.Append($"Beta power-ups built. PowerUpSettings: drop {settings.DropChance:P0}, lifetime {settings.DropLifetime}s, "
                        + $"frenzy x{settings.FrenzyFireRateFactor} {settings.FrenzyDuration}s, jelly +{settings.JellyHeal}, "
                        + $"flood x{settings.FloodSlow} {settings.FloodDuration}s, rain {settings.RainDamage}, shell {settings.ShellDuration}s");
            for (int i = 0; i < PowerUpRule.KindCount; i++)
            {
                var kind = (PowerUpKind)i;
                PowerUpSettings.Look look = settings.LookFor(kind);
                float weight = i < settings.Weights.Length ? settings.Weights[i] : 1f;
                text.Append($"\n  {PowerUpStrings.Name(kind)}: weight {weight}, icon {(look != null && look.HudIcon != null ? look.HudIcon.name : "MISSING")} "
                            + $"(art {PowerUpStrings.IconKey(kind)}, {PowerUpStrings.PickupKey(kind)}, {PowerUpStrings.FxKey(kind) ?? "no fx"})");
            }

            Debug.Log(text.ToString());
        }
    }
}
