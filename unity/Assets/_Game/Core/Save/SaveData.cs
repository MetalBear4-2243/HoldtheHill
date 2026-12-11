using System;
using System.Collections.Generic;

namespace HoldTheHill.Core.Save
{
    /// <summary>
    /// Progress the game keeps between sessions, as written to the save file by
    /// <see cref="SaveFile"/>. Plain fields so <c>JsonUtility</c> can read and write it. Volume
    /// settings are not here: AudioManager keeps them.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        /// <summary>
        /// The layout this data follows; <see cref="SaveMigrations"/> upgrades older ones. Left at 0
        /// here so a file with no version field reads as 0; <see cref="CreateNew"/> sets the current one.
        /// </summary>
        public int version;

        /// <summary>One entry per level the player has finished at least once.</summary>
        public List<LevelRecord> levels = new List<LevelRecord>();

        // ---- Ant kingdoms (version 2) ----

        /// <summary>The kingdom the player leads, by id (e.g. "fire"); empty until one is chosen.</summary>
        public string chosenKingdom = "";

        /// <summary>Kingdom ids the player may pick, in the order they were opened. Never shrinks.</summary>
        public List<string> unlockedKingdoms = new List<string>();

        /// <summary>Opened kingdoms the kingdom page has not shown yet, so it can tag them "New".</summary>
        public List<string> newKingdoms = new List<string>();

        /// <summary>
        /// The order the locked kingdoms open in: shuffled once, when the starters open, and kept so a
        /// save always opens the same kingdom next.
        /// </summary>
        public List<string> kingdomOrder = new List<string>();

        /// <summary>The seed that shuffle used; 0 until it ran.</summary>
        public int kingdomSeed;

        /// <summary>How many times the colony has grown since the tutorial; each step opens a kingdom.</summary>
        public int colonyGrowth;

        // ---- Skill tree (version 3) ----

        /// <summary>Amber the player has earned and not spent.</summary>
        public int amber;

        /// <summary>Ids of the skill tree nodes the player has bought.</summary>
        public List<string> ownedNodes = new List<string>();

        // ---- Campaign and tutorial (version 4) ----

        /// <summary>
        /// The world map campaign, as the JSON of the WorldMap feature's CampaignState; empty when no
        /// campaign has started. Kept as text so Core need not know hexes, and the campaign can change
        /// shape without a change here. Before version 4 it was its own file, campaign.json.
        /// </summary>
        public string campaignJson = "";

        /// <summary>
        /// True once an old campaign.json has been looked for (and copied in if found), so it is
        /// only imported once and a campaign started over is not brought back.
        /// </summary>
        public bool campaignImported;

        /// <summary>Ids of the tutorial name cards (Boot Camp) the player has already been shown.</summary>
        public List<string> seenCards = new List<string>();

        // ---- Curriculum (version 5) ----

        /// <summary>
        /// Ids of the lessons the player has been taught (Boot Camp steps, the Queen's one-off lines,
        /// coach marks). A lesson in this list never holds the game again: it shows for a few seconds
        /// and moves on. The ids are the keys of the Tutorial feature's LessonStrings.
        /// </summary>
        public List<string> seenLessons = new List<string>();

        /// <summary>Fresh data for a new player, at the current layout version.</summary>
        public static SaveData CreateNew() => new SaveData { version = SaveMigrations.CurrentVersion };

        /// <summary>The record for a level, or null if it has none yet.</summary>
        public LevelRecord FindLevel(string levelId)
        {
            if (levels == null)
            {
                return null;
            }

            foreach (LevelRecord record in levels)
            {
                if (record != null && record.id == levelId)
                {
                    return record;
                }
            }

            return null;
        }

        /// <summary>
        /// Marks a level as won and keeps the best share of hill health left (0..1).
        /// Returns true when anything changed, so the caller knows to save.
        /// </summary>
        public bool RecordWin(string levelId, float hillHealthLeft)
        {
            if (string.IsNullOrEmpty(levelId))
            {
                return false;
            }

            float clamped = Math.Max(0f, Math.Min(1f, hillHealthLeft));
            levels ??= new List<LevelRecord>();
            LevelRecord record = FindLevel(levelId);
            if (record == null)
            {
                levels.Add(new LevelRecord { id = levelId, completed = true, bestHillHealth = clamped });
                return true;
            }

            bool changed = !record.completed || clamped > record.bestHillHealth;
            record.completed = true;
            record.bestHillHealth = Math.Max(record.bestHillHealth, clamped);
            return changed;
        }
    }

    /// <summary>How the player has done on one level.</summary>
    [Serializable]
    public class LevelRecord
    {
        /// <summary>The level's id from the LevelCatalogue, e.g. L00_TutorialHill.</summary>
        public string id;

        /// <summary>Won at least once.</summary>
        public bool completed;

        /// <summary>The most hill health ever left at a win, 0..1.</summary>
        public float bestHillHealth;
    }
}
