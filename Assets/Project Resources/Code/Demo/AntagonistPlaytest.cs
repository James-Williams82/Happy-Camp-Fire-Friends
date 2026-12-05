using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace CampfireFriends.Demo
{
    public sealed class AntagonistPlaytest : MonoBehaviour
    {
        [SerializeField] private GameObject _zombiePrefab;

        private static readonly Vector3 FloorSize = new Vector3(26, 1, 22);
        private static readonly Vector3 FatherNear = new Vector3(0, 0, -2);
        private static readonly Vector3 FatherFar = new Vector3(0, 0, -8);
        private const float FatherRadius = 5f;
        private const float BeamRange = 10f;

        private readonly NavMeshAgent[] _seekers = new NavMeshAgent[3];
        private readonly Vector3[] _starts = new Vector3[3];
        private readonly Vector3[] _retreats = new Vector3[3];
        private NavMeshData _navMesh;
        private NavMeshDataInstance _navMeshInstance;
        private GameObject _stage;
        private Transform _father;
        private Light _beam;
        private bool _runningTest;
        private string _status = "Ready";

        private void Start()
        {
            if (!_zombiePrefab)
            {
                _status = "Assign the URP zombie prefab on Antagonist Playtest.";
                return;
            }

            _stage = new GameObject("Playtest stage");
            _stage.transform.SetParent(transform);
            Vector3 floorCenter = Vector3.down * 0.5f;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Arena floor";
            floor.transform.SetParent(_stage.transform);
            floor.transform.SetPositionAndRotation(floorCenter, Quaternion.identity);
            floor.transform.localScale = FloorSize;

            var bounds = new Bounds(Vector3.zero, new Vector3(28, 5, 24));
            var sources = new System.Collections.Generic.List<NavMeshBuildSource>
            {
                new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Box,
                    size = FloorSize,
                    transform = Matrix4x4.Translate(floorCenter)
                }
            };
            _navMesh = NavMeshBuilder.BuildNavMeshData(
                NavMesh.GetSettingsByIndex(0), sources, bounds, Vector3.zero, Quaternion.identity);
            if (!_navMesh)
            {
                _status = "Could not build the arena NavMesh.";
                return;
            }
            _navMeshInstance = NavMesh.AddNavMeshData(_navMesh);

            _father = SpawnZombie("Father (proximity stand-in)", FatherFar, 1.15f).transform;
            var flashlight = new GameObject("Test flashlight");
            flashlight.transform.SetParent(_stage.transform);
            flashlight.transform.position = new Vector3(0, 1.15f, -5);
            _beam = flashlight.AddComponent<Light>();
            _beam.type = LightType.Spot;
            _beam.range = BeamRange;
            _beam.spotAngle = 55f;
            _beam.intensity = 8f;
            _beam.shadows = LightShadows.Soft;
            _beam.enabled = false;

            for (int i = 0; i < _seekers.Length; i++)
            {
                _starts[i] = new Vector3((i - 1) * 1.1f, 0, 0);
                _retreats[i] = new Vector3((i - 1) * 7f, 0, 7f);
                var body = SpawnZombie($"Seeker {i + 1}", _starts[i], 0.7f);
                var agent = body.AddComponent<NavMeshAgent>();
                agent.speed = 5f;
                agent.acceleration = 24f;
                agent.angularSpeed = 900f;
                agent.stoppingDistance = 0.12f;
                _seekers[i] = agent;
            }
        }

        private GameObject SpawnZombie(string label, Vector3 position, float scale)
        {
            var body = Instantiate(_zombiePrefab, position, Quaternion.identity, _stage.transform);
            body.name = label;
            body.transform.localScale *= scale;
            foreach (var animator in body.GetComponentsInChildren<Animator>())
                animator.applyRootMotion = false;
            return body;
        }

        private void Update()
        {
            if (!_beam) return;
            for (int i = 0; i < _seekers.Length; i++)
            {
                var agent = _seekers[i];
                if (!agent.isOnNavMesh || agent.hasPath || agent.pathPending) continue;

                Vector3 position = agent.transform.position;
                bool fatherNear = (position - _father.position).sqrMagnitude <= FatherRadius * FatherRadius;
                bool inLight = IsExposed(position + Vector3.up * 0.8f);
                if (fatherNear || inLight)
                    agent.SetDestination(_retreats[i]);
            }
        }

        private bool IsExposed(Vector3 sample)
        {
            Vector3 delta = sample - _beam.transform.position;
            return _beam.enabled && delta.sqrMagnitude <= _beam.range * _beam.range
                && Vector3.Angle(_beam.transform.forward, delta) <= _beam.spotAngle * 0.5f
                && !Physics.Linecast(_beam.transform.position, sample, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore);
        }

        private void ResetArena(bool lightOn, bool fatherNear)
        {
            _beam.enabled = lightOn;
            _father.position = fatherNear ? FatherNear : FatherFar;
            for (int i = 0; i < _seekers.Length; i++)
            {
                var agent = _seekers[i];
                if (!agent.isOnNavMesh) continue;
                agent.ResetPath();
                agent.Warp(_starts[i]);
                agent.transform.rotation = Quaternion.identity;
            }
        }

        public void RunSmokeTest()
        {
            if (_beam && !_runningTest)
                StartCoroutine(CheckScatter());
        }

        private IEnumerator CheckScatter()
        {
            _runningTest = true;
            _status = "Running smoke test";
            string[] cases = { "dark / Father far", "light only", "Father only", "both cues" };
            var results = new System.Collections.Generic.List<string>();
            for (int test = 0; test < cases.Length; test++)
            {
                ResetArena((test & 1) != 0, (test & 2) != 0);
                yield return new WaitForSeconds(3f);
                bool passed = true;
                for (int i = 0; i < _seekers.Length; i++)
                {
                    Vector3 expected = test == 0 ? _starts[i] : _retreats[i];
                    passed &= _seekers[i].isOnNavMesh
                        && Vector3.Distance(_seekers[i].transform.position, expected) < 0.6f;
                }
                results.Add(cases[test] + (passed ? " PASS" : " FAIL"));
            }
            ResetArena(false, false);
            _status = string.Join(" | ", results);
            Debug.Log("Antagonist playtest: " + _status, this);
            _runningTest = false;
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(12, 12, Mathf.Max(200, Screen.width - 24), 155), GUI.skin.box);
            GUILayout.Label("Camp Ashwood — Antagonist Playtest");
            GUILayout.Label("Large zombie = Father stand-in. Small zombies = Seekers.");
            if (_beam)
            {
                GUI.enabled = !_runningTest;
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(_beam.enabled ? "Flashlight on" : "Flashlight off"))
                    _beam.enabled = !_beam.enabled;
                if (GUILayout.Button(_father.position == FatherNear ? "Father near" : "Father far"))
                    _father.position = _father.position == FatherNear ? FatherFar : FatherNear;
                if (GUILayout.Button("Reset")) ResetArena(false, false);
                if (GUILayout.Button("Run smoke test")) RunSmokeTest();
                GUILayout.EndHorizontal();
                GUI.enabled = true;
            }
            GUILayout.Label(_status);
            GUILayout.EndArea();
        }

        private void OnDestroy()
        {
            if (_navMeshInstance.valid) _navMeshInstance.Remove();
            if (_navMesh) Destroy(_navMesh);
        }
    }
}
