using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ceniza.Data;
using Ceniza.Domain;
using NUnit.Framework;
using UnityEngine;

namespace Ceniza.Tests
{
    public sealed class RulesTests
    {
        private Catalog catalog;

        [SetUp] public void Read() => catalog = Storage.ReadCatalog();

        [Test]
        public void OfflineCatalogIsComplete()
        {
            Assert.That(catalog.species.Length,Is.EqualTo(280));
            Assert.That(catalog.species.Select(species=>species.id).Distinct().Count(),Is.EqualTo(280));
            Assert.That(catalog.species.Select(species=>species.name).Distinct().Count(),Is.EqualTo(280));
            var lines = new HashSet<string>();
            var baseLines = new HashSet<string>();
            foreach (var species in catalog.species)
            {
                Assert.That(species.stage,Is.InRange(1,3),species.name);
                Assert.That(species.hp,Is.GreaterThan(0),species.name);
                Assert.That(species.moves.Distinct().Count(),Is.EqualTo(4),species.name);
                Assert.That(species.moves,Has.All.InRange(0,17),species.name);
                Assert.That(species.model,Is.EqualTo(species.archetype+"/"+species.id));
                Assert.That(new[]{"ray","moth","beast","tree","orb","sentinel"},Does.Contain(species.archetype));
                Assert.That(species.dialogue.Distinct().Count(),Is.GreaterThanOrEqualTo(3));
                Assert.That(species.responses.Distinct().Count(),Is.EqualTo(10),species.name);
                Assert.That(species.obsession.Length,Is.EqualTo(4));
                int portrait = int.Parse(species.portrait);
                Assert.That(Resources.Load<Texture2D>("Art/sello"+(portrait/20).ToString("00")),Is.Not.Null);
                Assert.That(Resources.Load<Texture2D>("Art/luz"+(portrait/20).ToString("00")),Is.Not.Null);
                foreach (var line in species.dialogue) baseLines.Add(line);
                foreach (var line in species.dialogue.Concat(species.responses))
                {
                    Assert.That(string.IsNullOrWhiteSpace(line),Is.False);
                    lines.Add(line);
                }
            }
            Assert.That(baseLines.Count,Is.GreaterThanOrEqualTo(840));
            Assert.That(lines.Count,Is.GreaterThanOrEqualTo(3640));
            Assert.That(catalog.species.Select(species=>species.primary).Distinct().Count(),Is.EqualTo(18));
            Assert.That(catalog.starters.Length,Is.EqualTo(3));
            foreach (var starter in catalog.starters)
            {
                var first = catalog.Find(starter);
                var second = catalog.Find(first.next);
                var final = catalog.Find(second.next);
                Assert.That(new[]{first.stage,second.stage,final.stage},Is.EqualTo(new[]{1,2,3}));
                Assert.That(final.next,Is.Empty);
            }
        }

        [Test]
        public void SovereignStoriesAndPlayerChoicesAreComplete()
        {
            Assert.That(catalog.sovereigns.Length,Is.EqualTo(10));
            Assert.That(catalog.sovereigns.Select(ruler=>catalog.Find(ruler.id).primary).Distinct().Count(),Is.EqualTo(10));
            int[] sexes = catalog.sovereigns.Select(ruler=>catalog.Find(ruler.id).sex).ToArray();
            Assert.That(sexes.Count(sex=>sex==(int)Sex.Female),Is.GreaterThanOrEqualTo(5));
            Assert.That(sexes,Does.Contain((int)Sex.Male));
            Assert.That(sexes,Does.Contain((int)Sex.None));
            foreach (var ruler in catalog.sovereigns)
            {
                Assert.That(ruler.throne.Distinct().Count(),Is.EqualTo(5));
                Assert.That(ruler.epitaphs.Distinct().Count(),Is.EqualTo(4));
                Assert.That(ruler.chronicle.Length,Is.GreaterThan(100));
                Assert.That(ruler.epitaphs.Select(line=>line.Length),Has.All.InRange(1,256));
            }
            foreach (var field in typeof(Lines).GetFields())
                Assert.That(((string[])field.GetValue(catalog.lines)).Distinct().Count(),Is.GreaterThanOrEqualTo(10),field.Name);
        }

