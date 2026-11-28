using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ceniza.Data;
using Ceniza.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Random = UnityEngine.Random;

namespace Ceniza.Presentation
{
    public sealed class Game : MonoBehaviour
    {
        private enum Overlay { None, Title, Reset, Epitaph, Team, Bestiary, Chronicles, Badges, Settings, Runes }
        private static readonly string[] Fears = { "Oscuridad", "Insectos", "Muerte" };
        private static readonly string[] FearIcons = { "luna", "insecto", "calavera" };
        private static readonly string[] FearAbout = { "Algo que respira donde termina la luz.", "Una vibración de alas dentro de la pared.", "Oír tu nombre en una boca enterrada." };
        private static readonly string[] Methods = { "Persuasión", "Engaño", "Intimidación", "Huida" };
        private static readonly string[] MethodIcons = { "palabra", "mentira", "amenaza", "volver" };
        private static readonly Color Gold = Interface.Gold, Bone = Interface.Bone, Muted = Interface.Muted, Wine = Interface.Wine;
        private Expedition expedition;
        private Interface ui;
        private World world;
        private AudioDesk audioDesk;
        private Overlay overlay = Overlay.Title;
        private int page, sign, selectedChronicle;
        private RollKind chosen;
        private readonly int[] spend = new int[3];
        private string combatLine, toast;
        private Creature toastCreature;
        private bool busy, rolled, onMenu = true;
        private Coroutine clearingToast;
        private Transform toastPanel;
        private Image allyGauge, enemyGauge;

        public Expedition Expedition => expedition;
        public bool Ready => expedition != null;
        public bool Busy => busy;
        public string SaveDirectory { get; set; }
        private Journey Run => expedition.Run;
        private Catalog Catalog => expedition.Catalog;
        private Transform Root => ui.Root;
        private Color Accent => Run == null ? Gold : Interface.Hex(Catalog.realms[Run.realm].color);
        private Sovereign Sovereign => Catalog.Ruler(Run.ruler);

        private void Start()
        {
            var save = Storage.Load(SaveDirectory);
            expedition = new Expedition(Storage.ReadCatalog(), save.record, save.journey);
            ui = new Interface(transform);
            world = new World(transform);
            audioDesk = new AudioDesk(gameObject);
            audioDesk.Mix(expedition.Record);
            Draw();
        }

        private void Update()
        {
            if (!Ready) return;
            ui.Layout();
            if (!onMenu && overlay == Overlay.None && Run?.view == View.Map) TouchSign();
            if (!Input.GetKeyDown(KeyCode.Escape) || busy) return;
            if (overlay == Overlay.None) Open(Overlay.Settings);
            else if (overlay == Overlay.Settings && !onMenu && Run != null) Open(Overlay.None);
            else Back();
        }

        private void TouchSign()
        {
            Vector2 point;
            if (Input.touchCount > 0)
            {
                var touch = Input.GetTouch(0);
                if (touch.phase != TouchPhase.Ended || EventSystem.current.IsPointerOverGameObject(touch.fingerId)) return;
                point = touch.position;
            }
            else
            {
                if (!Input.GetMouseButtonUp(0) || EventSystem.current.IsPointerOverGameObject()) return;
                point = Input.mousePosition;
            }
            if (!Physics.Raycast(world.Camera.ScreenPointToRay(point),out var hit,65)) return;
            var board = hit.collider.GetComponent<Signpost>();
            if (board == null) return;
            sign = Math.Min(3,board.index);
            Open(Overlay.Epitaph);
        }

        private void OnDestroy()
        {
            world?.Stop();
        }

        private void Save() => Storage.Save(expedition,SaveDirectory);

        private void Open(Overlay view)
        {
            overlay = view;
            if (view==Overlay.Title) onMenu = true;
            if (view==Overlay.None) onMenu = false;
            page = 0;
            audioDesk.Play("paso");
            Draw();
        }

        private void Back() => Open(onMenu || Run == null || overlay == Overlay.Reset || overlay == Overlay.Title ? Overlay.Title : Overlay.None);

        private void Draw()
        {
            ui.Clear();
            if (onMenu || overlay == Overlay.Title || overlay == Overlay.Reset)
            {
                world.Map(Catalog,null);
                audioDesk.Track(0);
                Title();
                if (overlay == Overlay.Reset) Confirm();
                if (overlay == Overlay.Bestiary) Bestiary();
                if (overlay == Overlay.Chronicles) Chronicles();
                if (overlay == Overlay.Badges) Badges();
                if (overlay == Overlay.Settings) Settings();
            }
            else
            {
                switch (Run?.view)
                {
                    case View.Roll:
                        world.Dice();
                        if (rolled) world.Reveal(Run.roll.face);
                        RollScreen();
                        break;
                    case View.Battle:
                    case View.Defeat:
                        world.Arena(Catalog,Run,expedition.Ally);
                        audioDesk.Track(Run.throne?5:Run.realm+1);
                        BattleScreen();
                        if (Run.view == View.Defeat) DefeatScreen();
                        break;
                    case View.Story:
                        world.Map(Catalog,Run);
                        StoryScreen();
                        break;
                    case View.Starter:
                        world.Map(Catalog,null);
                        StarterScreen();
                        break;
                    case View.Fear:
                        world.Map(Catalog,null);
                        FearScreen();
                        break;
                    case View.Victory:
                        world.Arena(Catalog,Run,expedition.Ally);
                        VictoryScreen();
                        break;
                    case View.Map:
                        world.Map(Catalog,Run);
                        audioDesk.Track(Run.realm+1);
                        MapScreen();
                        break;
                    default:
                        world.Map(Catalog,null);
                        audioDesk.Track(0);
                        Title();
                        break;
                }

                switch (overlay)
                {
                    case Overlay.Epitaph: Epitaph(); break;
                    case Overlay.Team: Team(); break;
                    case Overlay.Bestiary: Bestiary(); break;
                    case Overlay.Chronicles: Chronicles(); break;
                    case Overlay.Badges: Badges(); break;
                    case Overlay.Settings: Settings(); break;
                    case Overlay.Runes: Runes(); break;
                }
            }
            ShowToast();
        }

