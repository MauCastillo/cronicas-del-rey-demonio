using System;
using System.Collections.Generic;
using System.Linq;

namespace Ceniza.Domain
{
    [Serializable] public sealed class Record
    {
        public List<string> chronicles = new();
        public List<string> achievements = new();
        public List<string> seen = new();
        public float music = .58f, effects = .74f;
    }

    [Serializable] public sealed class Journey
    {
        public int realm, node, losses, fear, beat, trust, edition;
        public View view;
        public string ruler;
        public Creature rulerCreature;
        public string[] offers;
        public Chance random;
        public List<Creature> reserve = new();
        public List<int> active = new();
        public int[] bag = new int[3];
        public Creature[] encounters;
        public Checkpoint checkpoint;
        public Duel duel;
        public Verdict roll;
        public int pendingMove = -1;
        public bool throne => realm == 3 && node == Rules.Nodes[3];
        public Creature current => encounters[node];
    }

    [Serializable] public sealed class Checkpoint
    {
        public List<Creature> reserve;
        public List<int> active;
        public int[] bag;
    }

    [Serializable] public sealed class Verdict
    {
        public RollKind kind;
        public int face, bonus, trust, dc;
        public int total => face + bonus + trust;
        public bool success => Rules.Success(face, bonus + trust, dc);
    }

    [Serializable] public sealed class Duel
    {
        public int[] health, max;
        public int enemy, enemyMax, slot, rounds;
        public int Active => health[slot];
        public bool Lost => slot == health.Length - 1 && Active <= 0;

        public static Duel Begin(IEnumerable<Creature> team, Creature enemy, Catalog catalog, int realm, bool throne)
        {
            var max = team.Select(member => catalog.Find(member.id).hp).ToArray();
            var foe = Rules.EnemyHp(catalog.Find(enemy.id), realm, throne);
            return new Duel { health = (int[])max.Clone(), max = max, enemy = foe, enemyMax = foe };
        }

        public void WoundTeam(int damage) => health[slot] = Math.Max(0, Active - damage);
        public void WoundEnemy(int damage) => enemy = Math.Max(0, enemy - damage);
        public void Advance() { if (Active == 0 && !Lost) slot++; }
        public float Wear() => health.Select((hp, i) => 1f - (float)hp / max[i]).Sum();
    }

    public sealed class Expedition
    {
        public Catalog Catalog { get; }
        public Record Record { get; }
        public Journey Run { get; private set; }
        public List<string> Notices { get; } = new();
        public List<Creature> Changes { get; } = new();

        public Expedition(Catalog catalog, Record record, Journey run = null)
        {
            Catalog = catalog;
            Record = record;
            Run = run;
        }

        public void Begin(int seed)
        {
            var random = new Chance(seed);
            var ruler = Catalog.sovereigns[random.Next(Catalog.sovereigns.Length)].id;
            Run = new Journey { random = random, ruler = ruler, rulerCreature = Rules.Make(Catalog.Find(ruler), random), view = View.Fear, offers = Catalog.starters };
        }

        public void FearChoice(Fear fear)
        {
            Run.fear = (int)fear;
            Run.view = View.Starter;
        }

        public void StarterChoice(int index)
        {
            var ally = Rules.Make(Catalog.Find(Run.offers[index]), Run.random);
            ally.obsessed = false;
            ally.recruited = Recruitment.Oath;
            AddAlly(ally);
            EnterRealm(0);
        }

        private void EnterRealm(int realm)
        {
            Run.realm = realm;
            Run.node = 0;
            Run.checkpoint = new Checkpoint
            {
                reserve = Run.reserve.Select(ally => ally.Copy()).ToList(),
                active = new List<int>(Run.active),
                bag = (int[])Run.bag.Clone()
            };
            Populate();
        }

        private void Populate()
        {
            var basePool = Catalog.Pool(Run.realm, false);
            var advanced = Run.realm == 0 ? Catalog.Pool(0, true) : basePool;
            Run.encounters = new Creature[Rules.Nodes[Run.realm] + (Run.realm == 3 ? 1 : 0)];
            for (int i = 0; i < Rules.Nodes[Run.realm]; i++) Run.encounters[i] = NewEncounter(basePool, advanced);
            if (Run.realm == 3)
            {
                if (string.IsNullOrEmpty(Run.rulerCreature?.id)) Run.rulerCreature = Rules.Make(Catalog.Find(Run.ruler), Run.random);
                Run.encounters[Rules.Nodes[3]] = Run.rulerCreature;
            }
            Run.view = View.Map;
        }

        private Creature NewEncounter(List<Species> basePool, List<Species> advanced)
        {
            var pool = Run.realm == 0 && Rules.IsEvolved(Run.random.Next(100)) ? advanced : basePool;
            return Rules.Make(pool[Run.random.Next(pool.Count)], Run.random);
        }

        public void Encounter()
        {
            Run.beat = 0;
            Run.trust = 0;
            Run.edition = Run.random.Next(10);
            Remember(Run.current.id);
            Run.view = View.Story;
        }

        public int StoryLength => Run.throne ? 5 : Run.current.obsessed ? 8 : 4;

        public void Answer(int trust)
        {
            Run.trust = Math.Clamp(Run.trust + trust, -3, 3);
            Run.beat++;
        }

        public void ToggleTeam(int index)
        {
            if (Run.active.Contains(index))
            {
                if (Run.active.Count > 1) Run.active.Remove(index);
            }
            else if (Run.active.Count < 3) Run.active.Add(index);
        }

