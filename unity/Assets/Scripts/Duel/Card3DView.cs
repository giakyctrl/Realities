using Realities.Core.Cards;
using Realities.Core.Duel;
using Realities.Unity.Visuals;
using UnityEngine;

namespace Realities.Unity.Duel
{
    public sealed class Card3DView : MonoBehaviour
    {
        private const float CardWidth = 0.22f;
        private const float CardHeight = 0.308f;
        private const float CardThickness = 0.006f;
        private const float CornerRadius = 0.015f;

        private Renderer _frontRenderer;
        private TextMesh _titleText;
        private TextMesh _titleShadow;
        private TextMesh _atkText;
        private TextMesh _atkShadow;
        private TextMesh _defText;
        private TextMesh _defShadow;
        private TextMesh _typeText;
        private TextMesh _transformBadge;
        private Vector3 _targetPosition;
        private Quaternion _targetRotation;
        private Vector3 _targetScale = Vector3.one;
        private float _moveSpeed = 12f;
        private bool _poseLockedByAnimation;

        public CardInstance Card { get; private set; }
        public int InstanceId
        {
            get { return Card != null ? Card.InstanceId : -1; }
        }
        public bool IsInHand { get; set; }
        public bool IsHovered { get; set; }
        public bool IsSelected { get; set; }

        public void Initialize(CardInstance card, int requiredCrystals = -1)
        {
            Card = card;
            var def = card.Definition;
            name = "Card3D_" + def.Id + "_" + card.InstanceId;

            var body = new GameObject("CardEdge");
            body.transform.SetParent(transform, false);
            body.AddComponent<MeshFilter>().sharedMesh =
                ProceduralMeshBuilder.GetRoundedCardBodyMesh(
                    CardWidth,
                    CardHeight,
                    CardThickness,
                    CornerRadius,
                    5
                );
            body.AddComponent<MeshRenderer>().material = BonelliMaterialFactory.CreateInkedMaterial(
                BonelliMaterialFactory.InkBlack,
                0.0015f,
                0f
            );

            var faceMesh = ProceduralMeshBuilder.GetRoundedCardFaceMesh(
                CardWidth - 0.004f,
                CardHeight - 0.004f,
                CornerRadius - 0.001f,
                5
            );

            // Front artwork face (facing -Z in local card space).
            var front = new GameObject("CardFront");
            front.transform.SetParent(transform, false);
            front.transform.localPosition = new Vector3(0f, 0f, -CardThickness * 0.54f);
            front.AddComponent<MeshFilter>().sharedMesh = faceMesh;
            _frontRenderer = front.AddComponent<MeshRenderer>();
            _frontRenderer.material = BonelliMaterialFactory.CreateCardFaceMaterial(
                ComicCardArtGenerator.GetFrontTexture(def, requiredCrystals)
            );

            // Back artwork face (facing +Z).
            var back = new GameObject("CardBack");
            back.transform.SetParent(transform, false);
            back.transform.localPosition = new Vector3(0f, 0f, CardThickness * 0.54f);
            back.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            back.AddComponent<MeshFilter>().sharedMesh = faceMesh;
            back.AddComponent<MeshRenderer>().material =
                BonelliMaterialFactory.CreateCardFaceMaterial(
                    ComicCardArtGenerator.GetBackTexture()
                );

            BuildFaceLabels(def);

            var col = gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(CardWidth, CardHeight, 0.025f);

            _targetPosition = transform.position;
            _targetRotation = transform.rotation;
            _targetScale = transform.localScale;
        }

        public void RefreshDefinition(CardDefinition def, int requiredCrystals = -1)
        {
            if (_frontRenderer != null)
            {
                _frontRenderer.material = BonelliMaterialFactory.CreateCardFaceMaterial(
                    ComicCardArtGenerator.GetFrontTexture(def, requiredCrystals)
                );
            }

            var hasRightBadge = def.CardType != CardType.Spell;
            var title = Truncate(def.Name, hasRightBadge ? 15 : 18);
            if (_titleText != null)
            {
                _titleText.text = title;
            }

            if (_titleShadow != null)
            {
                _titleShadow.text = title;
            }

            if (_transformBadge != null)
            {
                _transformBadge.text = def.TransformOptionIds.Count > 0 ? "⟲ ANELLO" : string.Empty;
            }

            UpdateLiveStats(def.Attack, def.Defense, def.Attack, def.Defense);
        }

        public void SetTargetPose(
            Vector3 position,
            Quaternion rotation,
            Vector3 scale,
            float speed = 12f
        )
        {
            _targetPosition = position;
            _targetRotation = rotation;
            _targetScale = scale;
            _moveSpeed = speed;
        }

        public void SnapToPose(Vector3 position, Quaternion rotation, Vector3 scale)
        {
            _targetPosition = position;
            _targetRotation = rotation;
            _targetScale = scale;
            transform.position = position;
            transform.rotation = rotation;
            transform.localScale = scale;
        }

