using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// A skeleton that falls apart when it dies: its model is cut along its bones into loose pieces (skull, ribs, pelvis, limb bones) that
    /// fly apart with the weapon and lie where they land. Local on every client and read off health; a body met already dead (late join)
    /// only drops its bones where it stood. Bones with loot among them lie until it is taken.
    public sealed class BoneBurstComponent : NetworkBehaviour
    {
        private const float SettleTime = 6f;
        private const float LieTime = 60f;
        private const float SinkTime = 4f;
        private const float SinkDepth = 0.6f;
        private const float PieceMass = 1f;

        private static readonly HumanBodyBones[] s_pieces =
        {
            HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.Head,
            HumanBodyBones.LeftShoulder, HumanBodyBones.RightShoulder, HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm,
            HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.RightHand,
            HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg,
            HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot
        };

        [SerializeField]
        private MonsterComponent _monster;

        [SerializeField]
        private Transform _model;

        [SerializeField]
        private Avatar _avatar;

        [SerializeField, Tooltip("The fighter rig: the weapons in its hands fly off with the bones")]
        private Transform _rig;

        [SerializeField]
        private PhysicsMaterial _material;

        [SerializeField]
        private int _layer;

        [SerializeField, Tooltip("Metres per second the pieces fly apart at, min..max")]
        private Vector2 _speed = new(1f, 2.2f);

        private readonly List<Rigidbody> _bodies = new();
        private readonly List<Mesh> _meshes = new();
        private Transform _pile;
        private float _settleTime;
        private float _sinkTime;
        private bool _wasAlive;
        private bool _isBurst;

        private void Update()
        {
            // After lying a minute the bones sink into the floor and are gone.
            if (_pile != null && Time.time >= _sinkTime && _bodies.Count == 0)
            {
                if (HasLoot())
                {
                    _sinkTime = Time.time + SettleTime;

                    return;
                }

                _pile.position += Vector3.down * (SinkDepth / SinkTime * Time.deltaTime);

                if (Time.time >= _sinkTime + SinkTime)
                    Destroy(_pile.gameObject);
            }

            if (_bodies.Count == 0 || Time.time < _settleTime)
                return;

            // The bones stay as plain meshes: nothing left to simulate.
            foreach (Rigidbody body in _bodies)
            {
                Destroy(body.GetComponent<Collider>());
                Destroy(body);
            }

            _bodies.Clear();
            // Part of the body again: the rim of a corpse to search is drawn around its renderers.
            _pile.SetParent(transform, true);
        }

        private void OnDestroy()
        {
            if (_pile != null)
                Destroy(_pile.gameObject);

            foreach (Mesh mesh in _meshes)
                Destroy(mesh);
        }

        public override void Spawned()
        {
            _wasAlive = _monster.Fighter.Health.IsAlive;
        }

        public override void Render()
        {
            bool isAlive = _monster.Fighter.Health.IsAlive;

            if (!isAlive && !_isBurst)
                Burst(_wasAlive);

            _wasAlive = isAlive;
        }

        private bool HasLoot()
        {
            return _monster.Corpse != null && _monster.Corpse.Inventory.CountItems() > 0;
        }

        private void Burst(bool isFlying)
        {
            _isBurst = true;
            _settleTime = Time.time + SettleTime;
            _sinkTime = Time.time + LieTime;
            _pile = new GameObject($"{name} Bones").transform;
            Dictionary<Transform, int> groups = MapBones();
            Vector3 center = Bone(HumanBodyBones.Hips).position;

            foreach (SkinnedMeshRenderer skinned in _model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (skinned.enabled)
                    Split(skinned, groups);

                skinned.enabled = false;
            }

            foreach (Renderer renderer in _model.GetComponentsInChildren<Renderer>())
                Detach(renderer);

            foreach (Renderer renderer in _rig.GetComponentsInChildren<Renderer>())
                Detach(renderer);

            foreach (Rigidbody body in _bodies)
            {
                if (!isFlying)
                    continue;

                Vector3 away = body.position - center;
                away.y = Mathf.Max(away.y, 0f);
                body.linearVelocity = (away.sqrMagnitude > 1e-4f ? away.normalized : Random.onUnitSphere) * Random.Range(_speed.x, _speed.y)
                                      + Vector3.up * Random.Range(0.5f, 1.5f) + Random.insideUnitSphere * 0.4f;
                body.angularVelocity = Random.insideUnitSphere * 10f;
            }
        }

        /// Every bone of the model belongs to the nearest piece bone at or above it: fingers go with the hand, the jaw with the skull.
        private Dictionary<Transform, int> MapBones()
        {
            Dictionary<Transform, int> groups = new();

            for (int i = 0; i < s_pieces.Length; i++)
            {
                Transform bone = Bone(s_pieces[i]);

                if (bone != null)
                    groups[bone] = i;
            }

            return groups;
        }

        private Transform Bone(HumanBodyBones bone)
        {
            string humanName = HumanTrait.BoneName[(int)bone];
            HumanBone human = System.Array.Find(_avatar.humanDescription.human, h => h.humanName == humanName);

            return string.IsNullOrEmpty(human.boneName) ? null : FindChild(_model, human.boneName);
        }

        private static Transform FindChild(Transform parent, string childName)
        {
            foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == childName)
                    return child;
            }

            return null;
        }

        /// Cuts the posed mesh into one piece per bone group: a triangle goes with the group of its first vertex's heaviest bone.
        private void Split(SkinnedMeshRenderer skinned, Dictionary<Transform, int> groups)
        {
            Mesh posed = new Mesh();
            skinned.BakeMesh(posed, true);
            Vector3[] vertices = posed.vertices;
            Vector3[] normals = posed.normals;
            Vector2[] uvs = posed.uv;
            int[] triangles = posed.triangles;
            BoneWeight[] weights = skinned.sharedMesh.boneWeights;
            Transform[] bones = skinned.bones;
            int[] boneGroups = new int[bones.Length];

            for (int i = 0; i < bones.Length; i++)
            {
                Transform bone = bones[i];
                int group = 0;

                while (bone != null && !groups.TryGetValue(bone, out group))
                    bone = bone.parent;

                boneGroups[i] = bone != null ? group : 0;
            }

            List<int>[] pieceTriangles = new List<int>[s_pieces.Length];

            for (int t = 0; t < triangles.Length; t += 3)
            {
                int group = weights.Length > 0 ? boneGroups[weights[triangles[t]].boneIndex0] : 0;
                (pieceTriangles[group] ??= new List<int>()).AddRange(new[] { triangles[t], triangles[t + 1], triangles[t + 2] });
            }

            foreach (List<int> piece in pieceTriangles)
            {
                if (piece != null)
                    AddPiece(skinned, piece, vertices, normals, uvs);
            }

            Destroy(posed);
        }

        private void AddPiece(SkinnedMeshRenderer skinned, List<int> triangles, Vector3[] vertices, Vector3[] normals, Vector2[] uvs)
        {
            Dictionary<int, int> remap = new();
            List<Vector3> pieceVertices = new();
            List<Vector3> pieceNormals = new();
            List<Vector2> pieceUvs = new();
            Vector3 centroid = Vector3.zero;

            for (int i = 0; i < triangles.Count; i++)
            {
                if (!remap.TryGetValue(triangles[i], out int index))
                {
                    index = pieceVertices.Count;
                    remap[triangles[i]] = index;
                    pieceVertices.Add(vertices[triangles[i]]);
                    pieceNormals.Add(normals.Length > 0 ? normals[triangles[i]] : Vector3.up);
                    pieceUvs.Add(uvs.Length > 0 ? uvs[triangles[i]] : Vector2.zero);
                    centroid += vertices[triangles[i]];
                }

                triangles[i] = index;
            }

            centroid /= pieceVertices.Count;

            for (int i = 0; i < pieceVertices.Count; i++)
                pieceVertices[i] -= centroid;

            Mesh mesh = new Mesh { indexFormat = pieceVertices.Count > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(pieceVertices);
            mesh.SetNormals(pieceNormals);
            mesh.SetUVs(0, pieceUvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();

            // A baked mesh is scaled but not turned or moved: the piece stands where the renderer is, turned like it.
            Transform frame = skinned.transform;
            _meshes.Add(mesh);
            AddBody(mesh, skinned.sharedMaterials[0], skinned, frame.position + frame.rotation * centroid, frame.rotation, Vector3.one);
        }

        /// A rigid part (a helmet, a weapon) flies off whole.
        private void Detach(Renderer renderer)
        {
            if (!renderer.enabled || !renderer.gameObject.activeInHierarchy)
                return;

            renderer.enabled = false;

            if (renderer is MeshRenderer && renderer.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null)
                AddBody(filter.sharedMesh, renderer.sharedMaterial, renderer, renderer.transform.position, renderer.transform.rotation, renderer.transform.lossyScale);
        }

        private void AddBody(Mesh mesh, Material material, Renderer source, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            GameObject piece = new GameObject("Bone") { layer = _layer };
            piece.transform.SetParent(_pile, false);
            piece.transform.SetPositionAndRotation(position, rotation);
            piece.transform.localScale = scale;
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = piece.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = source.shadowCastingMode;
            renderer.lightProbeUsage = source.lightProbeUsage;
            piece.AddComponent<BoxCollider>().sharedMaterial = _material;
            Rigidbody body = piece.AddComponent<Rigidbody>();
            body.mass = PieceMass;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            _bodies.Add(body);
        }
    }
}
