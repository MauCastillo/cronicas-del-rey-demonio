using System;
using System.Collections;
using System.Collections.Generic;
using Ceniza.Domain;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using RNG = System.Random;

namespace Ceniza.Presentation
{
    public sealed class World
    {
        private readonly Transform host;
        private readonly CinemachineCamera virtualCamera;
        private readonly Camera camera;
        private readonly Light daylight, rim;
        private readonly Shader lit, particles;
        private readonly Texture2D surface, spark;
        private readonly Material particleMaterial;
        private readonly Dictionary<string, Material> paint = new();
        private readonly Mesh stone, stake;
        private Transform environment;
        private Transform ally, enemy, die;
        private Creature visibleAlly;
        private Vector3[] faces;
        private int sceneKey = -1;

        public Camera Camera => camera;

        public World(Transform parent)
        {
            host = parent;
            var cameraObject = new GameObject("Cámara", typeof(Camera), typeof(AudioListener), typeof(CinemachineBrain));
            cameraObject.transform.SetParent(host, false);
            camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.orthographic = true;
            camera.farClipPlane = 85;
            camera.nearClipPlane = .1f;
            camera.allowHDR = false;
            var brain = cameraObject.GetComponent<CinemachineBrain>();
            brain.LensModeOverride = new CinemachineBrain.LensModeOverrideSettings
            { Enabled = true, DefaultMode = LensSettings.OverrideModes.Orthographic };
            var virtualObject = new GameObject("Encuadre Cinemachine", typeof(CinemachineCamera));
            virtualObject.transform.SetParent(host, false);
            virtualCamera = virtualObject.GetComponent<CinemachineCamera>();
            virtualCamera.Lens.ModeOverride = LensSettings.OverrideModes.Orthographic;
            daylight = MakeLight("Luz lateral", Interface.Hex("F6CBA3"), 2.0f, new Vector3(42,-37,0));
            daylight.shadows = LightShadows.Soft;
            rim = MakeLight("Contraluz", Interface.Hex("849DDB"), 1.2f, new Vector3(51,144,0));
            lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            particles = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? lit;
            surface = Resources.Load<Texture2D>("Art/superficie");
            spark = Resources.Load<Texture2D>("Art/particula");
            particleMaterial = new Material(particles);
            particleMaterial.SetTexture("_BaseMap", spark);
            particleMaterial.SetColor("_BaseColor", Color.white);
            particleMaterial.SetFloat("_Surface",1);
            particleMaterial.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            particleMaterial.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            particleMaterial.SetFloat("_ZWrite",0);
            particleMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            particleMaterial.renderQueue = (int)RenderQueue.Transparent;
            stone = Rock(false);
            stake = Rock(true);
            RenderSettings.ambientMode = AmbientMode.Flat;
        }

        private Light MakeLight(string name, Color color, float strength, Vector3 rotation)
        {
            var go = new GameObject(name, typeof(Light));
            go.transform.SetParent(host, false);
            go.transform.eulerAngles = rotation;
            var light = go.GetComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = strength;
            return light;
        }

        public void Map(Catalog catalog, Journey run)
        {
            int region = run?.realm ?? 0;
            int key = run == null ? 800 : 1000 + region*100 + run.node*5 + (run.random.state & 3);
            if (sceneKey == key) return;
            Rebuild(key);
            var tint = Interface.Hex(catalog.realms[region].color);
            SetMood(tint, false);
            Aim(new Vector3(14,14,-23), new Vector3(0,0,0), 8.7f);
            Diorama(region, tint, run, catalog);
        }