        private void Label(Transform root, string text, float x, float y, float w, float h, float size,
            Color? color = null, bool heading = false, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft) =>
            ui.Label(root,text,x,y,w,h,size,color??Bone,heading,align);

        private void Head(string kicker, string title, string subtitle, float width = 1320)
        {
            var header = ui.Panel(Root,49,36,width,164,Accent,.93f);
            Label(header,kicker,24,13,width-46,32,22,Accent,true);
            Label(header,title,24,45,width-46,73,56,Bone,true);
            Label(header,subtitle,25,118,width-48,33,25,Muted);
        }

        private void Title()
        {
            ui.Flat(Root,0,0,744,900,Interface.With(Interface.Hex("110E1B"),.91f));
            ui.Flat(Root,744,0,4,900,Interface.With(Gold,.65f));
            ui.Trama(Root,18,20,720,867);
            Label(Root,"R P G   N A R R A T I V O",73,70,590,38,24,Gold,true);
            Label(Root,"Crónicas del\nRey Demonio",66,115,655,265,86,Bone,true);
            ui.Flat(Root,76,403,115,3,Gold);
            Label(Root,"El reino tiene un trono. Los muertos todavía tienen algo que decir.",76,437,542,91,32,Muted);
            ui.Button(Root,Run == null ? "Comenzar travesía" : "Continuar travesía",76,566,542,73,() =>
            {
                if (Run == null) Begin();
                else
                {
                    rolled = Run.view == View.Roll;
                    Open(Overlay.None);
                    if (Run.view == View.Battle && Run.pendingMove >= 0) StartCoroutine(Turn(Run.pendingMove));
                }
            },Gold,true,icon:"bandera");
            ui.Button(Root,"Bestiario",76,659,257,66,()=>Open(Overlay.Bestiary),Gold,icon:"ojo");
            ui.Button(Root,"Crónicas",359,659,259,66,()=>Open(Overlay.Chronicles),Gold,icon:expedition.Record.chronicles.Count>0?"libro":"cerrado");
            ui.Button(Root,"Insignias",76,737,257,66,()=>Open(Overlay.Badges),Gold,icon:"logro");
            ui.Button(Root,"Ajustes",359,737,259,66,()=>Open(Overlay.Settings),Gold,icon:"audio");
            Label(Root,"MAO CASTILLO",77,828,300,30,20,Muted,true);
            var plate = ui.Panel(Root,1019,726,530,108,Gold,.84f);
            Label(plate,"LOS CUATRO REINOS",22,14,485,31,21,Gold,true);
            Label(plate,"De las costas de Salmuera al umbral de obsidiana.",22,47,480,42,27);
        }

        public void Begin(int? seed = null)
        {
            expedition.Begin(seed ?? Random.Range(1,int.MaxValue));
            combatLine = null;
            Save();
            Open(Overlay.None);
        }

        private void Confirm()
        {
            var box = Modal("¿Otra travesía?", "El códice, las insignias y el bestiario se conservan.", 940, 400);
            Label(box,"Tu travesía actual se cerrará y un nuevo soberano ocupará el trono.",32,147,876,94,31);
            ui.Button(box,"Comenzar otra travesía",32,266,876,68,()=>Begin(),Wine,true,icon:"calavera");
        }

        private void FearScreen()
        {
            Head("PRÓLOGO  /  EL OTRO LADO", "Lo que llevas contigo", "Caíste en una zanja. La tierra de este mundo ya sabía tu nombre.");
            Label(Root,"¿Qué te daba miedo antes de cruzar?",55,240,1480,75,48,Bone,true);
            for (int i=0;i<3;i++)
            {
                int choice = i;
                var card = ui.Panel(Root,53+i*505,343,474,436,Gold);
                ui.Trama(card,18,18,435,154);
                ui.Icon(card,FearIcons[i],169,45,132,Gold);
                Label(card,Fears[i],25,201,424,63,45,Bone,true,TextAlignmentOptions.Center);
                Label(card,FearAbout[i],33,271,408,65,29,Muted,false,TextAlignmentOptions.Center);
                ui.Button(card,"Elegir " + Fears[i].ToLowerInvariant(),35,350,404,60,() =>
                {
                    expedition.FearChoice((Fear)choice);
                    Save();
                    Draw();
                },icon:FearIcons[i]);
            }
            Label(Root,"Tu miedo aumenta un 10 % el daño de determinados enemigos.",55,819,1480,45,27,Muted);
        }