        public Verdict Cast(RollKind kind, int[] spend)
        {
            if (Run.throne) throw new InvalidOperationException("El trono no admite tiradas.");
            int bonus = 0;
            for (int i = 0; i < spend.Length; i++)
            {
                int used = Math.Clamp(spend[i], 0, Run.bag[i]);
                Run.bag[i] -= used;
                bonus += used * Rules.RuneValues[i];
            }
            int trust = kind switch
            {
                RollKind.Persuasion => Run.trust,
                RollKind.Deception => -Math.Abs(Run.trust) + 1,
                RollKind.Intimidation => -Run.trust,
                _ => 0
            };
            int dc = kind == RollKind.Escape ? Rules.EscapeDc[Run.realm] : Rules.RecruitDc(Catalog.Find(Run.current.id));
            Run.roll = new Verdict { kind = kind, face = Rules.Roll(Run.random), bonus = bonus, dc = dc, trust = trust };
            Run.view = View.Roll;
            return Run.roll;
        }

        public void AcceptRoll()
        {
            var roll = Run.roll;
            Run.roll = null;
            if (roll.kind == RollKind.Escape)
            {
                if (roll.success)
                {
                    Run.encounters[Run.node] = NewEncounter(Catalog.Pool(Run.realm, false), Catalog.Pool(Run.realm, true));
                    Run.view = View.Map;
                }
                else if (Rules.FullReset(Run.realm)) Run = null;
                else ResetRealm();
                return;
            }
            if (roll.success)
            {
                var method = (Recruitment)((int)roll.kind + 1);
                Earn(method switch { Recruitment.Persuasion => "Lengua de plata", Recruitment.Deception => "Maestro del engaño", _ => "Una voz de hierro" });
                Claim(method);
            }
            else StartBattle();
        }

        public void StartBattle()
        {
            Run.duel = Duel.Begin(Run.active.Select(index => Run.reserve[index]), Run.current, Catalog, Run.realm, Run.throne);
            Run.pendingMove = -1;
            Run.view = View.Battle;
        }

        public Creature Ally => Run.reserve[Run.active[Run.duel.slot]];

        public Strike Attack(int move, bool enemy)
        {
            var strike = Rules.Resolve(Catalog, enemy ? Run.current : Ally, enemy ? Ally : Run.current, move,
                (Fear)Run.fear, enemy, Run.throne, Run.realm, Rules.Outcome(Run.random.Next(100)));
            if (enemy) Run.duel.WoundTeam(strike.damage);
            else Run.duel.WoundEnemy(strike.damage);
            return strike;
        }

        public void Win()
        {
            Award(true);
            if (Elements.Triggers((Fear)Run.fear, Catalog.Find(Run.current.id))) Earn("Superando el miedo");
            if (Run.throne)
            {
                if (!Record.chronicles.Contains(Run.ruler)) Record.chronicles.Add(Run.ruler);
                Earn("Azote del Rey Demonio");
                Run.view = View.Victory;
                return;
            }
            int loot = Rules.Loot(Run.random.Next(100));
            if (loot != 0)
            {
                Run.bag[Array.IndexOf(Rules.RuneValues, loot)]++;
                Notices.Add("Reliquia obtenida · +" + loot);
                if (loot == 5) Earn("Suerte del 1 %");
            }
            Claim(Recruitment.Battle);
        }

        public void Lose()
        {
            Award(false);
            if (Run.throne) Run.losses++;
            Run.view = View.Defeat;
        }

        public void AcceptThroneDefeat()
        {
            if (Rules.CanChallenge(Run.losses)) Run.view = View.Map;
            else Run = null;
        }

        public void EndVictory()
        {
            if (Run?.view == View.Victory) Run = null;
        }

        private void Award(bool victory)
        {
            for (int slot = 0; slot <= Run.duel.slot; slot++)
            {
                var ally = Run.reserve[Run.active[slot]];
                string previous = ally.id;
                if (!Rules.Award(ally, Catalog, Rules.DefeatXp(victory), Run.random)) continue;
                Remember(ally.id);
                Changes.Add(ally.Copy());
                if (previous != ally.id) Earn("Evolución despertada");
            }
        }

        private void Claim(Recruitment method)
        {
            var ally = Run.current;
            ally.recruited = method;
            ally.trust = Run.trust;
            AddAlly(ally);
            if (ally.obsessed) Earn("Corazón peligroso");
            Changes.Add(ally.Copy());
            Run.node++;
            if (Run.node == Rules.Nodes[Run.realm] && Run.realm < 3) EnterRealm(Run.realm + 1);
            else Run.view = View.Map;
        }

        private void AddAlly(Creature ally)
        {
            Remember(ally.id);
            if (Run.active.Count < 3) Run.active.Add(Run.reserve.Count);
            Run.reserve.Add(ally);
        }

        private void ResetRealm()
        {
            Run.reserve = Run.checkpoint.reserve.Select(ally => ally.Copy()).ToList();
            Run.active = new List<int>(Run.checkpoint.active);
            Run.bag = (int[])Run.checkpoint.bag.Clone();
            Run.node = 0;
            Populate();
        }

        private void Remember(string id)
        {
            if (!Record.seen.Contains(id)) Record.seen.Add(id);
        }

        private void Earn(string name)
        {
            if (Record.achievements.Contains(name)) return;
            Record.achievements.Add(name);
            Notices.Add("Insignia · " + name);
        }
    }
}