        [TestCase(Element.Fire,Element.Grass,Element.Bug,4f)]
        [TestCase(Element.Electric,Element.Water,Element.Ground,0f)]
        [TestCase(Element.Ghost,Element.Ghost,Element.Psychic,4f)]
        [TestCase(Element.Fighting,Element.Ghost,Element.Steel,0f)]
        [TestCase(Element.Normal,Element.Rock,Element.Steel,.25f)]
        [TestCase(Element.Fairy,Element.Fighting,Element.Steel,1f)]
        [TestCase(Element.Fire,Element.Water,null,.5f)]
        public void TypeEffectiveness(Element move, Element primary, Element? secondary, float expected)
        {
            var species = new Species { primary=(int)primary, secondary=secondary.HasValue?(int)secondary.Value:-1 };
            Assert.That(Elements.Effect((int)move,species),Is.EqualTo(expected));
        }

        [Test]
        public void FearChecksSourceAndAddsTenPercent()
        {
            var enemy = new Creature { id="ultimo" };
            var ally = new Creature { id=catalog.starters[0] };
            var baseStrike = Rules.Resolve(catalog,enemy,ally,(int)Element.Ground,Fear.Insects,true,false,0,Impact.Hit);
            var triggered = Rules.Resolve(catalog,enemy,ally,(int)Element.Ground,Fear.Death,true,false,0,Impact.Hit);
            Assert.That(baseStrike.fear,Is.False);
            Assert.That(triggered.fear,Is.True);
            Assert.That(triggered.damage,Is.EqualTo(baseStrike.damage*1.1f).Within(1.0));
            Assert.That(Rules.Resolve(catalog,enemy,ally,(int)Element.Ground,Fear.Death,true,false,0,Impact.Miss).damage,Is.Zero);
        }

        [Test]
        public void ProbabilityBucketsAndDice()
        {
            var draws = Enumerable.Range(0,100).ToArray();
            Assert.That(draws.Count(Rules.IsShiny),Is.EqualTo(15));
            Assert.That(draws.Count(Rules.IsEvolved),Is.EqualTo(10));
            Assert.That(draws.Count(draw=>Rules.AssignSex(Sex.Either,draw)==Sex.Female),Is.EqualTo(50));
            Assert.That(draws.Count(draw=>Rules.AssignSex(Sex.Male,draw)==Sex.Male),Is.EqualTo(100));
            Assert.That(draws.Count(draw=>Rules.IsObsessed(draw,false,Sex.Female)),Is.EqualTo(8));
            Assert.That(draws.Count(draw=>Rules.IsObsessed(draw,true,Sex.Male)),Is.EqualTo(8));
            Assert.That(draws.Count(draw=>Rules.IsObsessed(draw,true,Sex.Female)),Is.EqualTo(33));
            Assert.That(draws.GroupBy(Rules.Loot).Select(group=>group.Count()),Is.EqualTo(new[]{15,5,1,79}));
            Assert.That(draws.Sum(Rules.Loot)/100f,Is.EqualTo(.30f));
            Assert.That(draws.GroupBy(Rules.Outcome).Select(group=>group.Count()),Is.EqualTo(new[]{10,20,60,10}));
            Assert.That(Rules.Success(3,2,5),Is.True);
            Assert.That(Rules.Success(3,1,5),Is.False);
            var random = new Chance(923);
            int[] values = Enumerable.Range(0,80000).Select(_=>Rules.Roll(random)).ToArray();
            Assert.That(values.Min(),Is.EqualTo(1));
            Assert.That(values.Max(),Is.EqualTo(20));
            Assert.That(values.GroupBy(value=>value).Select(group=>group.Count()),Has.All.InRange(3650,4350));
        }