        private void StarterScreen()
        {
            Head("PRÓLOGO  /  EL PRIMER PACTO","Alguien se quedó a esperar", "Te preguntaron qué temías. Dijiste «" + Fears[Run.fear].ToLowerInvariant() + "». Tres vestigios te oyeron.");
            for (int i=0;i<Run.offers.Length;i++)
            {
                int choice = i;
                var entry = Catalog.Find(Run.offers[i]);
                Color tint = TypeColor(entry);
                var card = ui.Panel(Root,54+505*i,226,474,575,tint);
                ui.Portrait(card,entry,false,87,16,300);
                Label(card,entry.name,22,324,430,64,42,Bone,true,TextAlignmentOptions.Center);
                Label(card,Elements.Names[entry.primary]+" / "+Elements.Names[entry.secondary],22,386,430,45,26,tint,false,TextAlignmentOptions.Center);
                Label(card,entry.note,30,435,410,45,22,Muted,false,TextAlignmentOptions.Center);
                ui.Button(card,"Formar un pacto",30,490,414,62,()=>
                {
                    expedition.StarterChoice(choice);
                    Save();
                    Draw();
                },tint,true,icon:"equipo");
            }
        }

        private void MapScreen()
        {
            var realm = Catalog.realms[Run.realm];
            Head(realm.subtitle.ToUpperInvariant(),realm.name,"Travesía " + (Run.node+1) + " / " + Run.encounters.Length + "   ·   Miedo: " + Fears[Run.fear],1180);
            ui.Button(Root,"Equipo  " + Run.active.Count + " / 3",1254,37,291,61,()=>Open(Overlay.Team),Accent,icon:"equipo");
            ui.Button(Root,"Ajustes",1254,108,291,58,()=>Open(Overlay.Settings),Accent,icon:"audio");
            if (Run.losses>0)
                ui.Button(Root,"Intento "+Math.Min(3,Run.losses+1)+"/3",1254,179,291,55,null,Wine,icon:"calavera");
            var foot = ui.Panel(Root,49,598,1501,244,Accent,.94f);
            var entry = Catalog.Find(Run.current.id);
            var portrait = ui.Portrait(foot,entry,Run.current.shiny,20,20,117);
            portrait.color = Interface.With(Color.white,.94f);
            var next = Run.throne ? "El trono se abre" : realm.places[Run.node];
            Label(foot,next,160,22,770,60,44,Bone,true);
            Label(foot,entry.name+"   ·   "+Elements.Names[entry.primary],160,85,748,38,27,TypeColor(entry));
            ui.Button(foot,Run.throne ? "Desafiar al Rey Demonio" : "Acercarse al encuentro",960,22,520,64,()=>
            {
                expedition.Encounter();
                Save();
                Draw();
            },Accent,true,icon:"bandera");
            ui.Button(foot,"Leer el epitafio",960,93,520,54,()=>
            {
                sign = Math.Min(3,Run.node);
                Open(Overlay.Epitaph);
            },Accent,icon:"libro");
            int count = Run.encounters.Length;
            float width = (1461f - (count-1)*13)/count;
            for (int i=0;i<count;i++)
            {
                int index = i;
                var marker = Catalog.Find(Run.encounters[i].id);
                string text = (i<Run.node?"Recorrido · ":"") + realm.places[i];
                ui.Button(foot,text,20+(width+13)*i,170,width,55,()=>
                {
                    sign = Math.Min(3,index);
                    Open(Overlay.Epitaph);
                },TypeColor(marker),i==Run.node,icon:"bandera");
            }
        }

        private string StoryLine(Species entry)
        {
            int beat = Run.beat;
            if (Run.throne) return Sovereign.throne[beat];
            return beat switch
            {
                0 => entry.dialogue[0],
                1 => entry.responses[Array.IndexOf(Catalog.sovereigns,Sovereign)],
                2 => entry.dialogue[1],
                3 => (Run.trust >= 2 ? "Te estoy dando la oportunidad de entenderlo. " : Run.trust < 0 ? "Voy a decirlo una sola vez. " : "") + entry.dialogue[2],
                _ => entry.obsession[beat-4]
            };
        }

        private string PlayerLine(string[] lines, int salt = 0) => lines[(Run.edition+Run.beat*3+salt)%lines.Length];

