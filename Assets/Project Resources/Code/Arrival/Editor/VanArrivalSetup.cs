using System.Linq;
using CampfireFriends.Locomotion;
using CampfireFriends.Menu;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;

namespace CampfireFriends.Arrival.Editor
{
    public static class VanArrivalSetup
    {
        private const string ScenePath = "Assets/Scenes/CampAshwood.unity";
        private const string RidePath = "Assets/Project Resources/Story/Van Arrival.playable";
        private const string BlackPath = "Assets/Project Resources/Story/Opening Black.mat";
        private const double CrossingIntroEnds = 8;
        private const float RideSeconds = 16f;

        [MenuItem("Campfire Friends/Camp/Set Up Van Arrival")]
        public static void Build()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath || scene.isDirty)
            {
                Debug.LogError("Open CampAshwood and save the current scene edits before setting up the van.");
                return;
            }
            var roots = scene.GetRootGameObjects();
            var menu = Find<MainMenu>(roots);
            var rider = Find<FerryRider>(roots);
            if (menu == null || rider == null)
            {
                Debug.LogError("Van Arrival needs the Camp Ashwood signpost menu and Ferry Rider.");
                return;
            }

            var menuData = new SerializedObject(menu);
            if (menuData.FindProperty("_van").objectReferenceValue != null) return;

            var riderData = new SerializedObject(rider);
            var head = riderData.FindProperty("_head").objectReferenceValue as Transform;
            var origin = riderData.FindProperty("_playerOrigin").objectReferenceValue as Transform;
            var locomotor = riderData.FindProperty("_locomotor").objectReferenceValue;
            var buttonTemplate = menuData.FindProperty("_planks").GetArrayElementAtIndex(0).objectReferenceValue as PlankButton;
            var walking = Find<SlideMover>(roots);
            var blackShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (head == null || origin == null || locomotor == null || buttonTemplate == null || blackShader == null)
            {
                Debug.LogError("Van Arrival needs the player rig bindings, signpost buttons, and URP Unlit.");
                return;
            }

            if (AssetDatabase.LoadMainAssetAtPath(RidePath) != null)
            {
                Debug.LogError("Van Arrival.playable already exists. Bind its existing director and van before running setup again.");
                return;
            }

