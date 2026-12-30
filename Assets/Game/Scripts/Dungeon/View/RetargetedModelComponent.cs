using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// Shows a humanoid model of its own skeleton in place of the fighter rig: every frame, after the rig has been animated and its arms
    /// solved, the rig's human pose is copied onto the model. Hitboxes and weapons stay on the rig, so the model's arms, which are not as
    /// long as the rig's, are then bent to put its wrists where the rig's are: the fist stays on the hilt.
    [DefaultExecutionOrder(10000)]
    public sealed class RetargetedModelComponent : MonoBehaviour
    {
        private static readonly HumanBodyBones[][] s_arms =
        {
            new[] { HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand },
            new[] { HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand }
        };
        /// The middle of the curled fingers: where the fist closes on a grip.
        private static readonly HumanBodyBones[][] s_fists =
        {
            new[] { HumanBodyBones.RightIndexIntermediate, HumanBodyBones.RightMiddleIntermediate, HumanBodyBones.RightRingIntermediate, HumanBodyBones.RightLittleIntermediate },
            new[] { HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.LeftMiddleIntermediate, HumanBodyBones.LeftRingIntermediate, HumanBodyBones.LeftLittleIntermediate }
        };

        [SerializeField]
        private Animator _source;

        [SerializeField]
        private Avatar _avatar;

        [SerializeField]
        private Transform _model;

        [SerializeField, Range(0f, 1f), Tooltip("How badly the model limps on its right leg: the leg swings stiff and wide, the body sinks onto it")]
        private float _limp;

        private HumanPoseHandler _sourceHandler;
        private HumanPoseHandler _targetHandler;
        private HumanPose _pose;
        private Transform[][] _modelArms;
        private Transform[] _sourceHands;
        private Transform[][] _modelFists;
        private Transform[][] _sourceFists;
        private Transform _leftFoot;
        private Transform _rightFoot;
        private Transform[] _limpBones;
        private Transform _leftToeTip;
        private Transform _rightToeTip;
        private bool _isStill;

        private void Awake()
        {
            _sourceHandler = new HumanPoseHandler(_source.avatar, _source.transform);
            _targetHandler = new HumanPoseHandler(_avatar, _model);
            _modelArms = System.Array.ConvertAll(s_arms, arm => System.Array.ConvertAll(arm, FindModelBone));
            _sourceHands = System.Array.ConvertAll(s_arms, arm => _source.GetBoneTransform(arm[2]));
            _modelFists = System.Array.ConvertAll(s_fists, fist => System.Array.ConvertAll(fist, FindModelBone));
            _sourceFists = System.Array.ConvertAll(s_fists, fist => System.Array.ConvertAll(fist, _source.GetBoneTransform));
            _leftFoot = _source.GetBoneTransform(HumanBodyBones.LeftFoot);
            _rightFoot = _source.GetBoneTransform(HumanBodyBones.RightFoot);
            _limpBones = System.Array.ConvertAll(new[] { HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.Spine,
                HumanBodyBones.Head, HumanBodyBones.LeftFoot }, FindModelBone);
            _leftToeTip = FindToeTip(HumanBodyBones.LeftToes);
            _rightToeTip = FindToeTip(HumanBodyBones.RightToes);
        }

        private void LateUpdate()
        {
            // A rig whose animator is off stands still: its last pose is copied once and kept.
            if (_isStill && !_source.enabled)
                return;

            _isStill = !_source.enabled;
            _sourceHandler.GetHumanPose(ref _pose);
            _targetHandler.SetHumanPose(ref _pose);

            if (_limp > 0f)
                Limp();

            // The model's hand is smaller than the rig's: its wrist goes where its fist closes on the rig's grip, not onto the rig's wrist.
            // The hand keeps its turn through the reach, so the fist stays as far from the wrist as it is now.
            for (int i = 0; i < _modelArms.Length; i++)
            {
                Vector3 target = _sourceHands[i].position;

                if (System.Array.TrueForAll(_modelFists[i], bone => bone != null) && System.Array.TrueForAll(_sourceFists[i], bone => bone != null))
                    target += Center(_sourceFists[i]) - _sourceHands[i].position - (Center(_modelFists[i]) - _modelArms[i][2].position);

                Reach(_modelArms[i], target);
            }
        }

        private void OnDestroy()
        {
            _sourceHandler?.Dispose();
            _targetHandler?.Dispose();
        }

        private Transform FindModelBone(HumanBodyBones bone)
        {
            string humanName = HumanTrait.BoneName[(int)bone];
            string boneName = System.Array.Find(_avatar.humanDescription.human, human => human.humanName == humanName).boneName;

            return System.Array.Find(_model.GetComponentsInChildren<Transform>(true), child => child.name == boneName);
        }

        private Transform FindToeTip(HumanBodyBones toes)
        {
            Transform bone = FindModelBone(toes);

            return bone.childCount > 0 ? bone.GetChild(0) : bone;
        }

        private static Vector3 Center(Transform[] bones)
        {
            Vector3 sum = Vector3.zero;

            foreach (Transform bone in bones)
                sum += bone.position;

            return sum / bones.Length;
        }

        /// The rig's step tells which leg is up: while the right foot swings it stays nearly straight and goes round to the side, while it
        /// carries the body the body sinks over it. Standing still, both feet are down and nothing changes. Bones are turned after the pose is
        /// set (a muscle would move the hips with the centre of mass and slide the feet).
        private void Limp()
        {
            const float StepHeight = 0.12f;
            float lift = (_rightFoot.position.y - _leftFoot.position.y) / StepHeight;
            float swing = Mathf.SmoothStep(0f, 1f, lift) * _limp;
            float lean = Mathf.SmoothStep(0f, 1f, -lift) * _limp - swing * 0.5f;
            Vector3 forward = _model.forward;
            Transform thigh = _limpBones[0];
            Transform shin = _limpBones[1];
            Transform foot = _limpBones[2];
            Quaternion footRotation = foot.rotation;
            // The foot keeps its turn, so its toes stay this far under the ankle: they have to clear the floor too.
            float toes = foot.position.y - _rightToeTip.position.y;
            float floor = Mathf.Max(_limpBones[5].position.y, _leftToeTip.position.y + toes) + 0.02f;

            thigh.rotation = Quaternion.AngleAxis(14f * swing, forward) * thigh.rotation;
            Quaternion shinRotation = shin.rotation;
            Quaternion unbend = Quaternion.Inverse(Quaternion.FromToRotation(shin.position - thigh.position, foot.position - shin.position));

            // The stiff leg only straightens as far as its foot clears the floor the other foot stands on.
            float low = 0f;
            float high = 0.6f * swing;

            for (int i = 0; i < 6 && high - low > 0.01f; i++)
            {
                float share = i == 0 ? high : (low + high) * 0.5f;
                shin.rotation = Quaternion.Slerp(Quaternion.identity, unbend, share) * shinRotation;

                if (foot.position.y >= floor)
                    low = share;
                else
                    high = share;
            }

            shin.rotation = Quaternion.Slerp(Quaternion.identity, unbend, low) * shinRotation;
            foot.rotation = footRotation;
            _limpBones[3].rotation = Quaternion.AngleAxis(-9f * lean, forward) * _limpBones[3].rotation;
            _limpBones[4].rotation = Quaternion.AngleAxis(6f * lean, forward) * _limpBones[4].rotation;
        }

        /// Two-bone reach: the elbow opens or closes to the distance, then the upper arm swings the wrist onto the target. The hand keeps the
        /// turn it was copied with.
        private static void Reach(Transform[] arm, Vector3 target)
        {
            Transform upper = arm[0];
            Transform lower = arm[1];
            Transform hand = arm[2];
            Quaternion handRotation = hand.rotation;
            float upperLength = Vector3.Distance(upper.position, lower.position);
            float lowerLength = Vector3.Distance(lower.position, hand.position);
            float distance = Mathf.Clamp(Vector3.Distance(upper.position, target), Mathf.Abs(upperLength - lowerLength) + 0.001f, upperLength + lowerLength - 0.001f);
            Vector3 toUpper = upper.position - lower.position;
            Vector3 toHand = hand.position - lower.position;
            Vector3 bend = Vector3.Cross(toUpper, toHand);

            if (bend.sqrMagnitude > 1e-8f)
            {
                float cosine = (upperLength * upperLength + lowerLength * lowerLength - distance * distance) / (2f * upperLength * lowerLength);
                float elbow = Mathf.Acos(Mathf.Clamp(cosine, -1f, 1f)) * Mathf.Rad2Deg;
                lower.rotation = Quaternion.AngleAxis(elbow - Vector3.Angle(toUpper, toHand), bend.normalized) * lower.rotation;
            }

            upper.rotation = Quaternion.FromToRotation(hand.position - upper.position, target - upper.position) * upper.rotation;
            hand.rotation = handRotation;
        }
    }
}