        private void StoryScreen()
        {
            var entry = Catalog.Find(Run.current.id);
            Color tint = TypeColor(entry);
            var art = ui.Panel(Root,53,68,523,689,tint);
            ui.Portrait(art,entry,Run.current.shiny,17,17,489);
            Label(art,entry.name,26,520,470,74,49,Bone,true);
            Label(art,Run.throne ? Sovereign.title : Details(entry,Run.current),Run.throne?27:72,598,410,53,28,tint);
            if (!Run.throne) ui.Icon(art,SexIcon(Run.current),27,608,34,tint);
            ui.Button(Root,"Equipo",53,776,523,60,()=>Open(Overlay.Team),tint,icon:"equipo");
            var right = ui.Panel(Root,604,68,939,768,tint);
            ui.Trama(right,21,19,896,216);
            Label(right,Run.throne ? "AUDIENCIA  /  EL TRONO" : "ENCUENTRO  /  " + Catalog.realms[Run.realm].subtitle.ToUpperInvariant(),30,18,874,45,25,tint,true);
            string narration = Run.throne ? Sovereign.doctrine : Run.current.obsessed && Run.beat >=4 ? "Bajó la voz. Tu decisión todavía puede cambiar el rumbo." :
                Elements.Triggers((Fear)Run.fear,entry) ? "Tu cuerpo reconoce el miedo antes de que puedas nombrarlo." : "El sendero estrecha la distancia entre ustedes.";
            Label(right,narration,30,69,880,72,28,Muted);
            bool choice = Run.beat >= expedition.StoryLength;
            var bubble = ui.Panel(right,30,151,875,300,tint);
            var tail = ui.Flat(bubble,-13,127,24,24,tint);
            tail.rectTransform.localRotation = Quaternion.Euler(0,0,45);
            Label(bubble,choice ? "TU DECISIÓN" : entry.name,24,19,820,39,23,tint,true);
            string words = choice ? (Run.throne ? "El soberano baja del estrado. Tu equipo espera a que des el primer paso." :
                "Confianza " + Signed(Run.trust) + "  ·  Dificultad " + Rules.RecruitDc(entry) + "\nElige qué estás dispuesto a prometer para seguir adelante.") : StoryLine(entry);
            Label(bubble,words,24,69,816,185,41);
            Label(right,choice ? (Run.throne ? "El combate decide quién sale del estrado." : "El trato queda grabado en la memoria de tu aliado.") :
                "Viñeta " + (Run.beat+1) + " / " + expedition.StoryLength,31,477,870,41,24,Muted);
            if (choice)
            {
                if (Run.throne)
                {
                    ui.Button(right,"Pelear por el trono",29,543,876,83,StartBattle,Wine,true,icon:"espada");
                    return;
                }
                var lines = new[] { Catalog.lines.persuade, Catalog.lines.deceive, Catalog.lines.threaten };
                for (int i=0;i<3;i++)
                {
                    int index = i;
                    ui.Button(right,Methods[i]+" · "+PlayerLine(lines[i],i),30+(i%2)*445,535+(i/2)*110,430,100,()=>ChooseRoll((RollKind)index),tint,icon:MethodIcons[i]);
                }
                ui.Button(right,"Pelear",475,645,430,100,StartBattle,Wine,icon:"espada");
                return;
            }
            var first = Run.beat >= 4 && !Run.throne ? Catalog.lines.obsession :
                Run.beat==0 && Elements.Triggers((Fear)Run.fear,entry) ? Catalog.lines.fear : Catalog.lines.warm;
            var answers = new[] { first, Catalog.lines.doubt, Catalog.lines.cold };
            for (int index=0;index<3;index++)
            {
                int trust = 1-index;
                ui.Button(right,PlayerLine(answers[index],index),30+index*296,558,284,162,()=>
                {
                    expedition.Answer(trust);
                    Save();
                    Draw();
                },tint,index==0);
            }
        }

        private void ChooseRoll(RollKind kind)
        {
            chosen = kind;
            Array.Clear(spend,0,spend.Length);
            Open(Overlay.Runes);
        }

        private void Runes()
        {
            var dc = chosen==RollKind.Escape ? Rules.EscapeDc[Run.realm] : Rules.RecruitDc(Catalog.Find(Run.current.id));
            var frame = Modal("Dado del destino", Methods[(int)chosen]+"   ·   CD "+dc,1050,577);
            for (int i=0;i<3;i++)
            {
                int index = i;
                Color tint = RuneColor(i);
                var group = ui.Panel(frame,34+i*330,140,312,222,tint);
                ui.Icon(group,"runa"+i,18,17,59,tint);
                Label(group,"+"+Rules.RuneValues[i],90,19,190,54,43,tint,true);
                Label(group,spend[i]+" elegidas   /   "+Run.bag[i]+" en bolsa",18,85,276,41,25,Muted);
                ui.Button(group,"−",18,145,115,55,()=>{ spend[index]--; Draw(); },tint,enabled:spend[i]>0);
                ui.Button(group,"+",163,145,129,55,()=>{ spend[index]++; Draw(); },tint,enabled:spend[i]<Run.bag[i]);
            }
            int total = spend.Select((count,index)=>count*Rules.RuneValues[index]).Sum();
            Label(frame,"Reliquias aplicadas  "+Signed(total),34,388,978,47,29,Gold);
            ui.Button(frame,"Lanzar d20",34,456,980,72,Cast,Gold,true,icon:MethodIcons[(int)chosen]);
        }

        private void Cast()
        {
            expedition.Cast(chosen,spend);
            Save();
            overlay = Overlay.None;
            rolled = false;
            busy = true;
            Draw();
            StartCoroutine(DiceSequence());
        }

        private IEnumerator DiceSequence()
        {
            audioDesk.Play("dado");
            yield return world.Spin(Run.roll.face);
            audioDesk.Play("sello", Run.roll.success?1.13f:.8f);
            busy = false;
            rolled = true;
            Draw();
        }

