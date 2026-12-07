using System;
using UnityEngine;

namespace ForestGuardians
{
    public enum GuardianType { EnergyFlower, PoisonMushroom, WindOwl, SoulStone, Vine, ThunderFlower }
    public enum EnemyType { Miner, Chainsaw, Shield, Laser, DrillBoss, Drone }
    public enum MatchState { MainMenu, Loading, LevelSelect, Playing, Paused, Settings, Reward, Victory, Defeat }

    [Serializable]
    public sealed class GuardianUnit
    {
        public GuardianType type;
        public int row;
        public int column;
        public float hp;
        public float maxHp;
        public float cooldown;
        public float animationTime;
        public float flashTime;
        public float hitTime;
        public Rect rect;
    }

    [Serializable]
    public sealed class EnemyUnit
    {
        public EnemyType type;
        public int row;
        public float x;
        public float hp;
        public float maxHp;
        public float speed;
        public float damage;
        public float attackTimer;
        public float skillTimer;
        public float burrowTimer;
        public float animationTime;
        public float hitFlash;
        public float actionTime;
        public bool burrowed;
        public bool moving;
        public bool blocked;
        public bool warningPlayed;
        public Rect rect;
    }

    [Serializable]
    public sealed class ProjectileUnit
    {
        public GuardianType sourceType;
        public int row;
        public float x;
        public float y;
        public float speed;
        public float damage;
        public float poisonDamage;
        public EnemyUnit target;
        public Color color;
    }

    [Serializable]
    public sealed class EnergyOrb
    {
        public Vector2 start;
        public Vector2 position;
        public Vector2 end;
        public float progress;
        public int amount;
    }

    [Serializable]
    public sealed class SpawnOrder
    {
        public float time;
        public int row;
        public EnemyType type;

        public SpawnOrder(float time, int row, EnemyType type)
        {
            this.time = time;
            this.row = row;
            this.type = type;
        }
    }

    [Serializable]
    public sealed class LaserBeam
    {
        public EnemyUnit source;
        public GuardianUnit target;
        public Vector2 origin;
        public float targetX;
        public float age;
        public float travelTime;
        public bool hit;
        public const float Speed = 320f;
        public const float Afterglow = .3f;
    }

    [Serializable]
    public sealed class ImpactEffect
    {
        public Vector2 position;
        public float age;
        public float duration;
        public float radius;
        public Color color;
    }
}
