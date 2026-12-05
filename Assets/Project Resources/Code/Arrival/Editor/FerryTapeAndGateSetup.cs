using System.Linq;
using CampfireFriends.Menu;
using CampfireFriends.Story;
using Oculus.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;

namespace CampfireFriends.Arrival.Editor
{
    public static class FerryTapeAndGateSetup
    {
        private const string ScenePath = "Assets/Scenes/CampAshwood.unity";
        private const string TapePath = "Assets/Project Resources/Story/Ferry Monologue.playable";

        [MenuItem("Campfire Friends/Camp/Set Up Ferry Tape and Gates")]
        public static void Build()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath || scene.isDirty)
            {
                Debug.LogError("Open CampAshwood and save any existing edits before wiring the ferry tape and gates.");
                return;
            }

            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
            var ferry = all.Select(t => t.GetComponent<Ferry>()).FirstOrDefault(f => f != null);
            var menu = all.Select(t => t.GetComponent<MainMenu>()).FirstOrDefault(m => m != null);
            var dockGate = all.FirstOrDefault(t => t.name == "Dock Gate");
            var frontGate = all.FirstOrDefault(t => t.name == "Gate" && t.Find("Gate Leaf West") != null);
            if (ferry == null || menu == null || dockGate == null || frontGate == null)
            {
                Debug.LogError("The ferry, menu, and both entrance gates are required.");
                return;
            }

