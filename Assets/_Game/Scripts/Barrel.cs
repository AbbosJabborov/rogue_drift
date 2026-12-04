using System.Collections.Generic;
using UnityEngine;

namespace SmashyDawn
{
    // Explosive barrel: any car touching it sets it off. The blast hurts enemies and the player and chains.
    public class Barrel : Breakable
    {
        public float radius = 8.5f;
        public int enemyDamage = 3;
        public float force = 26f;
        bool exploding;

        void OnEnable() => exploding = false;

        public override void Smash(CarBody by)
        {
            if (exploding || !gameObject.activeInHierarchy) return;
            exploding = true;
            gameObject.SetActive(false);
            Blast.Do(transform.position, radius, enemyDamage, true, force);
        }
    }
}
