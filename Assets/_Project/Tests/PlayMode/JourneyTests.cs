using System;
using System.Collections;
using System.IO;
using System.Linq;
using Ceniza.Domain;
using Ceniza.Presentation;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

namespace Ceniza.Tests
{
    public sealed class JourneyTests
    {
        private GameObject host;
        private Game game;
        private string folder;

        [UnitySetUp]
        public IEnumerator Enter()
        {
            folder = Path.Combine(Path.GetTempPath(),"ceniza-play-"+Guid.NewGuid());
            host = new GameObject("Prueba de interfaz");
            game = host.AddComponent<Game>();
            game.SaveDirectory = folder;
            yield return null;
            yield return null;
            Assert.That(game.Ready,Is.True);
        }

        [UnityTearDown]
        public IEnumerator Exit()
        {
            UnityEngine.Object.Destroy(host);
            yield return null;
            if (Directory.Exists(folder)) Directory.Delete(folder,true);
        }

        [UnityTest]
        public IEnumerator TouchPathShowsStoryAndNumberedDice()
        {
            yield return Capture("01-menu");
            game.Begin(5412);
            yield return Tap("Elegir oscuridad");
            yield return Tap("Formar un pacto");
            Assert.That(game.Expedition.Run.view,Is.EqualTo(View.Map));
            yield return Capture("02-mapa");
            yield return Tap("Leer el epitafio");
            yield return Tap("Volver");
            yield return Tap("Acercarse al encuentro");
            yield return Capture("03-dialogo");
            ReachDecision();
            yield return Tap("Persuasión ·");
            yield return Tap("Lanzar d20");
            yield return new WaitUntil(()=>!game.Busy);
            Assert.That(game.Expedition.Run.view,Is.EqualTo(View.Roll));
            var die = All<Transform>().First(item=>item.name=="Icosaedro del destino");
            Assert.That(die.GetComponentsInChildren<TextMeshPro>().Select(text=>int.Parse(text.text)).OrderBy(i=>i),Is.EqualTo(Enumerable.Range(1,20)));
            CheckLayout();
            yield return Capture("04-dado");
            yield return Tap("Continuar");
            Assert.That(game.Expedition.Run.view,Is.EqualTo(game.Expedition.Run.roll==null && game.Expedition.Run.duel!=null?View.Battle:View.Map));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator BattleUsesFogTexturedModelsAndRealAttacks()
        {
            game.Begin(4019);
            yield return Tap("Elegir muerte");
            yield return Tap("Formar un pacto");
            yield return Tap("Acercarse al encuentro");
            ReachDecision();
            yield return Tap("Pelear");
            yield return null;
            Assert.That(RenderSettings.fog,Is.True);
            var run = game.Expedition.Run;
            var visual = All<Transform>().First(item=>item.name==run.current.id && item.GetComponentInChildren<MeshRenderer>()!=null);
            var meshes = visual.GetComponentsInChildren<MeshRenderer>();
            Assert.That(meshes.Length,Is.GreaterThan(3));
            foreach (var mesh in meshes)
            {
                Assert.That(mesh.sharedMaterial.shader.name,Is.EqualTo("Universal Render Pipeline/Lit"));
                Assert.That(mesh.sharedMaterial.GetTexture("_BaseMap"),Is.Not.Null);
            }
            var bounds = World.ActualBounds(visual);
            Assert.That(bounds.min.y,Is.EqualTo(0).Within(.004));
            Assert.That(bounds.size.y,Is.InRange(1.2,2.36));
            yield return Capture("05-combate");
            var move=game.Expedition.Catalog.Find(game.Expedition.Ally.id).moves[0];
            yield return Tap(Elements.Moves[move]);
            yield return new WaitUntil(()=>!game.Busy);
            Assert.That(run.pendingMove,Is.EqualTo(-1));
            Assert.That(run.duel.rounds>0 || run.view==View.Map,Is.True);
            CheckLayout();
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator MenuShowsPersistentCollectionsAndAudioControls()
        {
            yield return Tap("Bestiario");
            Assert.That(All<TextMeshProUGUI>().Any(label=>label.text=="Bestiario de vestigios"),Is.True);
            yield return Tap("Siguiente");
            yield return Tap("Volver");
            yield return Tap("Crónicas");
            Assert.That(All<TextMeshProUGUI>().Any(label=>label.text=="Capítulo sellado"),Is.True);
            yield return Tap("Volver");
            yield return Tap("Ajustes");
            Assert.That(All<Slider>().Length,Is.EqualTo(2));
            All<Slider>()[0].value = .17f;
            Assert.That(game.Expedition.Record.music,Is.EqualTo(.17f));
            CheckLayout();
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        private void ReachDecision()
        {
            while (game.Expedition.Run.beat<game.Expedition.StoryLength)
            {
                var right = All<RectTransform>().First(item=>item.sizeDelta==new Vector2(939,768));
                var answer = right.GetComponentsInChildren<Button>().First(item=>item.isActiveAndEnabled);
                answer.onClick.Invoke();
            }
        }

        private IEnumerator Tap(string text)
        {
            yield return null;
            var result = All<Button>().LastOrDefault(button=>button.name.StartsWith(text,StringComparison.Ordinal) && button.interactable);
            Assert.That(result,Is.Not.Null,text);
            Canvas.ForceUpdateCanvases();
            var rect = (RectTransform)result.transform;
            var point = RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
            var eventData = new PointerEventData(EventSystem.current) { position=point,button=PointerEventData.InputButton.Left };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(eventData,hits);
            Assert.That(hits.Count,Is.GreaterThan(0),text);
            Assert.That(hits[0].gameObject.GetComponentInParent<Button>(),Is.SameAs(result),text);
            ExecuteEvents.Execute(result.gameObject,eventData,ExecuteEvents.pointerClickHandler);
        }

        private T[] All<T>() where T:Component => host.GetComponentsInChildren<T>();

        private void CheckLayout()
        {
            Canvas.ForceUpdateCanvases();
            foreach (var label in All<TextMeshProUGUI>())
            {
                Assert.That(label.font,Is.Not.Null,label.text);
                Assert.That(label.isTextOverflowing,Is.False,label.text);
            }
        }

        private IEnumerator Capture(string name)
        {
            CheckLayout();
            string path = Environment.GetEnvironmentVariable("CENIZA_CAPTURES");
            if (string.IsNullOrEmpty(path)) yield break;
            Directory.CreateDirectory(path);
            var canvas = All<Canvas>()[0];
            var camera = All<Camera>()[0];
            var target = RenderTexture.GetTemporary(1600,900,24);
            var previous = RenderTexture.active;
            camera.targetTexture = target;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1;
            yield return null;
            yield return null;
            RenderTexture.active = target;
            var pixels = new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
            pixels.Apply();
            File.WriteAllBytes(Path.Combine(path,name+".png"),pixels.EncodeToPNG());
            RenderTexture.active = previous;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            UnityEngine.Object.Destroy(pixels);
            yield return null;
        }
    }
}
