using System;
using UnityEngine;

namespace ForestGuardians
{
    public enum GuardianType { EnergyFlower, PoisonMushroom, SoulStone, WindOwl }
    public enum EnemyType { Miner, Chainsaw, Shield, Laser, DrillBoss, Drone }
    public enum MatchState { MainMenu, LevelSelect, Playing, Paused, Victory, Defeat }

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
        public bool burrowed;
        public Rect rect;
    }

    [Serializable]
    public sealed class ProjectileUnit
    {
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
}