        public void SetAnimationLock(bool locked)
        {
            _poseLockedByAnimation = locked;
        }

        public void UpdateLiveStats(
            int currentAttack,
            int currentDefense,
            int baseAttack,
            int baseDefense
        )
        {
            if (_atkText != null)
            {
                var str = "ATK " + currentAttack;
                _atkText.text = str;
                if (_atkShadow != null)
                {
                    _atkShadow.text = str;
                }

                if (currentAttack > baseAttack)
                {
                    _atkText.color = new Color(0.70f, 1.0f, 0.56f);
                }
                else if (currentAttack < baseAttack)
                {
                    _atkText.color = new Color(1.0f, 0.68f, 0.62f);
                }
                else
                {
                    _atkText.color = Color.white;
                }
            }

            if (_defText != null)
            {
                var str = "DEF " + currentDefense;
                _defText.text = str;
                if (_defShadow != null)
                {
                    _defShadow.text = str;
                }

                if (currentDefense > baseDefense)
                {
                    _defText.color = new Color(0.70f, 1.0f, 0.56f);
                }
                else if (currentDefense < baseDefense)
                {
                    _defText.color = new Color(1.0f, 0.68f, 0.62f);
                }
                else
                {
                    _defText.color = Color.white;
                }
            }
        }

        private void Update()
        {
            if (_poseLockedByAnimation)
            {
                return;
            }

            var t = Mathf.Clamp01(Time.deltaTime * _moveSpeed);
            transform.position = Vector3.Lerp(transform.position, _targetPosition, t);
            transform.rotation = Quaternion.Slerp(transform.rotation, _targetRotation, t);
            transform.localScale = Vector3.Lerp(transform.localScale, _targetScale, t);
        }

        private void BuildFaceLabels(CardDefinition def)
        {
            var faceZ = -CardThickness * 0.68f;
            var titleOffsetX = -0.022f;
            var titleStr = Truncate(def.Name, 15);

            _titleShadow = CreateText(
                "TitleShadow",
                new Vector3(titleOffsetX + 0.0014f, CardHeight * 0.412f - 0.0014f, faceZ + 0.0004f),
                titleStr,
                96,
                0.001275f,
                new Color(0.04f, 0.04f, 0.06f, 0.92f)
            );
            _titleText = CreateText(
                "TitleText",
                new Vector3(titleOffsetX, CardHeight * 0.412f, faceZ),
                titleStr,
                96,
                0.001275f,
                new Color(0.99f, 0.97f, 0.92f)
            );

            if (def.CardType == CardType.Character)
            {
                _atkShadow = CreateText(
                    "AtkShadow",
                    new Vector3(
                        -CardWidth * 0.225f + 0.0012f,
                        -CardHeight * 0.402f - 0.0012f,
                        faceZ + 0.0004f
                    ),
                    "ATK " + def.Attack,
                    96,
                    0.001275f,
                    new Color(0.05f, 0.04f, 0.05f, 0.95f)
                );
                _atkText = CreateText(
                    "AtkText",
                    new Vector3(-CardWidth * 0.225f, -CardHeight * 0.402f, faceZ),
                    "ATK " + def.Attack,
                    96,
                    0.001275f,
                    Color.white
                );
                _defShadow = CreateText(
                    "DefShadow",
                    new Vector3(
                        CardWidth * 0.225f + 0.0012f,
                        -CardHeight * 0.402f - 0.0012f,
                        faceZ + 0.0004f
                    ),
                    "DEF " + def.Defense,
                    96,
                    0.001275f,
                    new Color(0.05f, 0.04f, 0.05f, 0.95f)
                );
                _defText = CreateText(
                    "DefText",
                    new Vector3(CardWidth * 0.225f, -CardHeight * 0.402f, faceZ),
                    "DEF " + def.Defense,
                    96,
                    0.001275f,
                    Color.white
                );

                _transformBadge = CreateText(
                    "TransformBadge",
                    new Vector3(0f, -CardHeight * 0.296f, faceZ),
                    def.TransformOptionIds.Count > 0 ? "⟲ ANELLO" : string.Empty,
                    80,
                    0.0011f,
                    new Color(0.42f, 1.0f, 0.68f)
                );
            }
            else
            {
                _typeText = CreateText(
                    "TypeText",
                    new Vector3(0f, -CardHeight * 0.402f, faceZ),
                    "MAGIA",
                    96,
                    0.0014f,
                    new Color(0.99f, 0.95f, 0.84f)
                );
            }
        }

        private TextMesh CreateText(
            string goName,
            Vector3 localPos,
            string text,
            int fontSize,
            float charSize,
            Color color
        )
        {
            var go = new GameObject(goName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            var mesh = go.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.fontSize = fontSize;
            mesh.characterSize = charSize;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.fontStyle = FontStyle.Bold;
            mesh.color = color;
            return mesh;
        }

        private static string Truncate(string value, int maxLen)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= maxLen)
            {
                return value;
            }

            return value.Substring(0, maxLen - 1) + "…";
        }
    }
}
