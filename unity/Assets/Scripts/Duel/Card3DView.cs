using Realities.Core.Cards;
using Realities.Core.Duel;
using Realities.Unity.Visuals;
using UnityEngine;
using UnityEngine.Rendering;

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
        private TextMesh _typeBadgeText;
        private TextMesh _costText;
        private TextMesh _metaText;
        private TextMesh _descText;
        private TextMesh _atkText;
        private TextMesh _defText;
        private TextMesh _nonUnitBannerText;
        private Vector3 _targetPosition;
        private Quaternion _targetRotation;
        private Vector3 _targetScale = Vector3.one;
        private float _moveSpeed = 12f;
        private bool _poseLockedByAnimation;
        private bool _poseSettled = true;

        private bool _statsInitialized;
        private int _lastAtk;
        private int _lastDef;
        private int _lastBaseAtk;
        private int _lastBaseDef;
        private int _lastWeight;
        private int _lastBaseWeight;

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
            var bodyRenderer = body.AddComponent<MeshRenderer>();
            bodyRenderer.sharedMaterial = BonelliMaterialFactory.GetSharedCardEdgeMaterial();
            bodyRenderer.shadowCastingMode = ShadowCastingMode.Off;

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
            _frontRenderer.sharedMaterial = BonelliMaterialFactory.CreateCardFaceMaterial(
                ComicCardArtGenerator.GetFrontTexture(def, requiredCrystals)
            );
            _frontRenderer.shadowCastingMode = ShadowCastingMode.Off;

            // Back artwork face (facing +Z).
            var back = new GameObject("CardBack");
            back.transform.SetParent(transform, false);
            back.transform.localPosition = new Vector3(0f, 0f, CardThickness * 0.54f);
            back.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            back.AddComponent<MeshFilter>().sharedMesh = faceMesh;
            var backRenderer = back.AddComponent<MeshRenderer>();
            backRenderer.sharedMaterial = BonelliMaterialFactory.CreateCardFaceMaterial(
                ComicCardArtGenerator.GetBackTexture()
            );
            backRenderer.shadowCastingMode = ShadowCastingMode.Off;

            BuildFaceLabels(def, requiredCrystals);

            var col = gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(CardWidth, CardHeight, 0.025f);

            _targetPosition = transform.position;
            _targetRotation = transform.rotation;
            _targetScale = transform.localScale;
            _poseSettled = true;
            _statsInitialized = true;
            _lastAtk = def.Attack;
            _lastDef = def.Defense;
            _lastBaseAtk = def.Attack;
            _lastBaseDef = def.Defense;
            _lastWeight = def.Weight;
            _lastBaseWeight = def.Weight;
        }

        public void RefreshDefinition(CardDefinition def, int requiredCrystals = -1)
        {
            if (_frontRenderer != null)
            {
                _frontRenderer.sharedMaterial = BonelliMaterialFactory.CreateCardFaceMaterial(
                    ComicCardArtGenerator.GetFrontTexture(def, requiredCrystals)
                );
            }

            if (_titleText != null)
            {
                _titleText.text = Truncate(def.Name, 17);
            }

            if (_typeBadgeText != null)
            {
                _typeBadgeText.text = def.CardType.ToItalianLabel();
            }

            if (_costText != null)
            {
                _costText.text = FormatCostLabel(def, requiredCrystals);
            }

            if (_descText != null)
            {
                _descText.text = WrapText(def.Description, 30, 3);
            }

            _statsInitialized = false;
            UpdateLiveStats(
                def.Attack,
                def.Defense,
                def.Attack,
                def.Defense,
                def.Weight,
                def.Weight
            );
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

            if (
                (transform.position - position).sqrMagnitude > 1e-7f
                || Quaternion.Angle(transform.rotation, rotation) > 0.05f
                || (transform.localScale - scale).sqrMagnitude > 1e-7f
            )
            {
                _poseSettled = false;
            }
        }

        public void SnapToPose(Vector3 position, Quaternion rotation, Vector3 scale)
        {
            _targetPosition = position;
            _targetRotation = rotation;
            _targetScale = scale;
            transform.position = position;
            transform.rotation = rotation;
            transform.localScale = scale;
            _poseSettled = true;
        }

        public void SetAnimationLock(bool locked)
        {
            _poseLockedByAnimation = locked;
            if (!locked)
            {
                _poseSettled = false;
            }
        }

        public void UpdateLiveStats(
            int currentAttack,
            int currentDefense,
            int baseAttack,
            int baseDefense,
            int currentWeight,
            int baseWeight
        )
        {
            if (
                _statsInitialized
                && _lastAtk == currentAttack
                && _lastDef == currentDefense
                && _lastBaseAtk == baseAttack
                && _lastBaseDef == baseDefense
                && _lastWeight == currentWeight
                && _lastBaseWeight == baseWeight
            )
            {
                return;
            }

            _statsInitialized = true;
            _lastAtk = currentAttack;
            _lastDef = currentDefense;
            _lastBaseAtk = baseAttack;
            _lastBaseDef = baseDefense;
            _lastWeight = currentWeight;
            _lastBaseWeight = baseWeight;

            var def = Card != null ? Card.Definition : null;
            if (def != null && def.IsUnit && _metaText != null)
            {
                _metaText.text = def.Race + " · " + def.CardClass + " · P:" + currentWeight;
                if (currentWeight < baseWeight)
                {
                    _metaText.color = new Color(0.42f, 0.96f, 0.91f);
                }
                else if (currentWeight > baseWeight)
                {
                    _metaText.color = new Color(0.95f, 0.56f, 0.34f);
                }
                else
                {
                    _metaText.color = new Color(0.91f, 0.85f, 0.72f);
                }
            }

            if (_atkText != null)
            {
                _atkText.text = "ATK: " + currentAttack;
                if (currentAttack > baseAttack)
                {
                    _atkText.color = new Color(0.42f, 0.96f, 0.91f);
                }
                else if (currentAttack < baseAttack)
                {
                    _atkText.color = new Color(1.0f, 0.47f, 0.41f);
                }
                else
                {
                    _atkText.color = new Color(0.94f, 0.89f, 0.77f);
                }
            }

            if (_defText != null)
            {
                _defText.text = "DEF: " + currentDefense;
                if (currentDefense > baseDefense)
                {
                    _defText.color = new Color(0.42f, 0.96f, 0.91f);
                }
                else if (currentDefense < baseDefense)
                {
                    _defText.color = new Color(1.0f, 0.47f, 0.41f);
                }
                else
                {
                    _defText.color = new Color(0.94f, 0.89f, 0.77f);
                }
            }
        }

        private void Update()
        {
            if (_poseLockedByAnimation || _poseSettled)
            {
                return;
            }

            var t = Mathf.Clamp01(Time.deltaTime * _moveSpeed);
            var nextPos = Vector3.Lerp(transform.position, _targetPosition, t);
            var nextRot = Quaternion.Slerp(transform.rotation, _targetRotation, t);
            var nextScale = Vector3.Lerp(transform.localScale, _targetScale, t);

            if (
                (nextPos - _targetPosition).sqrMagnitude <= 1e-6f
                && Quaternion.Angle(nextRot, _targetRotation) <= 0.05f
                && (nextScale - _targetScale).sqrMagnitude <= 1e-6f
            )
            {
                transform.position = _targetPosition;
                transform.rotation = _targetRotation;
                transform.localScale = _targetScale;
                _poseSettled = true;
            }
            else
            {
                transform.position = nextPos;
                transform.rotation = nextRot;
                transform.localScale = nextScale;
            }
        }

        private void BuildFaceLabels(CardDefinition def, int requiredCrystals)
        {
            var faceZ = -CardThickness * 0.68f;
            var titleStr = Truncate(def.Name, 18);

            // 1. Header: Name (left) + dark circular attribute symbol (top-right)
            _titleText = CreateText(
                "TitleText",
                new Vector3(-0.017f, 0.1290f, faceZ),
                titleStr,
                84,
                0.00112f,
                new Color(0.93f, 0.87f, 0.74f)
            );
            _typeBadgeText = CreateText(
                "TypeBadgeText",
                new Vector3(0.0765f, 0.1290f, faceZ),
                Truncate(def.CardType.ToItalianLabel(), 4),
                62,
                0.00078f,
                new Color(0.94f, 0.89f, 0.77f)
            );

            // 2. Summon Cost bar (LEGO stud row) directly below header
            _costText = CreateText(
                "CostText",
                new Vector3(-0.056f, 0.1060f, faceZ),
                FormatCostLabel(def, requiredCrystals),
                64,
                0.00090f,
                new Color(0.90f, 0.76f, 0.48f)
            );

            // 3. Description sub-strip (Race · Class · Weight) & wrapped description
            var metaStr = def.IsUnit
                ? def.Race + " · " + def.CardClass + " · P:" + def.Weight
                : "CARTA " + def.CardType.ToItalianLabel();
            _metaText = CreateText(
                "MetaText",
                new Vector3(0f, -0.052f, faceZ),
                metaStr,
                64,
                0.00092f,
                new Color(0.91f, 0.85f, 0.72f)
            );

            _descText = CreateText(
                "DescText",
                new Vector3(0f, -0.0873f, faceZ),
                WrapText(def.Description, 30, 3),
                52,
                0.0009f,
                new Color(0.09f, 0.06f, 0.04f)
            );
            _descText.fontStyle = FontStyle.Normal;

            // 4. Bottom hand-etched ATK: / DEF: stats plaque (or type banner)
            if (def.IsUnit)
            {
                _atkText = CreateText(
                    "AtkText",
                    new Vector3(-0.049f, -0.1292f, faceZ),
                    "ATK: " + def.Attack,
                    84,
                    0.00112f,
                    new Color(0.94f, 0.89f, 0.77f)
                );
                _defText = CreateText(
                    "DefText",
                    new Vector3(0.049f, -0.1292f, faceZ),
                    "DEF: " + def.Defense,
                    84,
                    0.00112f,
                    new Color(0.94f, 0.89f, 0.77f)
                );
            }
            else
            {
                var banner =
                    def.CardType == CardType.Spell
                        ? "ATTIVA MAGIA"
                        : (def.CardType == CardType.Trap ? "POSA TRAPPOLA" : "CAMPO CONTINUO");
                _nonUnitBannerText = CreateText(
                    "NonUnitBannerText",
                    new Vector3(0f, -0.1292f, faceZ),
                    banner,
                    82,
                    0.00108f,
                    new Color(0.92f, 0.85f, 0.70f)
                );
            }
        }

        private static string FormatCostLabel(CardDefinition def, int requiredCrystals)
        {
            if (!def.IsUnit)
            {
                return def.CardType == CardType.Spell
                    ? "EFFETTO ISTANTANEO"
                    : (def.CardType == CardType.Trap ? "REAZIONE COPERTA" : "EFFETTO CONTINUO");
            }

            if (def.IsTransformForm)
            {
                return "⟲ FORMA ANELLO";
            }

            var cost =
                requiredCrystals >= 0
                    ? requiredCrystals
                    : DuelRules.SpeedDuel.GetRequiredTributes(def);
            if (def.TributeValue > 1)
            {
                return "STUD " + cost + " · ●VALE " + def.TributeValue;
            }

            return "STUD " + cost + (cost == 4 ? " (2A+2P)" : "");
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
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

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

        private static string WrapText(string text, int maxCharsPerLine, int maxLines)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            var words = text.Split(' ');
            var lines = new System.Collections.Generic.List<string>(maxLines);
            var current = string.Empty;

            for (var i = 0; i < words.Length; i++)
            {
                var w = words[i];
                if (current.Length == 0)
                {
                    current = w;
                }
                else if (current.Length + 1 + w.Length <= maxCharsPerLine)
                {
                    current += " " + w;
                }
                else
                {
                    lines.Add(current);
                    if (lines.Count >= maxLines)
                    {
                        lines[maxLines - 1] = Truncate(lines[maxLines - 1], maxCharsPerLine) + "…";
                        return string.Join("\n", lines.ToArray());
                    }

                    current = w;
                }
            }

            if (current.Length > 0 && lines.Count < maxLines)
            {
                lines.Add(Truncate(current, maxCharsPerLine));
            }

            return string.Join("\n", lines.ToArray());
        }
    }
}
