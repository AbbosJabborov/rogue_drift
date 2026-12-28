using System.Collections.Generic;
using UnityEngine;

namespace SmashyDawn
{
    [System.Serializable]
    public class ChunkEntry
    {
        public GameObject prefab;
        [Min(0f)] public float weight = 1f;
    }

    // Every prefab and shared asset the game spawns at runtime. Edit the prefabs freely; this just points at them.
    [CreateAssetMenu(menuName = "Smashy Dawn/Game Content")]
    public class GameContent : ScriptableObject
    {
        [Header("Cars")]
        public List<PlayerCar> cars = new();   // garage line-up, first is the starter
        public EnemyCar chaser;
        public EnemyCar van;
        public EnemyCar interceptor;

        [Header("Pickups and weapons")]
        public Scrap scrap;
        public Mine mine;
        public OilSlick oilSlick;

        [Header("Effects")]
        public ParticleSystem sparks;
        public ParticleSystem debris;
        public ParticleSystem flash;
        public ParticleSystem smoke;
        public GameObject ring;
        public Material wreckMaterial;

        [Header("Map")]
        public GameObject startChunk;
        public List<ChunkEntry> chunks = new();

        public EnemyCar Enemy(CarKind k) => k switch
        {
            CarKind.Van => van,
            CarKind.Interceptor => interceptor,
            _ => chaser,
        };
    }
}
