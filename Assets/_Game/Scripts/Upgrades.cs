using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SmashyDawn
{
    public class UpgradeDef
    {
        public string id, title, desc;
        public int max;
        public Action<PlayerCar> apply;
        public Func<PlayerCar, bool> offerIf;
    }

    // Level-up cards. Passive weapons (oil, horn, mines), stats, and Wrecker, as in the design doc.
    public static class Upgrades
    {
        public static readonly UpgradeDef[] All =
        {
            new() { id = "oil", title = "Oil Slick", max = 5, desc = "Drop oil behind you. Enemies spin out in it.",
                apply = p => { } },
            new() { id = "horn", title = "Horn Blast", max = 5, desc = "Every few seconds, blast nearby cars away from you.",
                apply = p => { } },
            new() { id = "mines", title = "Road Mines", max = 5, desc = "Drop mines that blow up enemies driving over them.",
                apply = p => { } },
            new() { id = "nitro", title = "Nitro", max = 5, desc = "+8% top speed.",
                apply = p => p.body.maxSpeed *= 1.08f },
            new() { id = "tires", title = "Grippy Tires", max = 5, desc = "Sharper turns, less slide.",
                apply = p => { p.body.grip += 0.8f; p.body.turnRate += 18f; } },
            new() { id = "armor", title = "Armor Plating", max = 5, desc = "+25 max HP.",
                apply = p => { p.maxHp += 25f; p.Heal(25f); } },
            new() { id = "ram", title = "Ram Plate", max = 3, desc = "Your rams deal +1 damage.",
                apply = p => p.ramDamage += 1 },
            new() { id = "magnet", title = "Magnet", max = 5, desc = "+35% scrap pickup radius.",
                apply = p => p.magnetRadius *= 1.35f },
            new() { id = "repair", title = "Repair Kit", max = 99, desc = "Repair 40 HP.",
                apply = p => p.Heal(40f), offerIf = p => p.hp < p.maxHp - 5f },
            new() { id = "wrecker", title = "Wrecker", max = 3, desc = "Wrecks burn 8s longer and hotter.",
                apply = p => { p.wreckLifeBonus += 8f; p.wreckBurnBonus += 1f; } },
        };

        public static List<UpgradeDef> Roll(PlayerCar p, int n)
        {
            var pool = All.Where(u => p.Level(u.id) < u.max && (u.offerIf == null || u.offerIf(p))).ToList();
            var pick = new List<UpgradeDef>();
            while (pick.Count < n && pool.Count > 0)
            {
                int i = UnityEngine.Random.Range(0, pool.Count);
                pick.Add(pool[i]);
                pool.RemoveAt(i);
            }
            return pick;
        }

        public static void Apply(PlayerCar p, UpgradeDef u)
        {
            p.upgrades[u.id] = p.Level(u.id) + 1;
            u.apply(p);
        }

        public static string LevelLabel(PlayerCar p, UpgradeDef u)
        {
            int next = p.Level(u.id) + 1;
            return u.max >= 99 ? "" : next == 1 ? "NEW" : "LV " + next;
        }
    }
}