        private void RollScreen()
        {
            var roll = Run.roll;
            Head("DADO DEL DESTINO",Methods[(int)roll.kind],"Clase de dificultad   "+roll.dc,758);
            var frame = ui.Panel(Root,366,603,868,236,Gold);
            Label(frame,rolled ? (roll.success?"Pacto sellado":"El dado dicta sentencia") : "Veinte caras. Una salida.",23,14,820,62,45,Gold,true,TextAlignmentOptions.Center);
            Label(frame,rolled ? roll.face + " en el dado   " + Signed(roll.bonus) + " de reliquias   " + Signed(roll.trust) + " de confianza   =   " + roll.total :
                "Reliquias "+Signed(roll.bonus)+"   /   Confianza "+Signed(roll.trust),23,80,820,46,31,Bone,false,TextAlignmentOptions.Center);
            ui.Button(frame,"Continuar",34,151,800,62,()=>
            {
                bool escaped = roll.kind==RollKind.Escape;
                expedition.AcceptRoll();
                if (Run?.view==View.Battle) combatLine = EntryLine();
                if (Run == null) { overlay = Overlay.Title; onMenu = true; }
                Save();
                RecordNews();
                if (Run==null && escaped) SetToast("La travesía terminó. El reino espera otra caída.");
                Draw();
            },Gold,true,rolled);
        }

        private void StartBattle()
        {
            expedition.StartBattle();
            combatLine = EntryLine();
            Save();
            audioDesk.Play(Run.current.shiny?"brillo":"paso");
            Draw();
        }

        private string EntryLine()
        {
            var creature = expedition.Ally;
            var name = Catalog.Find(creature.id).name;
            string memory = creature.recruited switch
            {
                Recruitment.Persuasion => "Me preguntaste qué quería. Sigo aquí por mi respuesta.",
                Recruitment.Deception => "Todavía recuerdo las palabras que usaste contra mí.",
                Recruitment.Intimidation => "Cada vez que me llamas vuelvo a oír la amenaza.",
                Recruitment.Battle => "Recuerdo dónde me diste el último golpe.",
                _ => "El primer pacto sigue en pie. Dime dónde hago falta."
            };
            if (creature.obsessed) memory += " Cuando todo calle, quiero que busques mi voz primero.";
            return name+" · "+memory;
        }

        private void BattleScreen()
        {
            var fight = Run.duel;
            var member = expedition.Ally;
            var entry = Catalog.Find(member.id);
            var foe = Catalog.Find(Run.current.id);
            var own = ui.Panel(Root,44,39,631,161,TypeColor(entry));
            var hostile = ui.Panel(Root,922,39,631,161,TypeColor(foe));
            Fighter(own,member,entry,fight.Active,fight.max[fight.slot],false);
            Fighter(hostile,Run.current,foe,fight.enemy,fight.enemyMax,true);
            if (Run.losses>0)
            {
                ui.Icon(Root,"calavera",749,60,48,Wine);
                Label(Root,"Intento "+Math.Min(3,Run.losses+1)+"/3",702,111,191,43,25,Wine,false,TextAlignmentOptions.Center);
            }
            var basePanel = ui.Panel(Root,45,597,1509,248,Accent,.95f);
            Label(basePanel,combatLine??EntryLine(),23,7,1451,63,32);
            Label(basePanel,"Movimientos   ·   Equipo "+(fight.slot+1)+"/"+fight.health.Length,22,72,1454,32,24,Muted);
            for (int i=0;i<4;i++)
            {
                int move = entry.moves[i];
                var tint = Interface.Hex(Elements.Colors[move]);
                float effect = Elements.Effect(move,foe);
                string rate = effect==1 ? Elements.Names[move] : effect.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+"×";
                ui.Button(basePanel,Elements.Moves[move]+"\n"+rate,22+i*369,117,353,101,()=>
                {
                    if (!busy) StartCoroutine(Turn(move));
                },tint,false,!busy && Run.view==View.Battle,"tipo"+move);
            }
            if (Run.current.shiny)
            {
                ui.Icon(Root,"estrella",1462,224,41,Gold);
                Label(Root,"Destello",1369,264,159,35,23,Gold,false,TextAlignmentOptions.Center);
            }
        }

        private void Fighter(Transform panel, Creature creature, Species entry, int hp, int max, bool enemy)
        {
            ui.Portrait(panel,entry,creature.shiny,14,16,124);
            Label(panel,entry.name,155,11,461,51,37,Bone,true);
            ui.Icon(panel,SexIcon(creature),155,62,25,TypeColor(entry));
            Label(panel,Details(entry,creature),189,63,421,28,22,Muted);
            ui.Flat(panel,155,106,454,10,Interface.Hex("493647"));
            var gauge = ui.Flat(panel,155,106,454f*hp/max,10,enemy?Wine:Interface.Hex("8FD6A6"));
            if (enemy) enemyGauge = gauge;
            else allyGauge = gauge;
            if (enemy)
                Label(panel,hp+" / "+max+" PV",155,118,442,28,22);
            else
            {
                ui.Flat(panel,155,125,228,6,Interface.Hex("463A3D"));
                ui.Flat(panel,155,125,228*creature.xp/100f,6,Gold);
                Label(panel,hp+" / "+max+" PV     "+creature.xp+" / 100 XP",154,132,453,25,20);
            }
        }