        public void Arena(Catalog catalog, Journey run, Creature member)
        {
            int key = 2000 + run.realm*100 + run.node*5;
            if (sceneKey != key)
            {
                Rebuild(key);
                var tint = Interface.Hex(catalog.realms[run.realm].color);
                SetMood(tint, true);
                Aim(new Vector3(0,5.5f,-18), new Vector3(0,1.3f,0), 5.6f);
                var ground = Color.Lerp(tint, Interface.Hex("182035"), .78f);
                Primitive(environment, PrimitiveType.Cylinder, new Vector3(0,-.84f,1.5f), new Vector3(17, .64f, 11), ground);
                var rng = new RNG(318 + run.realm);
                for (int i = 0; i < 29; i++)
                {
                    float x = (i-14)*1.24f;
                    float z = 3.5f + (float)rng.NextDouble()*9;
                    Geom(environment, stake, new Vector3(x,-1,z), new Vector3(1.3f,1+(float)rng.NextDouble()*6,1.6f),
                        Color.Lerp(ground, tint, .12f+(float)rng.NextDouble()*.27f), rng.Next(180));
                    if (i % 4 == 0)
                        Geom(environment, stone, new Vector3(x,-.2f,-3+(float)rng.NextDouble()*2), new Vector3(.6f,.6f,.7f), ground*1.2f);
                }
                Stage(new Vector3(-3.5f,0,-.3f), tint);
                Stage(new Vector3(3.5f,0,.2f), tint);
                if (run.throne)
                {
                    Arch(environment, new Vector3(3.5f,-.5f,2.4f), tint, 2.6f);
                    Primitive(environment, PrimitiveType.Cube, new Vector3(3.5f,.1f,3.4f), new Vector3(3.4f,.9f,1.7f), ground);
                }
                var haze = Emitter(environment, new Vector3(0,.13f,2), Interface.With(tint,.24f), .38f, 32, true);
                var velocity = haze.velocityOverLifetime;
                velocity.enabled = true;
                velocity.x = .48f;
                enemy = Model(catalog.Find(run.current.id), run.current.shiny, new Vector3(3.5f,0,.2f), -27, run.throne);
            }
            if (ally == null || visibleAlly != member || ally.name != member.id)
            {
                if (ally != null) { ally.gameObject.SetActive(false); Object.Destroy(ally.gameObject); }
                ally = Model(catalog.Find(member.id), member.shiny, new Vector3(-3.5f,0,-.3f), 27, false);
                visibleAlly = member;
            }
        }

        public void Dice()
        {
            if (sceneKey == 3000) return;
            Rebuild(3000);
            SetMood(Interface.Gold, true);
            Aim(new Vector3(0,4.2f,-12), new Vector3(0,1.25f,0), 4.7f);
            Stage(Vector3.zero, Interface.Gold);
            var go = new GameObject("Icosaedro del destino");
            die = go.transform;
            die.SetParent(environment, false);
            die.localPosition = Vector3.up * 1.65f;
            MakeDie(die);
        }

        public void Stop()
        {
            if (environment != null) Object.Destroy(environment.gameObject);
            foreach (var material in paint.Values) Object.Destroy(material);
            Object.Destroy(particleMaterial);
            Object.Destroy(stone);
            Object.Destroy(stake);
        }

        private void Rebuild(int key)
        {
            sceneKey = key;
            if (environment != null) { environment.gameObject.SetActive(false); Object.Destroy(environment.gameObject); }
            environment = new GameObject("Escenografía").transform;
            environment.SetParent(host, false);
            ally = enemy = die = null;
        }

        private void Aim(Vector3 position, Vector3 look, float size)
        {
            var rotation = Quaternion.LookRotation(look-position);
            virtualCamera.transform.SetPositionAndRotation(position, rotation);
            virtualCamera.Lens.OrthographicSize = size;
            camera.transform.SetPositionAndRotation(position, rotation);
            camera.orthographicSize = size;
        }

        private void SetMood(Color tint, bool fog)
        {
            var night = Interface.Hex("171625");
            camera.backgroundColor = Color.Lerp(night,tint,.21f);
            RenderSettings.fog = fog;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Color.Lerp(night,tint,.23f);
            RenderSettings.fogStartDistance = 12;
            RenderSettings.fogEndDistance = 33;
            RenderSettings.ambientLight = Color.Lerp(Interface.Hex("585364"),tint,.13f);
            daylight.color = Color.Lerp(Interface.Hex("F8D4AB"),tint,.22f);
            rim.color = Color.Lerp(Interface.Hex("99AADD"),tint,.7f);
        }

