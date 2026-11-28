using System;
using System.Collections.Generic;
using System.Linq;

namespace Ceniza.Domain
{
    public enum Element { Normal, Fire, Water, Electric, Grass, Ice, Fighting, Poison, Ground, Flying, Psychic, Bug, Rock, Ghost, Dragon, Dark, Steel, Fairy }
    public enum Sex { Either, Female, Male, None }
    public enum Fear { Darkness, Insects, Death }
    public enum Recruitment { Oath, Persuasion, Deception, Intimidation, Battle }
    public enum View { Fear, Starter, Map, Story, Roll, Battle, Defeat, Victory }
    public enum RollKind { Persuasion, Deception, Intimidation, Escape }
    public enum Impact { Miss, Graze, Hit, Critical }

    [Serializable] public sealed class Species
    {
        public string id, name, portrait, model, archetype, note;
        public int stage, hp, atk, def, primary, secondary, sex;
        public int[] moves;
        public string next;
        public bool mortal;
        public string[] dialogue, responses, defeat, obsession;
    }

    [Serializable] public sealed class Sovereign
    {
        public string id, title, scar, doctrine, chronicle, defeat, victory;
        public string[] throne, epitaphs;
    }

    [Serializable] public sealed class Realm
    {
        public string name, subtitle, color;
        public int[] types;
        public string[] places;
    }

    [Serializable] public sealed class Lines
    {
        public string[] warm, cold, doubt, persuade, deceive, threaten, fear, obsession;
    }

    [Serializable] public sealed class Catalog
    {
        public Species[] species;
        public Sovereign[] sovereigns;
        public Realm[] realms;
        public string[] starters;
        public Lines lines;
        private Dictionary<string, Species> lookup;

        public Species Find(string id)
        {
            lookup ??= species.ToDictionary(item => item.id);
            return lookup[id];
        }

        public Sovereign Ruler(string id) => Array.Find(sovereigns, ruler => ruler.id == id);
        public bool IsRuler(string id) => Ruler(id) != null;

        public List<Species> Pool(int realm, bool evolved)
        {
            var types = realms[realm].types;
            return species.Where(item => !IsRuler(item.id) &&
                (types.Contains(item.primary) || types.Contains(item.secondary)) &&
                (realm == 0 ? (evolved ? item.stage > 1 : item.stage == 1) : item.stage <= realm + 1)).ToList();
        }
    }

    public static class Elements
    {
        public static readonly string[] Names = { "Normal", "Fuego", "Agua", "Eléctrico", "Planta", "Hielo", "Lucha", "Veneno", "Tierra", "Volador", "Psíquico", "Bicho", "Roca", "Fantasma", "Dragón", "Siniestro", "Acero", "Hada" };
        public static readonly string[] Glyphs = { "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI", "XII", "XIII", "XIV", "XV", "XVI", "XVII", "XVIII" };
        public static readonly string[] Moves = { "Golpe umbral", "Mordida de brasa", "Pulso de marea", "Descarga cautiva", "Espinas de duelo", "Cuchilla de escarcha", "Ruptura de guardia", "Vaho tóxico", "Falla profunda", "Vendaval de agujas", "Grieta mental", "Enjambre de vidrio", "Oración de pedernal", "Juicio de los ecos", "Aliento del abismo", "Sombra entre dientes", "Yunque sobre hueso", "Juramento de espinas" };
        public static readonly string[] Colors = { "C5BBA9", "F28456", "5EBDEE", "F1CF63", "8EC77E", "9EDCE7", "E58A85", "D692DF", "D4A976", "BFC4FB", "FF9DC0", "BBCE72", "C4AC79", "BA9BEF", "A894FF", "A392B0", "A9CBD1", "EDACCF" };

        // Defending types with double, half and zero effectiveness, in enum order.
        private static readonly string[] Super = { "", "4,5,11,16", "1,8,12", "2,9", "2,8,12", "4,8,9,14", "0,5,12,15,16", "4,17", "1,3,7,12,16", "4,6,11", "6,7", "4,10,15", "1,5,9,11", "10,13", "14", "10,13", "5,12,17", "6,14,15" };
        private static readonly string[] Resist = { "12,16", "1,2,12,14", "2,4,14", "3,4,14", "1,4,7,9,11,14,16", "1,2,5,16", "7,9,10,11,17", "7,8,12,13", "4,11", "3,12,16", "10,16", "1,6,7,9,13,16,17", "6,8,16", "15", "16", "6,15,17", "1,2,3,16", "1,7,16" };
        private static readonly string[] Immune = { "13", "", "", "8", "", "", "13", "16", "9", "", "15", "", "", "0", "17", "", "", "" };
        private static readonly float[,] Matrix = Build();

        private static float[,] Build()
        {
            var matrix = new float[18, 18];
            for (int a = 0; a < 18; a++)
            {
                for (int d = 0; d < 18; d++) matrix[a, d] = 1;
                foreach (var d in Super[a].Split(',')) if (d != "") matrix[a, int.Parse(d)] = 2;
                foreach (var d in Resist[a].Split(',')) if (d != "") matrix[a, int.Parse(d)] = .5f;
                foreach (var d in Immune[a].Split(',')) if (d != "") matrix[a, int.Parse(d)] = 0;
            }
            return matrix;
        }

        public static float Effect(int move, Species target) =>
            Matrix[move, target.primary] * (target.secondary >= 0 ? Matrix[move, target.secondary] : 1);

        public static bool Triggers(Fear fear, Species species)
        {
            bool Has(Element element) => species.primary == (int)element || species.secondary == (int)element;
            return fear switch
            {
                Fear.Darkness => Has(Element.Dark) || Has(Element.Ghost),
                Fear.Insects => Has(Element.Bug),
                _ => Has(Element.Ghost) || (species.mortal && (Has(Element.Dark) || Has(Element.Poison)))
            };
        }
    }
}
