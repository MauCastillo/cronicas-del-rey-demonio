"""Build the offline catalog, portraits and original audio. Python 3 and Pillow."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter, ImageFont
import colorsys
import json
import math
import random
import struct
import unicodedata
import wave

ROOT = Path(__file__).resolve().parents[1]
TOOLS = ROOT / "Tools"
RES = ROOT / "Assets/_Project/Resources"
COLORS = "c5bba9 f28456 5ebdee f1cf63 8ec77e 9edce7 e58a85 d692df d4a976 bfc4fb ff9dc0 bbce72 c4ac79 ba9bef a894ff a392b0 a9cbd1 edaccf".split()
REALMS = [
    ("Reino Escondido en las Profundidades", "Costas de Salmuera", "5DBADA", [2], ["Muelles sin regreso", "Calzada de las boyas", "Farallón de nácar", "Esclusa de los nombres"]),
    ("Bosque de los Susurros Marchitos", "El vivero de los ausentes", "92BC78", [4, 11, 7, 13], ["Huerta comunal", "Casa del polen", "Botica de los juncos", "Capilla de corteza"]),
    ("Páramo de Escarcha Silenciosa", "El corredor de la Cornisa", "B3DFEF", [5, 12, 8, 3, 9], ["Posta de las mantas", "Puente de morrena", "Torres del alambre", "Refugio del deshielo"]),
    ("Ciudadela de Ceniza y Obsidiana", "El reino de los que cobran", "E98D70", [1, 15, 10, 14, 16, 6, 17], ["Hornos de la viuda", "Galería de los remaches", "Calabozo del estrado", "Umbral de obsidiana", "Trono del Rey Demonio"]),
]
TEMPER = {
    1: ("Arrímate al fuego. Dime qué parte te vas a quedar cuando lo demás arda.", "Me quedan brasas para otra ronda. A ti te queda el humo."),
    2: ("Te escucho. Deja que baje el agua antes de contestar.", "Nunca debiste venir. La marea ya te tomó la medida."),
    3: ("Habla deprisa. En la pausa entre dos chispas se me cuela una voz.", "Cierra el circuito. Tu camino termina aquí."),
    4: ("Hay raíces que han aprendido a crecer después de perder el suelo.", "Tus botas trajeron tierra de otro mundo. Aquí se queda."),
    5: ("Lo que digas se va a oír contra el hielo durante mucho tiempo.", "Se te ha apagado el vaho. Debiste quedarte al otro lado."),
    7: ("Primero prueba lo que dices. Alguien puede acabar tragándoselo.", "Reconozco ese color. Es el final de quien viene de demasiado lejos."),
    8: ("Pisa cerca. Quiero saber cuánto pesas cuando digas la verdad.", "Te equivocaste de suelo. Ahora te cubre."),
    10: ("Has pensado la respuesta dos veces. Voy a escuchar la tercera.", "Vi el final cuando llegaste. Todavía elegiste venir."),
    11: ("Me pongo nervioso cuando alguien se mueve sin hacer ruido.", "Al nido no le interesa de dónde venías. Ya has dejado de moverte."),
    12: ("El peso de una promesa se conoce cuando te cae encima.", "Tu paso pesaba demasiado para este puente."),
    13: ("Si oyes tu nombre detrás de ti, deja que termine de decirlo.", "Otro nombre para el muro. Nunca debiste cruzar el umbral."),
    14: ("Desde esta altura parece fácil volver. Mira bien dónde pisas.", "Desde aquí arriba te ves del mismo tamaño que cualquiera que no vuelve."),
    15: ("Sé lo que cuesta una buena coartada. Empieza por la tuya.", "En cuanto llegaste empezaron a cavar. La tierra es para ti."),
}
PLAYER = {
    "warm": ["Puedo quedarme un poco. Sigue.", "Quiero saber a quién buscabas.", "Si quieres volver a ese lugar, iré contigo.", "Te creo. ¿Quién más lo vio?", "Puedes contarlo con tus propias palabras.", "Vamos a hablar donde se oiga tu voz.", "Recuerdo a alguien que esperaba lo mismo.", "Todavía queda tiempo para escuchar.", "Dime cómo era antes.", "No voy a interrumpirte."],
    "cold": ["Todos traen una deuda a este camino.", "Guarda lo que piensas cobrarme.", "He enterrado promesas mejores.", "Tu culpa puede viajar sola.", "Cada testigo tiene su precio.", "Acaba antes de que cambie el viento.", "Aprendí hace tiempo a cerrar esa puerta.", "Dime qué esperas sacar de esto.", "Ya sé cómo termina una plegaria.", "Ahorra fuerzas para lo que viene."],
    "doubt": ["¿Qué recuerdas del primer día?", "¿Le tocó a todo el mundo por igual?", "¿Quién llevaba la cuenta?", "¿Había otra salida?", "¿Qué te pidieron a cambio?", "¿A quién le convino?", "¿Viste lo mismo que los demás?", "¿Dónde guardaron la prueba?", "¿Cuándo empezaron a callarse?", "¿Era tuyo ese juramento?"],
    "persuade": ["Podemos salir de aquí juntos.", "Elige a quién quieres defender.", "Ayúdame a abrir esa puerta.", "Ven conmigo y decide sobre la marcha.", "Tu juramento tiene un lugar en mi camino.", "Demos a los demás tiempo para volver.", "Me hace falta alguien que recuerde tu historia.", "Te cubriré mientras das el primer paso.", "Quiero un compañero que pueda decirme que me equivoqué.", "Podemos llevar tu testimonio hasta el trono."],
    "deceive": ["He visto tu nombre en la lista de indultos.", "El puente quedará libre al anochecer.", "Vengo de parte de quien firmó aquella orden.", "Me esperan al otro lado con provisiones para dos.", "Tu nombre ya llegó al puesto de guardia.", "Aseguré un salvoconducto para los dos.", "El último testigo sigue vivo.", "Conozco una salida que han dejado sin vigilancia.", "Me llegó una carta de los tuyos.", "Hay una recompensa a tu nombre."],
    "threaten": ["Aparta los ojos y escucha mis pasos.", "Elige de qué lado quedas cuando abra la puerta.", "Puedo llevarme algo que te importe.", "Mira dónde pongo la mano.", "Tienes una respiración para decidir.", "Piensa qué creerá el próximo testigo.", "Sé dónde fue a parar tu última llave.", "Te dejo decidir cómo vamos a cruzar.", "Di en voz alta a quién llamas si caes.", "El camino va a abrirse de todos modos."],
    "fear": ["Dame tiempo para respirar.", "Sé de dónde viene esta sensación.", "Voy a bajar las manos. Despacio.", "Ya crucé una habitación así.", "Puedo oírte desde aquí.", "No te acerques sin hablar.", "Necesito mirar un punto fijo.", "Voy a esperar a que pase el temblor.", "Hoy mi voz va a salir de todos modos.", "Dame una distancia que pueda medir."],
    "obsession": ["Camina a mi lado. Deja el sendero libre.", "Puedes querer algo y dejarlo respirar.", "Que me recuerdes no te convierte en mi dueño.", "Mírame cuando te pida espacio.", "Lo que decida al volver será asunto mío.", "Quedarse también exige saber marcharse.", "Quiero que conserves tu propio nombre.", "Te escucharé desde aquí.", "Si vienes, conservarás tu parte del camino.", "Dime qué harías si soy yo quien se va."],
}
STANCE = [
    "Lo aprendí cuando {wound}. Todavía me oigo diciéndolo al despertar.",
    "Cada vez que vuelvo a {work}, recuerdo quién apostó a que nunca tendría que hacerlo otra vez.",
    "La próxima vez que alguien pregunte por mí, dile que me viste dispuesto a {vow}.",
]
OPENERS = [
    ("Me ganaba la cena intentando {work}. Luego {wound}.", "Hay días en que todavía despierto pensando que me mandarán a {work}. Te juro que {wound}.", "Antes del trono bastaba con saber {work}. Puedo fijar el final de esa época en una frase: {wound}."),
    ("Vengo de un sitio donde {wound}. Yo aún intentaba {work}.", "Se acabó mi oficio el día en que {wound}. Para entonces llevaba años intentando {work}.", "Me acusan de olvidar los oficios pequeños. Presté juramento para {work} y me tocó ver cómo {wound}."),
    ("Quise {work}, como me habían enseñado. Nadie me enseñó qué hacer cuando {wound}.", "Varios testigos podrían decirte que vi cómo {wound}. Búscalos donde solíamos {work}.", "Cada cual trae su oficio a cuestas. El mío era {work}. La última parte del pago llegó cuando {wound}."),
    ("Antes de perder mi casa podía {work}. Después {wound}.", "Mi memoria empieza en un minuto preciso: {wound}. Un minuto antes aún podía {work}.", "La gente me pregunta por qué sigo intentando {work}. La respuesta está en el día en que {wound}."),
    ("Pensé que podría {work} hasta envejecer. Hay gente que ni llegó a enterarse de que {wound}.", "Hay que quedarse cerca para saber cuándo {wound}. Yo estaba intentando {work}.", "En el juicio declaré que {wound}. El secretario escribió que me dedicaba a {work}."),
]
TURN = [
    "La primera vez que vi a {ruler}, {scar}. Todavía me pregunto cómo habría cambiado lo nuestro si alguien hubiese podido {work}.",
    "Tras el decreto de {ruler} corrió esto de boca en boca: {scar}. En mi casa lo contábamos bajito, desde que {wound}.",
    "Me llega cada tanto el parte de {ruler}. La última vez decía que {scar}. Lo guardé para recordar por qué elegí {vow}.",
    "Tengo una versión mejor que la del pregón. {ruler} {scar}. Cuando me pregunten por qué pienso {vow}, recuérdame usar ese nombre.",
    "La versión de palacio omite algo: {ruler} {scar}. Ya habían aprendido a callar cuando {wound}.",
]
CLOSE = [
    "Puedo hacer una cosa todavía: {vow}. Si vas por mi camino, vas a oírme recordarlo.",
    "Le he puesto un nombre a lo que espero de mañana. Quiero {vow}.",
    "Cuando salgas de este paso tendrás que elegir a quién creer. Yo ya elegí {vow}.",
    "A veces ensayo en voz alta mi último deseo: {vow}. Dime que lo oíste bien.",
    "Si cierran este camino, voy a seguir intentando {vow}. Aguanta mi voz un momento.",
]

def index_species():
    rows = [line.split("|") for line in (TOOLS / "linajes.txt").read_text().splitlines() if not line.startswith("#") and line]
    rows = [row for i, row in enumerate(rows) if i % 9 != 8 or i // 9 in (0, 2)]
    bosses = json.loads((TOOLS / "sovereigns.json").read_text())
    species = []
    starters = []
    for i, (primary, secondary, shape, names, work, wound, vow) in enumerate(rows):
        a, b = int(primary), int(secondary)
        info = {"work": work, "wound": wound, "vow": vow}
        previous = len(species)
        seen_moves = list(dict.fromkeys((a, b, (i * 7 + 6) % 18, 0, (i * 5 + 4) % 18, 16, 10, 12)))[:4]
        for j, name in enumerate(names.split(",")):
            k = previous + j
            key = f"vestigio-{k + 1:03}"
            mode = (i + j) % len(OPENERS)
            mood, lines = TEMPER.get(a, ("Da un paso. Ahí puedo verte la cara.", "Soltaste el camino. Ahora nadie irá a esperarte."))
            if i in (0, 9, 17) and j == 0:
                starters.append(key)
            species.append(dict(id=key, name=name, model=shape + "/" + key, portrait=str(k), archetype=shape, note=f"Antiguo oficio: {work}.",
                stage=j + 1, hp=78 + j*11 + (i*13)%24, atk=27+j*5+(i*7)%14, def_=25+j*5+(i*11)%16, primary=a, secondary=b,
                sex=0 if i % 12 else (i // 12) % 3 + 1, moves=seen_moves, next=f"vestigio-{k + 2:03}" if j < 2 else "",
                mortal=a in (13, 15) or b in (13,15) or (a == 7 and i % 3 == 0),
                dialogue=[OPENERS[mode][j].format(**info), mood+" "+STANCE[j].format(**info), CLOSE[(i+j*2)%len(CLOSE)].format(**info)],
                responses=[TURN[(i+j+r*2)%len(TURN)].format(ruler=boss["name"],scar=boss["scar"],**info) for r,boss in enumerate(bosses)],
                defeat=[f"{lines} Me queda por {vow}.", f"Pensé que te daría tiempo a {work}. Nunca debiste venir.", f"Vuelve al sitio del que saliste. Aquí aprendimos lo que pasa cuando {wound}."],
                obsession=[f"Podría {work} hasta que aprendas a reconocer mis pasos.", f"Si dejas mi puerta abierta, me quedaré cerca hasta que me pidas que vuelva.", f"El día en que {wound}, eché de menos a alguien que ni conocía.", f"Vamos a {vow}. Después dime si todavía recuerdas mi nombre."]))
    for boss in bosses:
        key = boss["id"]
        species.append(dict(id=key, name=boss["name"], model=boss["archetype"]+"/"+key, portrait=str(len(species)), archetype=boss["archetype"], note=boss["title"], stage=3,
            hp=119, atk=47, def_=46, primary=boss["type"], secondary=boss["off"], sex=boss["sex"], moves=list(dict.fromkeys([boss["type"],boss["off"],0,7,11,12]))[:4],
            next="", mortal=boss["type"] in (13,15), dialogue=boss["throne"][:3],
            responses=[f"{boss['name']} escribió cómo juzgaría al trono rival. {r['doctrine']}" for r in bosses],
            defeat=[boss["defeat"]], obsession=boss["throne"][:4]))
    for entry in species:
        entry["def"] = entry.pop("def_")
    assert len(species) == 280 and len(starters) == 3
    return dict(species=species, sovereigns=bosses, realms=[dict(name=a,subtitle=b,color=c,types=d,places=e) for a,b,c,d,e in REALMS], starters=starters, lines=PLAYER)

def mix(a, b, t):
    return tuple(int(u+(v-u)*t) for u,v in zip(a,b))

def rgb(code):
    return tuple(bytes.fromhex(code))

def portrait(entry, shiny):
    i = int(entry["portrait"])
    rnd = random.Random(i * 107 + 43)
    size = 256
    canvas = Image.new("RGB", (size, size))
    d = ImageDraw.Draw(canvas)
    base = rgb(COLORS[entry["primary"]])
    accent = rgb(COLORS[entry["secondary"]])
    if shiny:
        h,s,v = colorsys.rgb_to_hsv(*(x/255 for x in base))
        base = tuple(int(x*255) for x in colorsys.hsv_to_rgb((h+.51)%1,.57,1))
        accent = (246,207,130)
    ink = (12,15,21)
    for y in range(size):
        d.line((0,y,size,y),mix(ink,base,.09 + (1-y/size)*.23))
    d.ellipse((43,24,213,194),outline=mix(ink,base,.43),width=1)
    d.ellipse((64,45,192,173),outline=mix(ink,base,.22),width=1)
    for _ in range(53):
        x,y = rnd.randrange(10,246), rnd.randrange(8,218)
        r = rnd.choice((1,1,2))
        d.ellipse((x,y,x+r,y+r), fill=mix(ink,base,rnd.uniform(.26,.68)))
    d.ellipse((43,211,214,237), fill=mix(ink,base,.08))
    d.ellipse((55,214,202,231),outline=mix(ink,base,.42),width=2)
    paint = [mix(ink,base,t) for t in (.22,.39,.64,.85,1)]
    shape = entry["archetype"]
    stage = entry["stage"]
    angle = rnd.randrange(6,21)
    def poly(points, fill, edge=None):
        d.polygon(points,fill=fill,outline=edge if edge else ink,width=2)
    def stone(x,y,w,h,n):
        poly([(x-w,y),(x-w*.45,y-h),(x+w*.54,y-h*.83),(x+w,y+h*.3),(x+w*.35,y+h),(x-w*.6,y+h*.72)],paint[n])
        poly([(x,y),(x-w*.45,y-h),(x+w*.54,y-h*.83),(x+w,y+h*.3)],paint[min(n+1,4)])
        poly([(x,y),(x+w,y+h*.3),(x+w*.35,y+h),(x-w*.6,y+h*.72)],paint[max(0,n-1)])
    if shape in ("ray","moth"):
        for j in range(1 if shape == "ray" else 2):
            for sign in (-1,1):
                lift = j * 47
                tip = 91 + rnd.randrange(7)
                poly([(128,117+lift),(128+sign*42,81+lift),(128+sign*tip,49+lift),(128+sign*62,126+lift),(128+sign*28,164+lift)],paint[2])
                poly([(128,117+lift),(128+sign*tip,49+lift),(128+sign*56,101+lift),(128+sign*28,164+lift)],paint[3])
                poly([(128+sign*33,119+lift),(128+sign*tip,49+lift),(128+sign*62,126+lift)],accent)
        stone(128,154,30 if shape=="moth" else 46,51,2)
        stone(128,118,30,28,3)
    if shape in ("beast","sentinel"):
        for a in (-1,1):
            x = 128 + a*53
            stone(x,154-angle,26,49,1)
            stone(x+3*a,197,18,26,2)
            poly([(x,122),(x+a*22,113),(x+a*14,71-stage*8)],paint[3])
        stone(128,154,53,52,2)
        stone(128,110-angle,39,32,3)
    if shape == "tree":
        for side in (-1,1):
            for j in range(2+stage):
                x = 128+side*(21+j*14)
                y = 109+j*11
                poly([(125,160),(x,y),(x+side*5,y-38),(x+side*11,y+2),(139,183)],paint[j%3+1])
                stone(x,y-33,15+j,15+j,3)
        stone(128,161,32,53,2)
        stone(128,110,38,36,3)
    if shape == "orb":
        for j in range(9):
            angle = j * math.tau/9+stage*.4
            x,y = 128 + 75*math.cos(angle), 129+63*math.sin(angle)
            stone(x,y,9+stage*2,11+stage*3,2+(j%2))
        stone(128,128,48+stage*4,64,3)
        poly([(128,145),(152,172),(129,206),(114,177)],accent)
    for x in (116,140):
        poly([(x-9,113-angle/3),(x+11,109-angle/3),(x+4,119-angle/3)],ink)
        d.line((x-5,113-angle/3,x+5,111-angle/3),fill=mix(accent,(255,244,206),.48),width=2)
    for j in range(stage):
        x = 128 + (j-(stage-1)/2)*17
        poly([(x,45),(x+7,54),(x,65),(x-7,54)],accent)
    if shiny:
        for x,y in [(36,66),(203,163),(215,78)]:
            poly([(x-9,y),(x-2,y-2),(x,y-11),(x+2,y-2),(x+9,y),(x+2,y+2),(x,y+11),(x-2,y+2)],(255,231,166))
    return canvas

def create_art(species):
    groups = 20
    for phase in (False, True):
        for index in range(0, len(species), groups):
            atlas = Image.new("RGB",(1280,1024))
            for local, entry in enumerate(species[index:index+groups]):
                atlas.paste(portrait(entry,phase), (local%5*256,local//5*256))
            atlas.save(RES / f"Art/{'luz' if phase else 'sello'}{index//groups:02}.png", optimize=True)
    vellum = Image.new("RGB",(128,128))
    draw = ImageDraw.Draw(vellum)
    rng = random.Random(781)
    for y in range(128):
        for x in range(128):
            value = 212 + int(6*math.sin(x*.145)*math.cos(y*.12)) + rng.randrange(-8,9)
            draw.point((x,y),fill=(value,value-6,value-13))
    vellum.save(RES / "Art/superficie.png")
    stipple = Image.new("RGBA",(24,24))
    draw = ImageDraw.Draw(stipple)
    draw.ellipse((9,9,14,14),fill=(255,245,230,125))
    stipple.save(RES / "Art/trama.png")
    particle = Image.new("RGBA",(64,64))
    draw = ImageDraw.Draw(particle)
    for y in range(64):
        for x in range(64):
            distance = math.hypot(x-31.5,y-31.5)/30
            alpha = int(max(0,1-distance)**2 * 255)
            draw.point((x,y),fill=(255,253,243,alpha))
    particle.save(RES / "Art/particula.png")

def create_audio():
    sample_rate = 22050
    tuned = (43.65,49.0,46.25,41.2,36.71,55.0)
    for track, root in enumerate(tuned):
        length = 12
        with wave.open(str(RES / f"Audio/reino{track}.wav"), "wb") as out:
            out.setparams((1,2,sample_rate,0,"NONE","not compressed"))
            data = bytearray()
            for i in range(length * sample_rate):
                time = i / sample_rate
                note = [1,1.5,1.19,1.334][int(time/3)]
                t = time % 3
                texture = math.sin(math.tau * root * time) * .28 + math.sin(math.tau * root*2 * time) * .09
                lead = math.sin(math.tau * root*4*note * t)*math.exp(-t*1.45)*min(t*14,1)*.17
                tremble = .5+.28*math.sin(math.tau * time / 4) + .12*math.sin(math.tau * time / 1.5)
                fade = min(1,time*4,(length-time)*4)
                data.extend(struct.pack("<h",int(20000*(texture*tremble+lead)*fade)))
            out.writeframes(data)
    for name,pitch,length in (("golpe",55,.42),("dado",190,.37),("sello",360,.6),("paso",110,.19),("brillo",510,.63)):
        rng = random.Random(pitch)
        with wave.open(str(RES / f"Audio/{name}.wav"), "wb") as out:
            out.setparams((1,2,sample_rate,0,"NONE","not compressed"))
            out.writeframes(b"".join(struct.pack("<h",int(20500*math.exp(-9*t)*min(1,t*100)*(.5*math.sin(math.tau*(pitch*t+70*t*t))+.30*rng.uniform(-1,1)))) for i in range(int(length*sample_rate)) for t in (i/sample_rate,)))

if __name__ == "__main__":
    catalog = index_species()
    (RES / "Content/catalogo.json").write_text(json.dumps(catalog, ensure_ascii=False, separators=(",",":"))+"\n")
    create_art(catalog["species"])
    create_audio()