        private Material Tint(Color color, Color? emission = null)
        {
            Color32 code = color;
            var key = code.ToString() + emission?.ToString();
            if (paint.TryGetValue(key, out var material)) return material;
            material = new Material(lit);
            material.SetTexture("_BaseMap", surface);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", .04f);
            material.SetFloat("_Smoothness", .28f);
            if (emission.HasValue)
            {
                material.SetTexture("_EmissionMap", surface);
                material.SetColor("_EmissionColor", emission.Value);
                material.EnableKeyword("_EMISSION");
            }
            paint.Add(key, material);
            return material;
        }

        private GameObject Primitive(Transform parent, PrimitiveType shape, Vector3 center, Vector3 dimensions, Color color, float rotation = 0)
        {
            var item = GameObject.CreatePrimitive(shape);
            item.transform.SetParent(parent,false);
            item.transform.localPosition = center;
            item.transform.localScale = dimensions;
            item.transform.localRotation = Quaternion.Euler(0,rotation,0);
            Object.Destroy(item.GetComponent<Collider>());
            Decorate(item.GetComponent<MeshRenderer>(), Tint(color));
            return item;
        }

        private GameObject Geom(Transform parent, Mesh mesh, Vector3 position, Vector3 size, Color color, float ry = 0, Color? litColor = null)
        {
            var item = new GameObject("Forma facetada", typeof(MeshFilter), typeof(MeshRenderer));
            item.transform.SetParent(parent,false);
            item.transform.localPosition = position;
            item.transform.localScale = size;
            item.transform.localRotation = Quaternion.Euler(0,ry,0);
            item.GetComponent<MeshFilter>().sharedMesh = mesh;
            Decorate(item.GetComponent<MeshRenderer>(), Tint(color,litColor));
            return item;
        }

        private static void Decorate(MeshRenderer renderer, Material material)
        {
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
        }

        private static Mesh Rock(bool sharp)
        {
            var points = new[] { Vector3.down*.63f, new Vector3(-.58f,-.19f,-.4f),new Vector3(.49f,-.16f,-.42f),
                new Vector3(.55f,-.22f,.38f),new Vector3(-.48f,-.12f,.45f),new Vector3(-.35f,.26f,-.28f),
                new Vector3(.35f,.3f,-.27f),new Vector3(.32f,.34f,.31f),new Vector3(-.32f,.23f,.35f),
                new Vector3(sharp ? .07f : -.04f,sharp ? .83f : .42f,.04f) };
            int[] indices = {0,1,2,0,2,3,0,3,4,0,4,1,1,5,6,1,6,2,2,6,7,2,7,3,3,7,8,3,8,4,4,8,5,4,5,1,9,6,5,9,7,6,9,8,7,9,5,8};
            return FlatMesh(points, indices, sharp ? "Aguja" : "Fragmento");
        }

