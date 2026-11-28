using System;

namespace Ceniza.Domain
{
    [Serializable] public sealed class Chance
    {
        public int state;
        public Chance(int seed) => state = seed == 0 ? 1538421 : seed;
        public int Next(int count)
        {
            if (count <= 0) throw new ArgumentOutOfRangeException(nameof(count));
            uint value = unchecked((uint)state);
            value ^= value << 13;
            value ^= value >> 17;
            value ^= value << 5;
            state = unchecked((int)value);
            return (int)(((ulong)value * (uint)count) >> 32);
        }
    }

    [Serializable] public sealed class Creature
    {
        public string id;
        public int sex, xp, attackBoost, defenseBoost, trust;
        public bool shiny, obsessed;
        public Recruitment recruited;

        public Creature Copy() => (Creature)MemberwiseClone();
    }

    public struct Strike
    {
        public int damage;
        public float type;
        public bool fear;
        public Impact impact;
    }

    public static class Rules
    {
        public static readonly int[] RuneValues = { 1, 2, 5 };
        public static readonly int[] EscapeDc = { 5, 7, 9, 11 };
        public static readonly int[] Nodes = { 4, 4, 4, 4 };
        public static readonly float[] EnemyHealth = { .73f, 1.35f, 1.88f, 2.54f };
        public static readonly float[] EnemyForce = { .84f, 1.34f, 1.56f, 1.71f };

        public static int Roll(Chance random) => 1 + random.Next(20);
        public static bool Success(int roll, int bonus, int dc) => roll + bonus >= dc;
        public static bool IsShiny(int draw) => draw < 15;
        public static bool IsEvolved(int draw) => draw < 10;
        public static bool IsObsessed(int draw, bool shiny, Sex sex) => draw < (shiny && sex == Sex.Female ? 33 : 8);
        public static Sex AssignSex(Sex rule, int draw) => rule == Sex.Either ? (draw < 50 ? Sex.Female : Sex.Male) : rule;
        public static int Loot(int draw) => draw < 15 ? 1 : draw < 20 ? 2 : draw == 20 ? 5 : 0;
        public static Impact Outcome(int draw) => draw < 10 ? Impact.Miss : draw < 30 ? Impact.Graze : draw < 90 ? Impact.Hit : Impact.Critical;
        public static float Variance(Impact impact) => impact switch { Impact.Miss => 0, Impact.Graze => .45f, Impact.Critical => 1.45f, _ => 1 };
        public static int RecruitDc(Species species) => (species.stage == 1 ? 8 : species.stage == 2 ? 13 : 17) + (species.atk + species.def) % 3;
        public static int DefeatXp(bool victory) => victory ? 35 : 15;
        public static bool FullReset(int realm) => realm < 2;
        public static bool CanChallenge(int losses) => losses < 3;

        public static Creature Make(Species species, Chance random)
        {
            var sex = AssignSex((Sex)species.sex, random.Next(100));
            bool shiny = IsShiny(random.Next(100));
            return new Creature { id = species.id, sex = (int)sex, shiny = shiny, obsessed = IsObsessed(random.Next(100), shiny, sex) };
        }

        public static bool Award(Creature creature, Catalog catalog, int xp, Chance random)
        {
            creature.xp += xp;
            bool changed = false;
            while (creature.xp >= 100)
            {
                creature.xp -= 100;
                var next = catalog.Find(creature.id).next;
                if (!string.IsNullOrEmpty(next)) creature.id = next;
                else if (random.Next(2) == 0) creature.attackBoost++;
                else creature.defenseBoost++;
                changed = true;
            }
            return changed;
        }

        public static int EnemyHp(Species enemy, int realm, bool boss) => Round(enemy.hp * (boss ? 2.08f : EnemyHealth[realm]));

        public static Strike Resolve(Catalog catalog, Creature attacker, Creature defender, int move, Fear fear,
            bool enemy, bool boss, int realm, Impact impact)
        {
            var source = catalog.Find(attacker.id);
            var target = catalog.Find(defender.id);
            float type = Elements.Effect(move, target);
            bool triggered = enemy && Elements.Triggers(fear, source);
            float power = Expected(source, target, move, attacker.attackBoost, defender.defenseBoost);
            if (enemy) power *= boss ? 1.30f : EnemyForce[realm];
            if (triggered) power *= 1.1f;
            return new Strike
            {
                damage = Round(power * Variance(impact)),
                type = type,
                fear = triggered && type > 0 && impact != Impact.Miss,
                impact = impact
            };
        }

        public static int BestMove(Species source, Species target)
        {
            var moves = source.moves;
            int best = 0;
            for (int i = 1; i < moves.Length; i++)
                if (Expected(source, target, moves[i], 0, 0) > Expected(source, target, moves[best], 0, 0)) best = i;
            return moves[best];
        }

        private static float Expected(Species source, Species target, int move, int boost, int armor)
        {
            float advantage = (source.atk * (float)Math.Pow(1.02, boost) + 22) /
                (target.def * (float)Math.Pow(1.02, armor) + 22);
            float proficiency = move == source.primary || move == source.secondary ? 1.22f : 1;
            return 23f * advantage * proficiency * Elements.Effect(move, target);
        }

        private static int Round(float value) => (int)(value + .5f);
    }
}
