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
        private TextMesh _typeBadgeText;
        private TextMesh _costText;
        private TextMesh _metaText;
        private TextMesh _descText;
        private TextMesh _atkText;
        private TextMesh _atkShadow;
        private TextMesh _defText;
        private TextMesh _defShadow;
        private TextMesh _nonUnitBannerText;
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

            BuildFaceLabels(def, requiredCrystals);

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

            var title = Truncate(def.Name, 17);
            if (_titleText != null)
            {
                _titleText.text = title;
            }

            if (_titleShadow != null)
            {
                _titleShadow.text = title;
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
            int baseDefense,
            int currentWeight,
            int baseWeight
        )
        {
            var def = Card != null ? Card.Definition : null;
            if (def != null && def.IsUnit && _metaText != null)
            {
                _metaText.text = def.Race + " · " + def.CardClass + " · P:" + currentWeight;
                if (currentWeight < baseWeight)
                {
                    _metaText.color = new Color(0.45f, 0.96f, 1.0f);
                }
                else if (currentWeight > baseWeight)
                {
                    _metaText.color = new Color(1.0f, 0.62f, 0.44f);
                }
                else
                {
                    _metaText.color = new Color(0.98f, 0.94f, 0.84f);
                }
            }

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

        private void BuildFaceLabels(CardDefinition def, int requiredCrystals)
        {
            var faceZ = -CardThickness * 0.68f;
            var titleStr = Truncate(def.Name, 17);

            // 1. Header: Name (left) + CardType (top-right)
            _titleShadow = CreateText(
                "TitleShadow",
                new Vector3(-0.029f + 0.0011f, 0.1303f - 0.0011f, faceZ + 0.0004f),
                titleStr,
                84,
                0.00115f,
                new Color(0.04f, 0.04f, 0.06f, 0.92f)
            );
            _titleText = CreateText(
                "TitleText",
                new Vector3(-0.029f, 0.1303f, faceZ),
                titleStr,
                84,
                0.00115f,
                new Color(0.99f, 0.97f, 0.92f)
            );
            _typeBadgeText = CreateText(
                "TypeBadgeText",
                new Vector3(0.0718f, 0.1303f, faceZ),
                def.CardType.ToItalianLabel(),
                72,
                0.00095f,
                new Color(1.0f, 0.96f, 0.84f)
            );

            // 2. Summon Cost bar directly below header
            _costText = CreateText(
                "CostText",
                new Vector3(-0.056f, 0.1063f, faceZ),
                FormatCostLabel(def, requiredCrystals),
                68,
                0.00096f,
                new Color(1.0f, 0.88f, 0.56f)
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
                new Color(0.98f, 0.94f, 0.84f)
            );

            _descText = CreateText(
                "DescText",
                new Vector3(0f, -0.0873f, faceZ),
                WrapText(def.Description, 30, 3),
                52,
                0.0009f,
                new Color(0.10f, 0.10f, 0.14f)
            );
            _descText.fontStyle = FontStyle.Normal;

            // 4. Bottom ATK / DEF shields (or type banner)
            if (def.IsUnit)
            {
                _atkShadow = CreateText(
                    "AtkShadow",
                    new Vector3(-0.0511f + 0.0011f, -0.1303f - 0.0011f, faceZ + 0.0004f),
                    "ATK " + def.Attack,
                    88,
                    0.00118f,
                    new Color(0.05f, 0.04f, 0.05f, 0.95f)
                );
                _atkText = CreateText(
                    "AtkText",
                    new Vector3(-0.0511f, -0.1303f, faceZ),
                    "ATK " + def.Attack,
                    88,
                    0.00118f,
                    Color.white
                );
                _defShadow = CreateText(
                    "DefShadow",
                    new Vector3(0.0511f + 0.0011f, -0.1303f - 0.0011f, faceZ + 0.0004f),
                    "DEF " + def.Defense,
                    88,
                    0.00118f,
                    new Color(0.05f, 0.04f, 0.05f, 0.95f)
                );
                _defText = CreateText(
                    "DefText",
                    new Vector3(0.0511f, -0.1303f, faceZ),
                    "DEF " + def.Defense,
                    88,
                    0.00118f,
                    Color.white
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
                    new Vector3(0f, -0.1303f, faceZ),
                    banner,
                    84,
                    0.00112f,
                    new Color(0.99f, 0.95f, 0.84f)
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
                return "COSTO " + cost + " · ★VALE " + def.TributeValue;
            }

            return "COSTO " + cost + (cost == 4 ? " (2A+2P)" : "");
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