        private static Mesh FlatMesh(Vector3[] points, int[] indices, string name)
        {
            var verts = new Vector3[indices.Length];
            var triangles = new int[indices.Length];
            var uv = new Vector2[indices.Length];
            for (int i = 0; i < indices.Length; i++)
            {
                verts[i] = points[indices[i]];
                triangles[i] = i;
                uv[i] = i%3 == 0 ? new Vector2(.15f,.03f) : i%3 == 1 ? new Vector2(.9f,.2f) : new Vector2(.48f,.91f);
            }
            for (int i = 0; i < verts.Length; i+=3)
            {
                var n = Vector3.Cross(verts[i+1]-verts[i],verts[i+2]-verts[i]);
                if (Vector3.Dot(n,verts[i]+verts[i+1]+verts[i+2]) >= 0) continue;
                (triangles[i+1],triangles[i+2]) = (triangles[i+2],triangles[i+1]);
            }
            var mesh = new Mesh { name = name, vertices = verts, triangles = triangles, uv = uv };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private void Diorama(int region, Color tint, Journey run, Catalog catalog)
        {
            var rng = new RNG(758+region);
            Color deep = Color.Lerp(tint, Interface.Hex("242032"), .72f);
            Color bank = Color.Lerp(tint, Interface.Hex("302538"), .43f);
            var positions = new[] { new Vector3(-6,0,-2.2f), new Vector3(-2.4f,.04f,1.05f), new Vector3(1.0f,.26f,-1.15f),
                new Vector3(4.5f,.5f,1.65f), new Vector3(8.0f,.64f,2.6f) };
            for (int i = 0; i < 7; i++)
            {
                var position = i < 5 ? positions[i] : new Vector3(i == 5 ? -7.3f : 6,.05f,i == 5 ? 3.1f : -3.1f);
                float radius = i < 5 ? 2.7f : 1.8f;
                Primitive(environment, PrimitiveType.Cylinder, position + Vector3.down*.33f, new Vector3(radius*2,.47f,radius*1.65f), bank);
                Geom(environment, stone, position + Vector3.down*1.15f, new Vector3(radius*3, 2.6f, radius*2.8f), deep, rng.Next(180));
                for (int p = 0; p < 8; p++)
                {
                    float angle = (p*.77f) + (float)rng.NextDouble()*.24f;
                    float x = Mathf.Cos(angle)*radius*.85f, z = Mathf.Sin(angle)*radius*.67f;
                    var spot = position + new Vector3(x,-.04f,z);
                    if (p % 3 == 0) Prop(spot, region, tint, deep, .54f+(float)rng.NextDouble()*.58f);
                    else Geom(environment, stone, spot, new Vector3(.45f,.33f,.52f), Color.Lerp(bank,tint,(float)rng.NextDouble()*.28f), rng.Next(150));
                }
                if (region == 0 || region == 3)
                {
                    var fall = position + new Vector3(0,-1.05f,-radius*.70f);
                    var stream = Primitive(environment, PrimitiveType.Cube, fall, new Vector3(i%2==0 ? .7f : .36f,2.1f,.14f), tint);
                    stream.transform.localRotation = Quaternion.Euler(14,0,0);
                    Geom(environment, stone, fall + Vector3.down*.98f, new Vector3(1.6f,.17f,.7f), tint,0,tint*.35f);
                }
            }
            for (int i = 1; i < positions.Length; i++)
            {
                var from = positions[i-1];
                var to = positions[i];
                for (int step = 2; step < 9; step++)
                    Primitive(environment, PrimitiveType.Cube, Vector3.Lerp(from,to,step/10f) + Vector3.up*.02f,
                        new Vector3(.43f,.16f,.84f), step%2==0 ? bank : deep, 25-15*i);
            }
            int stops = run == null ? 5 : run.encounters.Length;
            for (int i = 0; i < stops; i++)
            {
                var spot = positions[i] + Vector3.up*.10f;
                var marker = run == null ? tint : Interface.Hex(Elements.Colors[catalog.Find(run.encounters[i].id).primary]);
                Primitive(environment, PrimitiveType.Cylinder, spot, new Vector3(1.11f,.1f,1.11f), Interface.Gold*.61f);
                Geom(environment, stone, spot+Vector3.up*.28f, new Vector3(.55f,.55f,.55f), marker,0,marker*.25f);
                Flag(spot+new Vector3(-.62f,0,.02f), marker);
                Sign(spot+new Vector3(.78f,0,.21f), bank,i);
                if (run != null && i == run.node)
                {
                    var sparks = Emitter(environment, spot+Vector3.up*.43f, marker,.11f,13,true);
                    var shape = sparks.shape;
                    shape.radius = .5f;
                }
            }
            Arch(environment,positions[4]+new Vector3(0,.02f,.9f),tint,1.7f);
            for (int i = 0; i < 20; i++)
            {
                var point = new Vector3((float)rng.NextDouble()*26-13,-3.3f+(float)rng.NextDouble(),(float)rng.NextDouble()*19-8);
                Geom(environment,stone,point,new Vector3(.4f+(float)rng.NextDouble()*1.3f, .5f, .6f),deep,rng.Next(200));
            }
        }

        private void Stage(Vector3 center, Color tint)
        {
            Primitive(environment,PrimitiveType.Cylinder,center+Vector3.down*.32f,new Vector3(3.8f,.22f,3.8f),Interface.Hex("343041"));
            Primitive(environment,PrimitiveType.Cylinder,center+Vector3.down*.15f,new Vector3(3.52f,.105f,3.52f),Color.Lerp(tint,Interface.Hex("524858"),.38f));
            Primitive(environment,PrimitiveType.Cylinder,center+Vector3.down*.06f,new Vector3(3.25f,.06f,3.25f),Interface.Hex("282535"));
            for (int i=0;i<9;i++)
            {
                float n = i*Mathf.PI*2/9;
                Geom(environment,stone,center+new Vector3(Mathf.Cos(n)*1.74f,-.06f,Mathf.Sin(n)*1.74f),
                    new Vector3(.15f,.12f,.15f),tint,0,tint*.27f);
            }
        }

        private void Arch(Transform parent, Vector3 point, Color tint, float scale)
        {
            var grave = Color.Lerp(tint,Interface.Hex("252034"),.66f);
            for (int side=-1;side<=1;side+=2)
            {
                Vector3 at = point+new Vector3(side*.66f,0,0)*scale;
                Geom(parent,stone,at+Vector3.up*scale*.62f,new Vector3(.62f,1.95f,.8f)*scale,grave,side*24);
                Geom(parent,stake,at+Vector3.up*scale*1.46f,new Vector3(.44f,.79f,.56f)*scale,grave,side*30);
            }
            Primitive(parent,PrimitiveType.Cube,point+Vector3.up*scale*1.24f,new Vector3(1.83f,.25f,.48f)*scale,grave);
            Geom(parent,stake,point+Vector3.up*scale*1.47f,new Vector3(.64f,.71f,.53f)*scale,tint,0,tint*.18f);
            for (int side=-1;side<=1;side+=2)
            {
                var back = point + new Vector3(side*.88f,.18f,.47f)*scale;
                Primitive(parent,PrimitiveType.Cube,back+Vector3.up*scale*.52f,new Vector3(.36f,1.15f,.59f)*scale,grave,side*8);
                Primitive(parent,PrimitiveType.Cube,back+Vector3.up*scale*1.14f,new Vector3(.45f,.16f,.64f)*scale,tint*.71f);
            }
        }

        private void Flag(Vector3 position, Color color)
        {
            Primitive(environment,PrimitiveType.Cube,position+Vector3.up*.62f,new Vector3(.035f,1.28f,.035f),Interface.Gold*.71f);
            var flag = Primitive(environment,PrimitiveType.Cube,position+new Vector3(.21f,1.02f,0),new Vector3(.43f,.29f,.045f),color,11);
            flag.transform.localRotation = Quaternion.Euler(0,11,-8);
        }

        private void Sign(Vector3 position, Color color, int index)
        {
            Primitive(environment,PrimitiveType.Cube,position+Vector3.up*.21f,new Vector3(.08f,.43f,.08f),color,16);
            Primitive(environment,PrimitiveType.Cube,position+Vector3.up*.45f,new Vector3(.42f,.19f,.09f),Interface.Gold*.74f,16);
            var touch = new GameObject("Epitafio interactivo",typeof(BoxCollider),typeof(Signpost));
            touch.transform.SetParent(environment,false);
            touch.transform.localPosition = position+Vector3.up*.41f;
            touch.GetComponent<BoxCollider>().size = new Vector3(.9f,.8f,.65f);
            touch.GetComponent<Signpost>().index = index;
        }

        private void Prop(Vector3 p, int region, Color tint, Color dark, float scale)
        {
            switch (region)
            {
                case 0:
                    Geom(environment,stake,p+Vector3.up*.15f*scale,new Vector3(.26f,.87f,.34f)*scale,tint,20);
                    Geom(environment,stake,p+new Vector3(.23f,.06f,.12f)*scale,new Vector3(.16f,.55f,.23f)*scale,Color.Lerp(tint,Interface.Wine,.51f),70);
                    break;
                case 1:
                    Primitive(environment,PrimitiveType.Cube,p+Vector3.up*.47f*scale,new Vector3(.12f,1,.14f)*scale,dark,18);
                    for (int j = 0; j < 3; j++)
                        Geom(environment,stake,p+Vector3.up*(.64f+j*.26f)*scale,new Vector3(.76f-j*.15f,.75f,.85f-j*.17f)*scale,
                            Color.Lerp(dark,tint,.42f+j*.16f),j*19);
                    break;
                case 2:
                    Geom(environment,stake,p+Vector3.up*.33f*scale,new Vector3(.5f,1.18f,.69f)*scale,dark,45);
                    Geom(environment,stake,p+Vector3.up*.78f*scale,new Vector3(.34f,.78f,.36f)*scale,Color.Lerp(Color.white,tint,.47f),45);
                    break;
                default:
                    Geom(environment,stake,p+Vector3.up*.39f*scale,new Vector3(.51f,1.59f,.47f)*scale,dark,45);
                    Geom(environment,stake,p+new Vector3(.28f,.17f,.14f)*scale,new Vector3(.24f,.73f,.26f)*scale,tint,22,tint*.31f);
                    break;
            }
        }

        private Transform Model(Species entry, bool shiny, Vector3 anchor, float turn, bool throne)
        {
            var root = new GameObject(entry.id).transform;
            root.SetParent(environment,false);
            root.localRotation = Quaternion.Euler(0,turn,0);
            var color = Interface.Hex(Elements.Colors[entry.primary]);
            var accent = Interface.Hex(Elements.Colors[entry.secondary < 0 ? entry.primary : entry.secondary]);
            if (shiny)
            {
                Color.RGBToHSV(color,out float h,out _,out _);
                color = Color.HSVToRGB((h+.51f)%1,.57f,1);
                accent = Interface.Gold;
            }
            var shade = Color.Lerp(color,Interface.Hex("20202A"),.39f);
            var light = color * .27f;
            int variant = int.Parse(entry.portrait);
            float index = ((variant * 17) % 19)/19f;
            void Piece(Mesh mesh, Vector3 p, Vector3 size, Color tint, float rot = 0, float tilt = 0)
            {
                var item = Geom(root,mesh,p,size,tint,rot,light);
                item.transform.localRotation = Quaternion.Euler(0,rot,tilt);
            }
            Piece(stone,new Vector3(0,1.05f,.03f),new Vector3(.83f+index*.43f,1.29f,.88f),color,31);
            if (entry.archetype == "orb")
            {
                for (int i = 0; i < 9; i++)
                {
                    float circ = i * Mathf.PI*2/9;
                    Piece(stake,new Vector3(Mathf.Cos(circ)*.9f,1.07f+Mathf.Sin(circ)*.73f,Mathf.Sin(circ)*.21f),
                        new Vector3(.23f,.35f,.28f),i%2==0 ? accent : shade,i*25);
                }
                Piece(stake,new Vector3(0,.55f,-.18f),new Vector3(.44f,.62f,.49f),shade,19,180);
            }
            else if (entry.archetype == "ray" || entry.archetype == "moth")
            {
                int pairs = entry.archetype == "ray" ? 1 : 2;
                for (int i = 0; i < pairs; i++)
                    for (int side = -1; side <= 1; side += 2)
                        Piece(stake,new Vector3(side*(.66f+index*.12f),1.16f-i*.45f,.1f+i*.22f),
                            new Vector3(.48f,1.52f-i*.48f,.5f),i==0 ? accent : shade,side*33,-side*(52+i*21));
                Piece(stake,new Vector3(0,.65f,.39f),new Vector3(.36f,1.07f,.55f),shade,45,165);
            }
            else if (entry.archetype == "tree")
            {
                for (int i = 0; i < 6; i++)
                {
                    float circ = (i+index)*Mathf.PI/3;
                    Piece(stake,new Vector3(Mathf.Cos(circ)*.55f,.95f+i*.12f,Mathf.Sin(circ)*.45f),
                        new Vector3(.42f,.96f,.55f),i%2==0?accent:shade,i*27,Mathf.Cos(circ)*42);
                }
            }
            else
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Piece(stone,new Vector3(side*(.54f+index*.12f),.44f,-.07f),new Vector3(.55f,.84f,.70f),shade,side*21);
                    Piece(stake,new Vector3(side*.55f,1.07f,.04f),new Vector3(.42f,.82f,.5f),accent,side*47,-side*(27+index*20));
                }
            }
            Piece(stone,new Vector3(0,1.31f,-.33f),new Vector3(.78f,.73f,.74f),color,18);
            for (int side = -1; side <= 1; side += 2)
                Geom(root,stone,new Vector3(side*.16f,1.37f,-.67f),new Vector3(.145f,.094f,.077f),accent,0,accent*.79f);
            for (int i=0;i<entry.stage;i++)
                Piece(stake,new Vector3((i-(entry.stage-1)/2f)*.24f,1.69f+(i%2)*.11f,.04f),
                    new Vector3(.2f,.46f,.31f),accent,i*18);
            FitToGround(root,anchor,throne?3.0f:1.55f+.4f*(entry.stage-1),throne?4.1f:3.6f);
            if (shiny) Emitter(environment, anchor+Vector3.up*.7f, Interface.Gold,.09f,19,true);
            return root;
        }