        [Test]
        public void GeneratedTideEncountersFollowCatalogAndProbabilities()
        {
            int total=0, evolved=0, shiny=0, women=0, free=0, normalObsessed=0, normal=0, rareObsessed=0, rare=0;
            for (int seed=1;seed<=10000;seed++)
            {
                var game = new Expedition(catalog,new Record());
                game.Begin(unchecked(seed*753513));
                game.FearChoice(Fear.Death);
                game.StarterChoice(0);
                foreach (var enemy in game.Run.encounters)
                {
                    var entry = catalog.Find(enemy.id);
                    Assert.That(new[]{entry.primary,entry.secondary},Does.Contain((int)Element.Water));
                    if (entry.stage>1) evolved++;
                    if (enemy.shiny) shiny++;
                    if (entry.sex==(int)Sex.Either)
                    {
                        free++;
                        if (enemy.sex==(int)Sex.Female) women++;
                    }
                    if (enemy.shiny && enemy.sex==(int)Sex.Female)
                    {
                        rare++;
                        if (enemy.obsessed) rareObsessed++;
                    }
                    else
                    {
                        normal++;
                        if (enemy.obsessed) normalObsessed++;
                    }
                    total++;
                }
            }
            Assert.That((float)evolved/total,Is.EqualTo(.10f).Within(.012f));
            Assert.That((float)shiny/total,Is.EqualTo(.15f).Within(.012f));
            Assert.That((float)women/free,Is.EqualTo(.50f).Within(.014f));
            Assert.That((float)normalObsessed/normal,Is.EqualTo(.08f).Within(.012f));
            Assert.That((float)rareObsessed/rare,Is.EqualTo(.33f).Within(.025f));
            TestContext.WriteLine($"Encuentros: {total}; evolucionados={evolved}; shiny={shiny}; hembras elegibles={women}/{free}; rasgo={normalObsessed}/{normal} y {rareObsessed}/{rare}.");
        }

        [Test]
        public void ExperienceEvolvesTwiceAndRaisesOneStat()
        {
            var creature = new Creature { id=catalog.starters[1] };
            var random = new Chance(77);
            Assert.That(Rules.Award(creature,catalog,Rules.DefeatXp(true),random),Is.False);
            Assert.That(creature.xp,Is.EqualTo(35));
            Assert.That(Rules.Award(creature,catalog,Rules.DefeatXp(false),random),Is.False);
            Assert.That(creature.xp,Is.EqualTo(50));
            Assert.That(Rules.Award(creature,catalog,57,random),Is.True);
            Assert.That(catalog.Find(creature.id).stage,Is.EqualTo(2));
            Assert.That(creature.xp,Is.EqualTo(7));
            Assert.That(Rules.Award(creature,catalog,93,random),Is.True);
            Assert.That(catalog.Find(creature.id).stage,Is.EqualTo(3));
            Assert.That(Rules.Award(creature,catalog,105,random),Is.True);
            Assert.That(creature.attackBoost+creature.defenseBoost,Is.EqualTo(1));
            Assert.That(creature.xp,Is.EqualTo(5));
        }

