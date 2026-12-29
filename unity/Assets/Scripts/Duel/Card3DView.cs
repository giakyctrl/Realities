using Realities.Core.Cards;
using Realities.Core.Duel;
using Realities.Unity.Visuals;
using UnityEngine;

namespace Realities.Unity.Duel
{
    public sealed class Card3DView : MonoBehaviour
    {
        private const float CardWidth = 0.21f;
        private const float CardHeight = 0.294f;
        private const float CardThickness = 0.007f;

        private TextMesh _titleText;
        private TextMesh _atkText;
        private TextMesh _defText;
        private TextMesh _typeText;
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

        public void Initialize(CardInstance card)
        {
            Card = card;
            name = "Card3D_" + card.Definition.Id + "_" + card.InstanceId;

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "CardEdge";
            body.transform.SetParent(transform, false);
            body.transform.localScale = new Vector3(CardWidth, CardHeight, CardThickness);
            body.GetComponent<Renderer>().material = BonelliMaterialFactory.CreateInkedMaterial(
                BonelliMaterialFactory.InkBlack,
                0.002f,
                0f
            );
            Object.Destroy(body.GetComponent<Collider>());

            // Front artwork quad (facing -Z in local card space).
            var front = GameObject.CreatePrimitive(PrimitiveType.Quad);
            front.name = "CardFront";
            front.transform.SetParent(transform, false);
            front.transform.localPosition = new Vector3(0f, 0f, -CardThickness * 0.56f);
            front.transform.localScale = new Vector3(CardWidth - 0.006f, CardHeight - 0.006f, 1f);
            front.GetComponent<Renderer>().material = BonelliMaterialFactory.CreateCardFaceMaterial(
                ComicCardArtGenerator.GetFrontTexture(card.Definition)
            );
            Object.Destroy(front.GetComponent<Collider>());

            // Back artwork quad (facing +Z).
            var back = GameObject.CreatePrimitive(PrimitiveType.Quad);
            back.name = "CardBack";
            back.transform.SetParent(transform, false);
            back.transform.localPosition = new Vector3(0f, 0f, CardThickness * 0.56f);
            back.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            back.transform.localScale = new Vector3(CardWidth - 0.006f, CardHeight - 0.006f, 1f);
            back.GetComponent<Renderer>().material = BonelliMaterialFactory.CreateCardFaceMaterial(
                ComicCardArtGenerator.GetBackTexture()
            );
            Object.Destroy(back.GetComponent<Collider>());

            BuildFaceLabels(card.Definition);

            var col = gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(CardWidth, CardHeight, 0.025f);

            _targetPosition = transform.position;
            _targetRotation = transform.rotation;
            _targetScale = transform.localScale;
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
                _atkText.text = "ATK " + currentAttack;
                if (currentAttack > baseAttack)
                {
                    _atkText.color = new Color(0.75f, 1.0f, 0.55f);
                }
                else if (currentAttack < baseAttack)
                {
                    _atkText.color = new Color(1.0f, 0.72f, 0.65f);
                }
                else
                {
                    _atkText.color = Color.white;
                }
            }

            if (_defText != null)
            {
                _defText.text = "DEF " + currentDefense;
                if (currentDefense > baseDefense)
                {
                    _defText.color = new Color(0.75f, 1.0f, 0.55f);
                }
                else if (currentDefense < baseDefense)
                {
                    _defText.color = new Color(1.0f, 0.72f, 0.65f);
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

            _titleText = CreateText(
                "TitleText",
                new Vector3(0f, CardHeight * 0.405f, faceZ),
                Truncate(def.Name, 18),
                30,
                0.0044f,
                Color.white
            );

            if (def.CardType == CardType.Character)
            {
                _atkText = CreateText(
                    "AtkText",
                    new Vector3(-CardWidth * 0.21f, -CardHeight * 0.40f, faceZ),
                    "ATK " + def.Attack,
                    30,
                    0.0042f,
                    Color.white
                );
                _defText = CreateText(
                    "DefText",
                    new Vector3(CardWidth * 0.21f, -CardHeight * 0.40f, faceZ),
                    "DEF " + def.Defense,
                    30,
                    0.0042f,
                    Color.white
                );
            }
            else
            {
                _typeText = CreateText(
                    "TypeText",
                    new Vector3(0f, -CardHeight * 0.40f, faceZ),
                    "MAGIA",
                    30,
                    0.0046f,
                    Color.white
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