        private IEnumerator Turn(int move)
        {
            busy = true;
            Run.pendingMove = move;
            Save();
            var duel = Run.duel;
            int previousEnemy = duel.enemy;
            var strike = expedition.Attack(move,false);
            combatLine = Describe(strike,move,false);
            Draw();
            enemyGauge.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,454f*previousEnemy/duel.enemyMax);
            yield return world.AnimateStrike(move,false,strike.impact==Impact.Critical);
            audioDesk.Play("golpe",strike.impact==Impact.Critical?.77f:1);
            yield return Drain(enemyGauge,454f*previousEnemy/duel.enemyMax,454f*duel.enemy/duel.enemyMax);
            if (duel.enemy==0)
            {
                Run.pendingMove = -1;
                expedition.Win();
                FinishTurn();
                yield break;
            }
            yield return new WaitForSecondsRealtime(.28f);
            int enemyMove = Rules.BestMove(Catalog.Find(Run.current.id),Catalog.Find(expedition.Ally.id));
            int before = duel.Active, slot = duel.slot;
            strike = expedition.Attack(enemyMove,true);
            combatLine = Describe(strike,enemyMove,true);
            Draw();
            allyGauge.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,454f*before/duel.max[slot]);
            yield return world.AnimateStrike(enemyMove,true,strike.fear || strike.impact==Impact.Critical);
            audioDesk.Play("golpe",strike.fear?.65f:1);
            yield return Drain(allyGauge,454f*before/duel.max[slot],454f*duel.Active/duel.max[slot]);
            yield return new WaitForSecondsRealtime(.35f);
            Run.pendingMove = -1;
            duel.rounds++;
            if (duel.Lost) expedition.Lose();
            else
            {
                duel.Advance();
                if (duel.slot!=slot) combatLine = EntryLine();
            }
            FinishTurn();
        }

        private void FinishTurn()
        {
            busy = false;
            Save();
            RecordNews();
            Draw();
        }

        private static IEnumerator Drain(Image bar, float from, float to)
        {
            for (float time=0;time<1;time+=Time.unscaledDeltaTime*5)
            {
                bar.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,Mathf.Lerp(from,to,time));
                yield return null;
            }
            bar.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,to);
        }

        private static string Describe(Strike strike, int move, bool enemy)
        {
            string impact = strike.impact switch { Impact.Miss => "¡FALLO!", Impact.Graze => "ROCE", Impact.Critical => "¡CRAC! IMPACTO MÁXIMO", _ => "IMPACTO" };
            if (strike.type==0) impact = "INMUNE";
            return (enemy?"Rival: ":"")+impact+" · "+Elements.Moves[move]+" · "+strike.damage+" de daño"+
                (strike.fear?"   |   ¡Fobia activada! +10 % daño recibido":"");
        }

        private void DefeatScreen()
        {
            var frame = Modal("El equipo ha caído",Run.throne?"Caídas ante el Rey Demonio  "+Run.losses+" / 3":"Aún puedes intentar huir.",1060,574,false);
            var foe = Catalog.Find(Run.current.id);
            ui.Portrait(frame,foe,Run.current.shiny,33,130,207);
            Label(frame,foe.name,266,124,756,60,40,TypeColor(foe),true);
            string line = Run.throne ? Sovereign.defeat : foe.defeat[(Run.edition+Run.node)%foe.defeat.Length];
            Label(frame,"«"+line+"»",264,192,745,181,38);
            if (Run.throne)
                ui.Button(frame,Run.losses==3?"Cerrar la travesía":"Volver al mapa",34,407,990,77,()=>
                {
                    expedition.AcceptThroneDefeat();
                    if (Run==null) { overlay = Overlay.Title; onMenu = true; }
                    FinishTurn();
                },Wine,true,icon:"calavera");
            else
                ui.Button(frame,"Lanzar d20 para huir   ·   CD "+Rules.EscapeDc[Run.realm],34,407,990,77,()=>ChooseRoll(RollKind.Escape),Wine,true,icon:"volver");
        }

        private void VictoryScreen()
        {
            var frame = Modal("El trono está vacío",Sovereign.title+"  /  Capítulo desbloqueado",1110,613,false);
            var foe = Catalog.Find(Run.ruler);
            ui.Portrait(frame,foe,Run.current.shiny,35,133,251);
            Label(frame,foe.name,319,135,756,71,53,TypeColor(foe),true);
            Label(frame,Sovereign.victory,318,225,750,144,40);
            ui.Button(frame,"Abrir el Libro de Crónicas Prohibidas",35,404,1040,71,()=>
            {
                selectedChronicle = Array.IndexOf(Catalog.sovereigns,Sovereign);
                Open(Overlay.Chronicles);
            },Gold,true,icon:"libro");
            ui.Button(frame,"Volver al comienzo",35,489,1040,65,()=>
            {
                expedition.EndVictory();
                Save();
                Open(Overlay.Title);
            },Gold,icon:"volver");
        }

        private RectTransform Modal(string title, string sub, float w = 1464, float h = 792, bool close = true)
        {
            var veil = ui.Flat(Root,0,0,Interface.Width,Interface.Height,new Color(.04f,.033f,.067f,.78f));
            veil.raycastTarget = true;
            var box = ui.Panel(Root,(1600-w)/2,(900-h)/2,w,h,Accent);
            Label(box,title,33,20,w-(close?273:66),68,51,Bone,true);
            Label(box,sub,33,88,w-68,38,27,Muted);
            if (close) ui.Button(box,"Volver",w-180,29,146,57,Back,Accent,icon:"volver");
            return box;
        }

        private void Epitaph()
        {
            var realm = Catalog.realms[Run.realm];
            var frame = Modal("Epitafio del sendero",realm.places[Math.Min(sign,realm.places.Length-1)],1002,468);
            ui.Icon(frame,"libro",35,157,86,Accent);
            int text = (Run.realm + sign) % Sovereign.epitaphs.Length;
            Label(frame,"«"+Sovereign.epitaphs[text]+"»",147,146,812,254,40);
        }

        private void Team()
        {
            var frame = Modal("Equipo y reserva","Toca para cambiar el orden de entrada. El equipo admite tres integrantes.");
            ShowGrid(frame,Run.reserve.Count,6,(card,i)=>
            {
                var member = Run.reserve[i];
                var entry = Catalog.Find(member.id);
                Card(card,entry,member);
                int slot = Run.active.IndexOf(i);
                bool canSelect = Run.view==View.Map || Run.view==View.Story;
                ui.Button(card,slot>=0?"Activo · posición "+(slot+1):"Añadir al equipo",11,216,428,43,()=>
                {
                    expedition.ToggleTeam(i);
                    Save();
                    Draw();
                },TypeColor(entry),slot>=0,canSelect,"equipo");
            },true);
        }

        private void Bestiary()
        {
            var frame = Modal("Bestiario de vestigios",expedition.Record.seen.Count+" / "+Catalog.species.Length+" registrados");
            ShowGrid(frame,Catalog.species.Length,12,(card,i)=>
            {
                var entry = Catalog.species[i];
                var seen = expedition.Record.seen.Contains(entry.id);
                if (!seen)
                {
                    ui.Icon(card,"cerrado",79,32,68,Muted);
                    Label(card,"Entrada sin registrar",9,108,207,64,23,Muted,false,TextAlignmentOptions.Center);
                    return;
                }
                ui.Portrait(card,entry,false,51,9,128);
                Label(card,entry.name,9,142,208,63,26,Bone,true,TextAlignmentOptions.Center);
                Label(card,Elements.Names[entry.primary]+" · Etapa "+entry.stage,9,207,208,43,22,TypeColor(entry),false,TextAlignmentOptions.Center);
            },false);
        }

        private void ShowGrid(Transform parent, int count, int perPage, Action<RectTransform,int> fill, bool team)
        {
            int columns = team?3:6;
            int pages = Math.Max(1,(count+perPage-1)/perPage);
            page = Mathf.Clamp(page,0,pages-1);
            int first = page*perPage;
            for (int local=0;local<perPage && first+local<count;local++)
            {
                float width=team?450:225, height=team?348:260;
                float y = team ? 140+local/columns*278 : 146+local/columns*272;
                if (team) height = 264;
                var card = ui.Panel(parent,32+local%columns*(width+(team?24:10)),y,width,height,Accent);
                fill(card,first+local);
            }
            ui.Button(parent,"Anterior",34,708,240,57,()=>{page--; Draw();},Accent,enabled:page>0);
            Label(parent,(page+1)+" / "+pages,301,707,858,59,30,Muted,false,TextAlignmentOptions.Center);
            ui.Button(parent,"Siguiente",1190,708,240,57,()=>{page++; Draw();},Accent,enabled:page+1<pages);
        }

        private void Card(Transform parent, Species entry, Creature member)
        {
            ui.Portrait(parent,entry,member.shiny,12,16,137);
            Label(parent,entry.name,162,12,275,72,33,Bone,true);
            Label(parent,Details(entry,member),162,82,275,51,21,TypeColor(entry));
            Label(parent,member.xp+" XP · ATQ "+Mathf.RoundToInt(entry.atk*Mathf.Pow(1.02f,member.attackBoost))+" · DEF "+Mathf.RoundToInt(entry.def*Mathf.Pow(1.02f,member.defenseBoost)),162,141,275,42,23);
            Label(parent,"Vínculo: "+RecruitmentName(member.recruited),12,181,426,31,24,Muted);
            ui.Flat(parent,13,177,422,4,Interface.Hex("4A404A"));
            ui.Flat(parent,13,177,422*member.xp/100f,4,Gold);
        }

        private void Chronicles()
        {
            var frame = Modal("Libro de Crónicas Prohibidas",expedition.Record.chronicles.Count+" / 10 capítulos desbloqueados");
            for (int i=0;i<Catalog.sovereigns.Length;i++)
            {
                int choice = i;
                var ruler = Catalog.sovereigns[i];
                var known = expedition.Record.chronicles.Contains(ruler.id);
                var entry = Catalog.Find(ruler.id);
                string label = known ? entry.name : "Capítulo "+(i+1);
                ui.Button(frame,label,36,144+i*59,366,53,()=>{selectedChronicle=choice;Draw();},known?TypeColor(entry):Muted,selectedChronicle==i,icon:known?"libro":"cerrado");
            }
            var current = Catalog.sovereigns[selectedChronicle];
            if (!expedition.Record.chronicles.Contains(current.id))
            {
                ui.Icon(frame,"cerrado",820,240,124,Gold);
                Label(frame,"Capítulo sellado",466,396,935,67,47,Bone,true,TextAlignmentOptions.Center);
                Label(frame,"Vence al soberano de este capítulo para abrirlo.",466,493,935,91,30,Muted,false,TextAlignmentOptions.Center);
                return;
            }
            var species = Catalog.Find(current.id);
            ui.Portrait(frame,species,false,467,166,222);
            Label(frame,species.name,724,166,668,73,57,TypeColor(species),true);
            Label(frame,current.title,725,253,663,77,37,Muted);
            Label(frame,current.chronicle,470,410,891,237,41);
        }

        private void Badges()
        {
            var frame = Modal("Insignias","Logros que se conservan entre travesías.");
            if (expedition.Record.achievements.Count==0) Label(frame,"Las insignias aparecerán a medida que avances.",36,181,1378,92,41);
            for (int i=0;i<expedition.Record.achievements.Count;i++)
            {
                var card = ui.Panel(frame,35+i%2*700,161+i/2*125,666,98,Gold);
                ui.Icon(card,"logro",25,18,62,Gold);
                Label(card,expedition.Record.achievements[i],111,13,528,69,36,Bone,true);
            }
        }

        private void Settings()
        {
            var frame = Modal("Ajustes","Tu progreso se guarda a lo largo de la travesía.",1060,672);
            Label(frame,"Música",35,163,251,66,39);
            Label(frame,"Efectos",35,254,251,66,39);
            ui.Slider(frame,326,170,639,62,expedition.Record.music,v=>{expedition.Record.music=v;audioDesk.Mix(expedition.Record);Save();});
            ui.Slider(frame,326,261,639,62,expedition.Record.effects,v=>{expedition.Record.effects=v;audioDesk.Mix(expedition.Record);Save();});
            ui.Button(frame,"Volver al menú principal",35,363,990,70,()=>Open(Overlay.Title),Gold,icon:"volver");
            ui.Button(frame,"Comenzar otra travesía",35,456,990,70,()=>Open(Run==null?Overlay.None:Overlay.Reset),Wine,enabled:Run!=null,icon:"calavera");
        }

        private void RecordNews()
        {
            if (expedition.Notices.Count==0 && expedition.Changes.Count==0) return;
            var member = expedition.Changes.LastOrDefault();
            string line = string.Join("   ·   ",expedition.Notices);
            if (member!=null) line = Catalog.Find(member.id).name + (line.Length>0?"   ·   "+line:" se ha unido a tu registro");
            SetToast(line,member);
            expedition.Notices.Clear();
            expedition.Changes.Clear();
        }

        private void SetToast(string value, Creature creature = null)
        {
            toast = value;
            toastCreature = creature;
            audioDesk.Play("sello");
            if (clearingToast!=null) StopCoroutine(clearingToast);
            clearingToast = StartCoroutine(ClearToast());
        }

        private IEnumerator ClearToast()
        {
            yield return new WaitForSecondsRealtime(4.1f);
            toast = null;
            toastCreature = null;
            if (toastPanel != null) Destroy(toastPanel.gameObject);
        }

        private void ShowToast()
        {
            if (string.IsNullOrEmpty(toast)) return;
            toastPanel = ui.Panel(Root,811,204,740,109,Gold);
            int rune = toast.Contains("+5")?2:toast.Contains("+2")?1:toast.Contains("+1")?0:-1;
            int offset = 20;
            if (rune>=0)
            {
                ui.Icon(toastPanel,"runa"+rune,offset,28,49,RuneColor(rune));
                offset+=59;
            }
            if (toastCreature!=null)
            {
                ui.Portrait(toastPanel,Catalog.Find(toastCreature.id),toastCreature.shiny,offset,12,83);
                offset+=95;
            }
            else if (rune<0)
            {
                ui.Icon(toastPanel,"logro",offset,29,49,Gold);
                offset+=59;
            }
            Label(toastPanel,toast,offset,13,717-offset,83,25);
            StartCoroutine(SlideToast(toastPanel));
        }

        private static IEnumerator SlideToast(Transform panel)
        {
            var at = panel.localPosition;
            for (float t=0;t<1 && panel!=null;t+=Time.unscaledDeltaTime*5)
            {
                panel.localPosition = at+Vector3.right*(1-t)*(1-t)*104;
                yield return null;
            }
            if (panel!=null) panel.localPosition=at;
        }

        private static string Details(Species entry, Creature creature)
        {
            var sex = (Sex)creature.sex;
            return Elements.Names[entry.primary]+" / "+Elements.Names[entry.secondary]+"   ·   "+
                (sex==Sex.Female?"Hembra":sex==Sex.Male?"Macho":"Sin género")+(creature.shiny?"   ·   Singular":"");
        }

        private static string RecruitmentName(Recruitment method) => method switch
        {
            Recruitment.Oath=>"Pacto inicial", Recruitment.Persuasion=>"Persuasión", Recruitment.Deception=>"Engaño", Recruitment.Intimidation=>"Intimidación", _=>"Victoria"
        };

        private static string SexIcon(Creature creature) => creature.sex==(int)Sex.Female?"hembra":creature.sex==(int)Sex.Male?"macho":"neutro";
        private static string Signed(int number) => number>=0?"+"+number:number.ToString();
        private static Color TypeColor(Species entry) => Interface.Hex(Elements.Colors[entry.primary]);
        private static Color RuneColor(int index) => Interface.Hex(index==0?"D69771":index==1?"C1D6E2":"F0CD75");
    }
}