        public static void FitToGround(Transform root, Vector3 anchor, float height, float maxSpan)
        {
            var bounds = ActualBounds(root);
            if (bounds.size.sqrMagnitude < .00001f) return;
            root.localScale *= Mathf.Clamp(Mathf.Min(height/Mathf.Max(bounds.size.y,.001f),maxSpan/Mathf.Max(.001f,Mathf.Max(bounds.size.x,bounds.size.z))), .001f, 250);
            bounds = ActualBounds(root);
            root.position += anchor - new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
        }

        public static Bounds ActualBounds(Transform root)
        {
            var bounds = new Bounds(root.position,Vector3.zero);
            bool any = false;
            void Include(Mesh mesh, Transform owner)
            {
                if (mesh == null || mesh.vertexCount == 0) return;
                var min = mesh.bounds.min;
                var max = mesh.bounds.max;
                for (int i=0;i<8;i++)
                {
                    var v = owner.TransformPoint(new Vector3((i&1)==0?min.x:max.x,(i&2)==0?min.y:max.y,(i&4)==0?min.z:max.z));
                    if (!any) { bounds = new Bounds(v,Vector3.zero); any = true; }
                    else bounds.Encapsulate(v);
                }
            }
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>()) Include(filter.sharedMesh,filter.transform);
            foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                skin.updateWhenOffscreen = true;
                var mesh = new Mesh();
                skin.BakeMesh(mesh);
                Include(mesh,skin.transform);
                Object.Destroy(mesh);
            }
            return bounds;
        }

        private ParticleSystem Emitter(Transform parent, Vector3 position, Color color, float size, int rate, bool loop, int element = -1)
        {
            var go = new GameObject("Partículas elementales",typeof(ParticleSystem));
            go.transform.SetParent(parent,false);
            go.transform.localPosition = position;
            var system = go.GetComponent<ParticleSystem>();
            system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = loop;
            main.duration = loop ? 2.5f : .6f;
            main.startLifetime = loop ? new ParticleSystem.MinMaxCurve(.62f,1.7f) : new ParticleSystem.MinMaxCurve(.2f,.48f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.3f,loop?.64f:3.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(size*.46f,size);
            main.startColor = color;
            main.gravityModifier = element == (int)Element.Water || element == (int)Element.Ice ? .64f : -.12f;
            ConfigureParticles(system,rate,loop);
            var render = go.GetComponent<ParticleSystemRenderer>();
            render.sharedMaterial = particleMaterial;
            render.renderMode = element == (int)Element.Electric || element == (int)Element.Water ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            render.lengthScale = 2.8f;
            system.Play();
            if (!loop) Object.Destroy(go,1.2f);
            return system;
        }

        private static void ConfigureParticles(ParticleSystem system, int rate, bool loop)
        {
            var emission = system.emission;
            emission.rateOverTime = loop ? rate : 0;
            if (!loop) emission.SetBursts(new[] { new ParticleSystem.Burst(0,(short)rate) });
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .55f;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,.7f) },
                new[] { new GradientAlphaKey(1,0),new GradientAlphaKey(0,1) });
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            fade.color = gradient;
        }

        public IEnumerator AnimateStrike(int element, bool hostile, bool intense)
        {
            var tint = Interface.Hex(Elements.Colors[element]);
            var source = (hostile ? enemy : ally).position+Vector3.up;
            var destination = (hostile ? ally : enemy).position+Vector3.up;
            var ember = Geom(environment,stone,source,new Vector3(.38f,.33f,.41f),tint,0,tint*.68f);
            Emitter(ember.transform, Vector3.zero,tint,.24f,95,true,element);
            for (float t=0;t<1;t+=Time.unscaledDeltaTime*3.15f)
            {
                ember.transform.position = Vector3.Lerp(source,destination,t)+Vector3.up*Mathf.Sin(t*Mathf.PI)*.45f;
                ember.transform.Rotate(14,28,12);
                yield return null;
            }
            Object.Destroy(ember);
            Emitter(environment,destination,tint,intense?.45f:.28f,intense?36:23,false,element);
            if (!intense) yield break;
            var start = virtualCamera.transform.position;
            for (float t=0;t<.22f;t+=Time.unscaledDeltaTime)
            {
                virtualCamera.transform.position = start + new Vector3(Mathf.Sin(t*153)*.14f, Mathf.Cos(t*128)*.11f,0)*(1-t/.22f);
                yield return null;
            }
            virtualCamera.transform.position = start;
        }

        public void Reveal(int face)
        {
            if (die == null) return;
            die.localPosition = Vector3.up*1.06f;
            var towards = (camera.transform.position-die.position).normalized;
            die.rotation = Quaternion.FromToRotation(faces[face-1],towards);
        }

        public IEnumerator Spin(int face)
        {
            for (float t=0;t<1;t+=Time.unscaledDeltaTime*.83f)
            {
                float roll = (1-t)*.56f;
                die.localPosition = new Vector3(-1.28f*(1-t),1.06f+Mathf.Abs(Mathf.Sin(t*12.56f))*roll,0);
                die.Rotate(14+21*(1-t),25*(1-t),10);
                yield return null;
            }
            Reveal(face);
            Emitter(environment,die.position,Interface.Gold,.10f,23,false);
        }

        private void MakeDie(Transform parent)
        {
            float ratio = (1+Mathf.Sqrt(5))/2;
            var verts = new List<Vector3>();
            for (int a=-1;a<=1;a+=2)
                for (int b=-1;b<=1;b+=2)
                {
                    verts.Add(new Vector3(0,a,b*ratio).normalized);
                    verts.Add(new Vector3(a,b*ratio,0).normalized);
                    verts.Add(new Vector3(b*ratio,0,a).normalized);
                }
            var triangles = new List<int>();
            var normals = new List<Vector3>();
            for (int a=0;a<verts.Count;a++)
                for (int b=a+1;b<verts.Count;b++)
                    for (int c=b+1;c<verts.Count;c++)
                    {
                        if ((verts[a]-verts[b]).sqrMagnitude>1.12f || (verts[b]-verts[c]).sqrMagnitude>1.12f || (verts[a]-verts[c]).sqrMagnitude>1.12f) continue;
                        triangles.AddRange(new[] { a,b,c });
                        normals.Add((verts[a]+verts[b]+verts[c])/3f);
                    }
            var mesh = FlatMesh(verts.ToArray(),triangles.ToArray(),"Veinte caras");
            var body = Geom(parent,mesh,Vector3.zero,Vector3.one*1.14f,Interface.Hex("953742"),0,Interface.Hex("1A0A12"));
            body.AddComponent<TransientMesh>().mesh = mesh;
            faces = normals.ToArray();
            for (int i=0;i<faces.Length;i++)
            {
                var go = new GameObject("Cara "+(i+1),typeof(TextMeshPro));
                go.transform.SetParent(parent,false);
                var normal = faces[i].normalized;
                go.transform.localPosition = faces[i]*1.15f;
                var up = Vector3.ProjectOnPlane(Vector3.up,normal);
                go.transform.localRotation = Quaternion.LookRotation(-normal,up.sqrMagnitude<.02f ? Vector3.forward : up);
                var text = go.GetComponent<TextMeshPro>();
                text.font = Resources.Load<TMP_FontAsset>("Art/Titulo SDF");
                text.alignment = TextAlignmentOptions.Center;
                text.fontSize = 4.3f;
                text.color = Interface.Gold;
                text.text = (i+1).ToString();
                text.rectTransform.sizeDelta = new Vector2(.8f,.6f);
            }
        }
    }

    public sealed class Signpost : MonoBehaviour
    {
        public int index;
    }

    public sealed class TransientMesh : MonoBehaviour
    {
        public Mesh mesh;
        private void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }
}