            var root = new GameObject("Van Arrival").transform;
            root.SetPositionAndRotation(menu.transform.position + Vector3.up * 18f, menu.transform.rotation);
            var trim = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(
                AssetDatabase.FindAssets("Camp_DarkWood t:Material").FirstOrDefault() ?? ""));
            var floor = Group(root, "Van Interior", Vector3.zero);
            Box(floor, "Floor", new Vector3(0f, 0.1f, 0f), new Vector3(2f, 0.18f, 4.6f), trim);
            Box(floor, "Roof", new Vector3(0f, 2.3f, 0f), new Vector3(2f, 0.15f, 4.6f), trim);
            Box(floor, "Left sill", new Vector3(-0.98f, 0.53f, 0f), new Vector3(0.12f, 0.85f, 4.6f), trim);
            Box(floor, "Rear panel", new Vector3(0f, 0.8f, -2.22f), new Vector3(2f, 1.55f, 0.12f), trim);
            Box(floor, "Dashboard", new Vector3(0f, 0.93f, 2.05f), new Vector3(2f, 0.4f, 0.45f), trim);
            Box(floor, "Right rear panel", new Vector3(0.98f, 0.72f, -1.5f), new Vector3(0.12f, 1.2f, 1.3f), trim);
            var door = Group(floor, "Sliding Door", new Vector3(0.97f, 1.05f, 0.07f));
            var doorPanel = Box(door, "Door Panel", Vector3.zero, new Vector3(0.12f, 1.65f, 1.6f), trim);
            Object.DestroyImmediate(doorPanel.GetComponent<Collider>());
            var grip = Group(door, "Inside Handle", new Vector3(-0.13f, 0.18f, 0.26f));
            var gripCollider = grip.gameObject.AddComponent<BoxCollider>();
            gripCollider.size = new Vector3(0.22f, 0.22f, 0.32f);
            gripCollider.isTrigger = true;
            var handle = Box(grip, "Handle", Vector3.zero, new Vector3(0.08f, 0.07f, 0.24f), null);
            Object.DestroyImmediate(handle.GetComponent<Collider>());

            var seats = new Transform[4];
            for (int i = 0; i < seats.Length; i++)
            {
                float x = i % 2 == 0 ? 0.47f : -0.47f;
                float z = i < 2 ? 0.65f : -0.47f;
                seats[i] = Group(floor, $"Guard Seat {i + 1}", new Vector3(x, 0.21f, z));
                Box(floor, $"Seat back {i + 1}", new Vector3(x, 0.9f, z - 0.29f),
                    new Vector3(0.53f, 0.75f, 0.14f), trim);
            }

            var exit = Group(root, "Landing Exit", Vector3.zero);
            exit.position = new Vector3(head.position.x, origin.position.y, head.position.z);
            var stepOut = Button(buttonTemplate, floor, "Step Out", "STEP OUT", new Vector3(0.54f, 1.62f, 1.5f));

            var roadside = Group(root, "Passing Roadside", Vector3.zero);
            for (int i = 0; i < 14; i++)
            {
                float z = 3f + i * 2.3f;
                foreach (float x in new[] { -3.5f, 3.5f })
                {
                    var post = Box(roadside, "Roadside Post", new Vector3(x, 0.7f, z), new Vector3(0.2f, 1.4f, 0.2f), trim);
                    Object.DestroyImmediate(post.GetComponent<Collider>());
                }
            }
            var backdrop = Box(root, "Road", new Vector3(0f, -0.07f, 0f), new Vector3(10f, 0.12f, 85f), trim);
            Object.DestroyImmediate(backdrop.GetComponent<Collider>());

            var panel = Group(head, "Opening Over Black", new Vector3(0f, 0f, 1.2f));
            var black = AssetDatabase.LoadAssetAtPath<Material>(BlackPath);
            if (black == null)
            {
                black = new Material(blackShader) { color = Color.black };
                AssetDatabase.CreateAsset(black, BlackPath);
            }
            var plate = Box(panel, "Black Background", Vector3.zero, new Vector3(7f, 7f, 0.02f), black);
            Object.DestroyImmediate(plate.GetComponent<Collider>());
            var text = Group(panel, "Opening Words", new Vector3(0f, 0f, -0.08f)).gameObject.AddComponent<TextMeshPro>();
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(0.94f, 0.91f, 0.84f);
            text.fontSize = 0.35f;
            text.rectTransform.sizeDelta = new Vector2(1.65f, 0.42f);
            panel.gameObject.SetActive(false);

            var director = root.gameObject.AddComponent<PlayableDirector>();
            director.playOnAwake = false;
            var timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            AssetDatabase.CreateAsset(timeline, RidePath);
            director.playableAsset = timeline;

            var blackout = timeline.CreateTrack<ActivationTrack>(null, "Black Background");
            var blackClip = blackout.CreateDefaultClip();
            blackClip.duration = CrossingIntroEnds;
            blackout.postPlaybackState = ActivationTrack.PostPlaybackState.Inactive;
            director.SetGenericBinding(blackout, panel.gameObject);

            var captions = timeline.CreateTrack<OpeningCaptionTrack>(null, "Opening Words");
            Caption(captions, 1.5, 2.8, "Several children disappeared from Camp Ashwood.");
            Caption(captions, 4.65, 2.5, "The camp has been closed for years.");
            director.SetGenericBinding(captions, text);

            var disturbance = timeline.CreateTrack<AudioTrack>(null, "Opening Disturbance");
            var audio = root.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;
            director.SetGenericBinding(disturbance, audio);
            var rumble = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Horror Elements/Ambient/Amb_Rumble.wav");
            if (rumble != null)
            {
                var sound = disturbance.CreateClip(rumble);
                sound.duration = System.Math.Min(sound.duration, CrossingIntroEnds);
            }
            var rideAudio = timeline.CreateTrack<AudioTrack>(null, "Van Engine and Radio");
            director.SetGenericBinding(rideAudio, audio);

            var motion = timeline.CreateTrack<AnimationTrack>(null, "Roadside Motion");
            var animator = roadside.gameObject.AddComponent<Animator>();
            var animation = new AnimationClip { name = "Roadside Pass" };
            animation.SetCurve("", typeof(Transform), "localPosition.z",
                AnimationCurve.EaseInOut(0f, 0f, RideSeconds, -28f));
            AssetDatabase.AddObjectToAsset(animation, timeline);
            var motionClip = motion.CreateClip(animation);
            motionClip.start = CrossingIntroEnds;
            motionClip.duration = RideSeconds;
            director.SetGenericBinding(motion, animator);

            var van = root.gameObject.AddComponent<VanArrival>();
            var values = new SerializedObject(van);
            Set(values, "_timeline", director);
            Set(values, "_exit", exit);
            Set(values, "_door", door);
            Set(values, "_stepOut", stepOut);
            Set(values, "_locomotor", locomotor);
            Set(values, "_walking", walking);
            var seatList = values.FindProperty("_seats");
            seatList.arraySize = seats.Length;
            for (int i = 0; i < seats.Length; i++) seatList.GetArrayElementAtIndex(i).objectReferenceValue = seats[i];
            values.ApplyModifiedPropertiesWithoutUndo();
            Set(menuData, "_van", van);
            menuData.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(timeline);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static T Find<T>(GameObject[] roots) where T : Component =>
            roots.SelectMany(root => root.GetComponentsInChildren<T>(true)).FirstOrDefault();

        private static Transform Group(Transform parent, string name, Vector3 position)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.localPosition = position;
            return group;
        }

        private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = position;
            box.transform.localScale = size;
            if (material != null) box.GetComponent<MeshRenderer>().sharedMaterial = material;
            return box;
        }

        private static PlankButton Button(PlankButton template, Transform parent, string name, string label, Vector3 position)
        {
            var button = Object.Instantiate(template, parent);
            button.name = name;
            button.Clicked = new UnityEngine.Events.UnityEvent();
            button.transform.localPosition = position;
            button.transform.localRotation = Quaternion.identity;
            button.Text = label;
            button.gameObject.SetActive(false);
            return button;
        }

        private static void Caption(OpeningCaptionTrack track, double start, double length, string line)
        {
            var clip = track.CreateClip<OpeningCaptionClip>();
            clip.start = start;
            clip.duration = length;
            clip.displayName = line;
            var data = new SerializedObject(clip.asset);
            data.FindProperty("_text").stringValue = line;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set(SerializedObject data, string name, Object value) =>
            data.FindProperty(name).objectReferenceValue = value;
    }
}