            if (ferry.GetComponentInChildren<FerryTapeRecorder>(true) == null && !BuildTape(ferry, menu)) return;
            if (dockGate.GetComponentInChildren<GateGrabHandle>(true) == null)
                WireGate(dockGate, Night01Flag.GateOpened, Night01Flag.ArrivedAtCamp, extendFromGate: true);
            if (frontGate.GetComponentInChildren<GateGrabHandle>(true) == null)
            {
                WireGate(frontGate, Night01Flag.FrontGateOpened, Night01Flag.None, extendFromGate: false);
                ExtendFrontFence(frontGate.parent.Find("Fence West"), -1f);
                ExtendFrontFence(frontGate.parent.Find("Fence East"), 1f);
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static bool BuildTape(Ferry ferry, MainMenu menu)
        {
            var host = ferry.GetComponentInChildren<FerryHost>(true);
            var template = new SerializedObject(menu).FindProperty("_planks").GetArrayElementAtIndex(0)
                .objectReferenceValue as PlankButton;
            if (host == null || template == null)
            {
                Debug.LogError("The existing ferry recording and a Play button template are required.");
                return false;
            }

            var original = new SerializedObject(host);
            var voice = original.FindProperty("_voice").objectReferenceValue as AudioSource;
            if (voice == null) return false;
            var tape = new GameObject("Marty's Cassette Recorder").transform;
            tape.SetParent(ferry.transform, false);
            tape.localPosition = host.transform.localPosition;
            tape.localRotation = host.transform.localRotation;
            var material = host.GetComponentInChildren<Renderer>(true)?.sharedMaterial;
            Box(tape, "Cassette Recorder", new Vector3(0f, 0.93f, 0f), new Vector3(0.48f, 0.21f, 0.18f), material);
            Box(tape, "Recorder Shelf", new Vector3(0f, 0.79f, 0f), new Vector3(0.56f, 0.06f, 0.25f), material);
            Box(tape, "Shelf Leg", new Vector3(0f, 0.38f, 0f), new Vector3(0.1f, 0.76f, 0.1f), material);
            var play = Object.Instantiate(template, tape);
            play.name = "Cassette Play Button";
            play.Clicked = new UnityEngine.Events.UnityEvent();
            play.transform.localPosition = new Vector3(0f, 0.93f, -0.11f);
            play.transform.localRotation = Quaternion.identity;
            play.transform.localScale = Vector3.one * 0.62f;
            play.Text = "PLAY TAPE";
            play.gameObject.SetActive(true);

            var timeline = AssetDatabase.LoadAssetAtPath<TimelineAsset>(TapePath);
            if (timeline == null)
            {
                timeline = ScriptableObject.CreateInstance<TimelineAsset>();
                AssetDatabase.CreateAsset(timeline, TapePath);
                var track = timeline.CreateTrack<AudioTrack>(null, "Marty's Monologue");
                AddLines(track, original.FindProperty("_crossing"), original.FindProperty("_startDelay").floatValue);
                double arrival = new SerializedObject(ferry).FindProperty("_crossingSeconds").floatValue;
                AddLines(track, original.FindProperty("_docked"), arrival + original.FindProperty("_dockedDelay").floatValue);
            }
            var director = tape.gameObject.AddComponent<PlayableDirector>();
            director.playOnAwake = false;
            director.extrapolationMode = DirectorWrapMode.None;
            director.playableAsset = timeline;
            foreach (var track in timeline.GetOutputTracks().OfType<AudioTrack>())
                director.SetGenericBinding(track, voice);
            voice.transform.localPosition = tape.localPosition + Vector3.up * 0.93f;
            var body = original.FindProperty("_body").objectReferenceValue as Transform;
            if (body != null) body.gameObject.SetActive(false);
            host.enabled = false;

            var recorder = tape.gameObject.AddComponent<FerryTapeRecorder>();
            var data = new SerializedObject(recorder);
            data.FindProperty("_ferry").objectReferenceValue = ferry;
            data.FindProperty("_play").objectReferenceValue = play;
            data.FindProperty("_monologue").objectReferenceValue = director;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(timeline);
            return true;
        }

        private static void AddLines(AudioTrack track, SerializedProperty lines, double time)
        {
            for (int i = 0; i < lines.arraySize; i++)
            {
                var line = lines.GetArrayElementAtIndex(i);
                var audio = line.FindPropertyRelative("Clip").objectReferenceValue as AudioClip;
                if (audio != null)
                {
                    var clip = track.CreateClip(audio);
                    clip.start = time;
                    clip.duration = audio.length;
                    time += audio.length;
                }
                time += line.FindPropertyRelative("PauseAfter").floatValue;
            }
        }

        private static void WireGate(Transform gate, Night01Flag flag, Night01Flag requires, bool extendFromGate)
        {
            var west = gate.GetComponentsInChildren<Transform>(true).First(t => t.name == "Gate Leaf West");
            var east = gate.GetComponentsInChildren<Transform>(true).First(t => t.name == "Gate Leaf East");
            var latch = gate.Find("Chain");
            if (latch != null)
            {
                if (latch.TryGetComponent<StoryInteractable>(out var previous)) previous.enabled = false;
                if (latch.TryGetComponent<RayInteractable>(out var ray)) ray.enabled = false;
            }

            var leaves = new[] { PrepareLeaf(gate, west, flag, -1f), PrepareLeaf(gate, east, flag, 1f) };
            var material = west.GetComponent<Renderer>().sharedMaterial;
            var center = (west.position + east.position) * 0.5f;
            var grip = Box(gate, "Grip to Open Gate", gate.InverseTransformPoint(center + Vector3.up * 0.17f),
                new Vector3(0.34f, 0.12f, 0.18f), material);
            var handleCollider = grip.GetComponent<BoxCollider>();
            handleCollider.isTrigger = true;
            handleCollider.size = new Vector3(1.4f, 2.1f, 2.0f);
            var handle = grip.AddComponent<GateGrabHandle>();
            var data = new SerializedObject(handle);
            data.FindProperty("_opens").longValue = (long)flag;
            data.FindProperty("_requires").longValue = (long)requires;
            data.FindProperty("_latch").objectReferenceValue = latch != null ? latch.gameObject : null;
            var leafBindings = data.FindProperty("_leaves");
            leafBindings.arraySize = leaves.Length;
            for (int i = 0; i < leaves.Length; i++) leafBindings.GetArrayElementAtIndex(i).objectReferenceValue = leaves[i];
            data.ApplyModifiedPropertiesWithoutUndo();

            if (!extendFromGate) return;
            var westEdge = west.localScale.x * 0.5f;
            var eastEdge = east.localScale.x * 0.5f;
            const float wing = 6f;
            Box(gate, "Dock Front Fence West", gate.InverseTransformPoint(west.position) + new Vector3(-westEdge - wing * 0.5f, -0.04f, 0f),
                new Vector3(wing + 0.2f, 1.52f, 0.22f), material);
            Box(gate, "Dock Front Fence East", gate.InverseTransformPoint(east.position) + new Vector3(eastEdge + wing * 0.5f, -0.04f, 0f),
                new Vector3(wing + 0.2f, 1.52f, 0.22f), material);
        }

        private static SwingOnFlag PrepareLeaf(Transform gate, Transform leaf, Night01Flag flag, float side)
        {
            var collider = leaf.GetComponent<BoxCollider>();
            if (collider == null) collider = leaf.gameObject.AddComponent<BoxCollider>();
            collider.isTrigger = false;
            collider.enabled = true;
            collider.size = new Vector3(1.08f, 1.12f, 3.5f);
            var existing = leaf.parent.GetComponent<SwingOnFlag>();
            if (existing != null) return existing;

            var pivot = new GameObject(leaf.name + " Hinge").transform;
            pivot.SetParent(gate, false);
            pivot.position = leaf.position + gate.right * (side * leaf.localScale.x * 0.5f);
            leaf.SetParent(pivot, true);
            var swing = pivot.gameObject.AddComponent<SwingOnFlag>();
            var data = new SerializedObject(swing);
            data.FindProperty("_flag").longValue = (long)flag;
            data.FindProperty("_hinge").objectReferenceValue = pivot;
            data.FindProperty("_openEuler").vector3Value = new Vector3(0f, -side * 105f, 0f);
            data.ApplyModifiedPropertiesWithoutUndo();
            return swing;
        }

        private static void ExtendFrontFence(Transform segment, float side)
        {
            if (segment == null) return;
            segment.localPosition += Vector3.right * (side * 3f);
            segment.localScale += new Vector3(6f, 0f, 0.12f);
        }

        private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = position;
            box.transform.localScale = size;
            if (material != null) box.GetComponent<Renderer>().sharedMaterial = material;
            return box;
        }
    }
}
