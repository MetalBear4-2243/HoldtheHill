using System.Collections.Generic;
using HoldTheHill.Core.Save;

namespace HoldTheHill.Features.SkillTree
{
    /// <summary>
    /// The buy and refund rules, pure over <see cref="SaveData"/>. They do not touch the stat book:
    /// callers run <see cref="SkillTreeStats.Refresh()"/> (and save) afterwards.
    /// </summary>
    public static class SkillTreeRule
    {
        public static bool IsOwned(SaveData data, SkillNodeData node)
        {
            return data != null && node != null && data.ownedNodes != null && data.ownedNodes.Contains(node.Id);
        }

        /// <summary>Not owned, enough amber, and (no requirements, or at least one requirement owned).</summary>
        public static bool CanBuy(SaveData data, SkillNodeData node)
        {
            if (data == null || node == null || string.IsNullOrEmpty(node.Id) || IsOwned(data, node) || data.amber < node.Cost)
            {
                return false;
            }

            if (node.Requires == null || node.Requires.Count == 0)
            {
                return true;
            }

            foreach (SkillNodeData requirement in node.Requires)
            {
                if (IsOwned(data, requirement))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool Buy(SaveData data, SkillNodeData node)
        {
            if (!CanBuy(data, node))
            {
                return false;
            }

            data.ownedNodes ??= new List<string>();
            data.amber -= node.Cost;
            data.ownedNodes.Add(node.Id);
            return true;
        }

        /// <summary>Owned, and no other owned node depends on it as its only owned requirement.</summary>
        public static bool CanRefund(SaveData data, SkillTreeCatalogue catalogue, SkillNodeData node)
        {
            if (!IsOwned(data, node) || catalogue == null)
            {
                return false;
            }

            return RefundBlocker(data, catalogue, node) == null;
        }

        /// <summary>
        /// An owned node that needs <paramref name="node"/> as its only owned requirement (so blocks its
        /// refund), or null when nothing does.
        /// </summary>
        public static SkillNodeData RefundBlocker(SaveData data, SkillTreeCatalogue catalogue, SkillNodeData node)
        {
            if (data == null || data.ownedNodes == null || catalogue == null || node == null)
            {
                return null;
            }

            foreach (string id in data.ownedNodes)
            {
                SkillNodeData other = catalogue.FindNode(id);
                if (other == null || other == node || other.Requires == null || !other.Requires.Contains(node))
                {
                    continue;
                }

                bool anotherOwned = false;
                foreach (SkillNodeData requirement in other.Requires)
                {
                    if (requirement != node && IsOwned(data, requirement))
                    {
                        anotherOwned = true;
                        break;
                    }
                }

                if (!anotherOwned)
                {
                    return other;
                }
            }

            return null;
        }

        /// <summary>Gives the node's amber back and removes it. False when refused.</summary>
        public static bool Refund(SaveData data, SkillTreeCatalogue catalogue, SkillNodeData node)
        {
            if (!CanRefund(data, catalogue, node))
            {
                return false;
            }

            data.ownedNodes.Remove(node.Id);
            data.amber += node.Cost;
            return true;
        }

        /// <summary>
        /// Refunds every owned node and returns the amber given back (unknown ids refund nothing; an id
        /// listed twice refunds once).
        /// </summary>
        public static int RefundAll(SaveData data, SkillTreeCatalogue catalogue)
        {
            if (data == null || data.ownedNodes == null)
            {
                return 0;
            }

            int total = 0;
            var seen = new HashSet<string>();
            foreach (string id in data.ownedNodes)
            {
                if (!seen.Add(id ?? ""))
                {
                    continue;
                }

                SkillNodeData node = catalogue != null ? catalogue.FindNode(id) : null;
                if (node != null)
                {
                    total += node.Cost;
                }
            }

            data.ownedNodes.Clear();
            data.amber += total;
            return total;
        }

        /// <summary>
        /// Owned trunk nodes plus the owned nodes of the chosen kingdom's crown, each once. Unknown ids
        /// are skipped.
        /// </summary>
        public static IEnumerable<SkillNodeData> ActiveNodes(SaveData data, SkillTreeCatalogue catalogue, string kingdomId)
        {
            if (data == null || data.ownedNodes == null || catalogue == null)
            {
                yield break;
            }

            SkillTreeData crown = catalogue.CrownFor(kingdomId);
            var seen = new HashSet<string>();
            foreach (string id in data.ownedNodes)
            {
                SkillNodeData node = catalogue.FindNode(id);
                if (node == null || !seen.Add(id))
                {
                    continue;
                }

                if (Contains(catalogue.Trunk, node) || Contains(crown, node))
                {
                    yield return node;
                }
            }
        }

        /// <summary>The perks of <see cref="ActiveNodes"/>; a node owned twice gives its perk once.</summary>
        public static IEnumerable<RunPerk> ActivePerks(SaveData data, SkillTreeCatalogue catalogue, string kingdomId)
        {
            foreach (SkillNodeData node in ActiveNodes(data, catalogue, kingdomId))
            {
                if (node.Perk != RunPerk.None)
                {
                    yield return node.Perk;
                }
            }
        }

        private static bool Contains(SkillTreeData tree, SkillNodeData node)
        {
            return tree != null && tree.Nodes != null && tree.Nodes.Contains(node);
        }
    }
}