        [Test]
        public void SavePreservesRollInventoryTeamAndSovereign()
        {
            var folder = Path.Combine(Path.GetTempPath(),"ceniza-"+Guid.NewGuid());
            try
            {
                var game = NewJourney();
                var ruler = game.Run.ruler;
                game.Encounter();
                game.Run.bag = new[]{3,2,1};
                game.Answer(1);
                game.Cast(RollKind.Persuasion,new[]{2,1,0});
                game.Record.chronicles.Add(ruler);
                Storage.Save(game,folder);
                game.Record.effects = .22f;
                Storage.Save(game,folder);
                var saved = Storage.Load(folder);
                Assert.That(saved.journey.ruler,Is.EqualTo(ruler));
                Assert.That(saved.journey.view,Is.EqualTo(View.Roll));
                Assert.That(saved.journey.bag,Is.EqualTo(new[]{1,1,1}));
                Assert.That(saved.journey.roll.total,Is.EqualTo(game.Run.roll.face+5));
                Assert.That(saved.journey.checkpoint.reserve.Count,Is.EqualTo(1));
                Assert.That(saved.record.chronicles,Does.Contain(ruler));
                File.WriteAllText(Path.Combine(folder,"ceniza.json"),"archivo incompleto");
                Assert.That(Storage.Load(folder).record.effects,Is.EqualTo(.74f));
            }
            finally { if (Directory.Exists(folder)) Directory.Delete(folder,true); }
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void EscapeFailureAppliesRealmPolicy(int realm)
        {
            var game = NewJourney();
            Progress(game,realm,1);
            game.Run.bag[0] = 2;
            game.Run.reserve[0].xp = 37;
            game.Encounter();
            game.StartBattle();
            game.Lose();
            game.Cast(RollKind.Escape,new[]{0,0,0}).face = 1;
            game.AcceptRoll();
            if (realm<2) Assert.That(game.Run,Is.Null);
            else
            {
                Assert.That(game.Run.realm,Is.EqualTo(realm));
                Assert.That(game.Run.node,Is.Zero);
                Assert.That(game.Run.bag[0],Is.Zero);
                Assert.That(game.Run.reserve[0].xp,Is.Zero);
            }
        }

        [Test]
        public void BossNeverChangesAndThreeAttemptsEndTheJourney()
        {
            var game = NewJourney();
            Progress(game,3,4);
            var ruler = game.Run.ruler;
            for (int i=1;i<=3;i++)
            {
                Assert.That(game.Run.current.id,Is.EqualTo(ruler));
                game.Encounter();
                Assert.Throws<InvalidOperationException>(()=>game.Cast(RollKind.Escape,new int[3]));
                game.StartBattle();
                game.Lose();
                Assert.That(game.Run.losses,Is.EqualTo(i));
                game.AcceptThroneDefeat();
            }
            Assert.That(game.Run,Is.Null);
        }

        [Test]
        public void ThroneVictoryUnlocksPermanentChronicle()
        {
            var game = NewJourney();
            Progress(game,3,4);
            game.Encounter();
            game.StartBattle();
            var ruler = game.Run.ruler;
            game.Win();
            game.EndVictory();
            Assert.That(game.Run,Is.Null);
            Assert.That(game.Record.chronicles,Is.EqualTo(new[]{ruler}));
            game.Begin(2237);
            Assert.That(game.Record.chronicles,Does.Contain(ruler));
        }

        [Test]
        public void CampaignCanReachAndDefeatTheSovereignWithRealCombat()
        {
            int completed = 0;
            for (int seed=1;seed<=40;seed++)
            {
                var game = new Expedition(catalog,new Record());
                game.Begin(unchecked(seed*75173201));
                game.FearChoice((Fear)(seed%3));
                game.StarterChoice(seed%3);
                for (int stop=0;stop<70 && game.Run!=null && game.Run.view!=View.Victory;stop++)
                {
                    game.Encounter();
                    var enemy = catalog.Find(game.Run.current.id);
                    game.Run.active = Enumerable.Range(0,game.Run.reserve.Count).OrderByDescending(index =>
                    {
                        var ally = catalog.Find(game.Run.reserve[index].id);
                        float outgoing = Elements.Effect(Rules.BestMove(ally,enemy),enemy);
                        float incoming = Elements.Effect(Rules.BestMove(enemy,ally),ally);
                        return outgoing * ally.atk * ally.hp / Math.Max(.12f,incoming);
                    }).Take(3).ToList();
                    if (stop<2)
                    {
                        while (game.Run.beat<game.StoryLength) game.Answer(1);
                        game.Cast(RollKind.Persuasion,new int[3]);
                        game.AcceptRoll();
                        if (game.Run.view==View.Map) continue;
                    }
                    else game.StartBattle();
                    var duel = game.Run.duel;
                    for (int turn=0;turn<100 && duel.enemy>0 && !duel.Lost;turn++)
                    {
                        var ally = catalog.Find(game.Ally.id);
                        game.Attack(Rules.BestMove(ally,enemy),false);
                        if (duel.enemy==0) break;
                        game.Attack(Rules.BestMove(enemy,ally),true);
                        duel.Advance();
                    }
                    if (duel.enemy==0) game.Win();
                    else
                    {
                        game.Lose();
                        if (game.Run.throne) game.AcceptThroneDefeat();
                        else
                        {
                            game.Cast(RollKind.Escape,game.Run.bag.Select(count=>Math.Min(1,count)).ToArray());
                            game.AcceptRoll();
                        }
                    }
                }
                if (game.Run?.view!=View.Victory) continue;
                Assert.That(game.Record.chronicles,Does.Contain(game.Run.ruler));
                completed++;
            }
            TestContext.WriteLine($"Campañas de combate que vencieron al soberano: {completed}/40.");
            Assert.That(completed,Is.GreaterThan(0));
        }

        private Expedition NewJourney()
        {
            var game = new Expedition(catalog,new Record());
            game.Begin(153853123);
            game.FearChoice(Fear.Death);
            game.StarterChoice(1);
            return game;
        }

        private static void Progress(Expedition game, int realm, int node)
        {
            while (game.Run.realm<realm || game.Run.node<node)
            {
                game.Encounter();
                game.Cast(RollKind.Persuasion,new int[3]).face = 20;
                game.AcceptRoll();
            }
        }

        [TestCase(1,1.52,.12)]
        [TestCase(2,2.00,.13)]
        [TestCase(3,2.33,.13)]
        public void MonteCarloMeasuresActualCombatWear(int realm, double target, double tolerance)
        {
            var rng = new Chance(9234701+realm);
            int members = 3, trials = 20000, wins = 0;
            double wear = 0;
            var pools = Enumerable.Range(0,4).Select(i=>catalog.Pool(i,false)).ToArray();
            for (int trial=0;trial<trials;trial++)
            {
                var team = new Creature[members];
                var start = catalog.Find(catalog.starters[rng.Next(catalog.starters.Length)]);
                if (realm>1) start = catalog.Find(start.next);
                if (realm>2) start = catalog.Find(start.next);
                team[0] = Rules.Make(start,rng);
                for (int slot=1;slot<members;slot++)
                {
                    var pool=pools[rng.Next(realm)];
                    team[slot]=Rules.Make(pool[rng.Next(pool.Count)],rng);
                }
                var enemy = Rules.Make(pools[realm][rng.Next(pools[realm].Count)],rng);
                var fear = (Fear)rng.Next(3);
                var duel = Duel.Begin(team,enemy,catalog,realm,false);
                for (int turn=0;turn<100 && !duel.Lost && duel.enemy>0;turn++)
                {
                    var ally=team[duel.slot];
                    int attack = Rules.BestMove(catalog.Find(ally.id),catalog.Find(enemy.id));
                    duel.WoundEnemy(Rules.Resolve(catalog,ally,enemy,attack,fear,false,false,realm,Rules.Outcome(rng.Next(100))).damage);
                    if (duel.enemy==0) break;
                    int counter = Rules.BestMove(catalog.Find(enemy.id),catalog.Find(ally.id));
                    duel.WoundTeam(Rules.Resolve(catalog,enemy,ally,counter,fear,true,false,realm,Rules.Outcome(rng.Next(100))).damage);
                    duel.Advance();
                }
                wear += duel.Wear();
                if (duel.enemy==0) wins++;
            }
            double average=wear/trials;
            TestContext.WriteLine($"Reino {realm+1}: {average:F4} vidas de tres; {wins}/{trials} victorias ({(double)wins/trials:P2}).");
            if (realm==1) Assert.That(average,Is.GreaterThanOrEqualTo(1.5));
            Assert.That(average,Is.EqualTo(target).Within(tolerance));
        }
    }
}
