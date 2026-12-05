using System.Linq;
using CampfireFriends.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CampfireFriends.Arrival.Editor
{
    public static class BasketballCourtSetup
    {
        [MenuItem("Campfire Friends/Camp/Set Up Basketball Court")]
        public static void Build()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/CampAshwood.unity" || scene.isDirty)
            {
                Debug.LogError("Open CampAshwood and save existing scene edits before setting up basketball.");
                return;
            }

            var objects = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            var old = objects.FirstOrDefault(t => t.name == "Basketball (flat)");
            var north = objects.FirstOrDefault(t => t.name == "Hoop North");
            var south = objects.FirstOrDefault(t => t.name == "Hoop South");
            if (old == null || north == null || south == null || objects.Any(t => t.GetComponent<CourtBasketball>() != null))
                return;

            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Basketball";
            ball.transform.SetParent(old.parent, true);
            ball.transform.position = old.position + Vector3.up * 0.04f;
            ball.transform.localScale = Vector3.one * 0.24f;
            var ballMaterial = old.GetComponent<Renderer>()?.sharedMaterial;
            if (ballMaterial != null) ball.GetComponent<Renderer>().sharedMaterial = ballMaterial;
            ball.AddComponent<Rigidbody>();
            ball.AddComponent<CourtBasketball>();
            old.gameObject.SetActive(false);

            var metal = objects.FirstOrDefault(t => t.name == "Hoop Pole North")?.GetComponent<Renderer>()?.sharedMaterial;
            AddRim(north, Vector3.back, metal);
            AddRim(south, Vector3.forward, metal);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void AddRim(Transform board, Vector3 inward, Material material)
        {
            var rim = new GameObject("Shootable Rim").transform;
            rim.SetParent(board.parent, true);
            rim.position = board.position + inward * 0.32f + Vector3.down * 0.16f;
            const int segments = 20;
            const float radius = 0.235f;
            const float thickness = 0.032f;
            for (int i = 0; i < segments; i++)
            {
                var from = RimPoint(i);
                var to = RimPoint(i + 1);
                var segment = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                segment.name = "Rim Segment";
                segment.transform.SetParent(rim, false);
                segment.transform.localPosition = (from + to) * 0.5f;
                segment.transform.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
                segment.transform.localScale = new Vector3(thickness, Vector3.Distance(from, to) * 0.62f, thickness);
                if (material != null) segment.GetComponent<Renderer>().sharedMaterial = material;
            }

            Vector3 RimPoint(int index)
            {
                float angle = index * (2f * Mathf.PI / segments);
                return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
            }
        }
    }
}
