using System;

[System.Serializable]
public class PlayerStatsData
{
    public float totalDamageDealt = 0;
    public float effectDamageDealt = 0;
    public float damageTaken = 0;
    public float damageAbsorbed = 0;
    public float distanceTravelled = 0;
    public float healingDone = 0;
    public float enemiesKilled = 0;
    public float damage_from_ExplosionAura = 0;
    public float damage_from_Fire = 0;
    public float damage_from_Poison = 0;
    public float damage_from_Lightning = 0;
    public float damage_to_EnemyBoss = 0;
    public float player_lvl = 1;

    // Можно добавить другие параметры

    public void Add(PlayerStatsData other)
    {
        totalDamageDealt += other.totalDamageDealt;
        effectDamageDealt += other.effectDamageDealt;
        damageTaken += other.damageTaken;
        damageAbsorbed += other.damageAbsorbed;
        distanceTravelled += other.distanceTravelled;
        healingDone += other.healingDone;
        enemiesKilled += other.enemiesKilled;
        damage_from_ExplosionAura += other.damage_from_ExplosionAura;
        damage_from_Fire += other.damage_from_Fire;
        damage_from_Poison += other.damage_from_Poison;
        damage_from_Lightning += other.damage_from_Lightning;
        damage_to_EnemyBoss += other.damage_to_EnemyBoss;
        player_lvl = MathF.Max(player_lvl, other.player_lvl);
    }
}
