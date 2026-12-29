using Realities.Core.Duel;
using Realities.Unity.Visuals;
using UnityEngine;

namespace Realities.Unity.Duel
{
    public enum TileHighlightState
    {
        None = 0,
        Hover = 1,
        ValidTarget = 2,
        TributeSelected = 3,
    }

    public sealed class BoardTile3DView : MonoBehaviour
    {
        private Renderer _baseRenderer;
        private Renderer _rimRenderer;
        private GameObject _propRoot;
        private TextMesh _labelMesh;
        private TextMesh _comboMesh;
        private string _currentUniverseId = string.Empty;
        private Vector3 _baseLocalPos;
        private float _popTimer;
        private TileHighlightState _highlight = TileHighlightState.None;

        public PlayerId Owner { get; private set; }
        public FieldSlot Slot { get; private set; }
        public string CurrentUniverseId
        {
            get { return _currentUniverseId; }
        }

        public void Initialize(PlayerId owner, FieldSlot slot, string label)
        {
            Owner = owner;
            Slot = slot;
            _baseLocalPos = transform.localPosition;

            var tileW = 0.28f;
            var tileD = 0.34f;

            var baseGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseGo.name = "TileBase";
            baseGo.transform.SetParent(transform, false);
            baseGo.transform.localScale = new Vector3(tileW, 0.028f, tileD);
            _baseRenderer = baseGo.GetComponent<Renderer>();
            _baseRenderer.material = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.24f, 0.22f, 0.20f),
                0.005f,
                0.28f
            );
            Object.Destroy(baseGo.GetComponent<Collider>());

            var rimGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rimGo.name = "TileRim";
            rimGo.transform.SetParent(transform, false);
            rimGo.transform.localPosition = new Vector3(0f, -0.006f, 0f);
            rimGo.transform.localScale = new Vector3(tileW + 0.032f, 0.018f, tileD + 0.032f);
            _rimRenderer = rimGo.GetComponent<Renderer>();
            _rimRenderer.material = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.14f, 0.13f, 0.12f),
                0.004f,
                0.15f
            );
            Object.Destroy(rimGo.GetComponent<Collider>());

            var labelGo = new GameObject("TileLabel");
            labelGo.transform.SetParent(transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 0.02f, -tileD * 0.42f);
            labelGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _labelMesh = labelGo.AddComponent<TextMesh>();
            _labelMesh.text = label;
            _labelMesh.fontSize = 36;
            _labelMesh.characterSize = 0.007f;
            _labelMesh.anchor = TextAnchor.MiddleCenter;
            _labelMesh.alignment = TextAlignment.Center;
            _labelMesh.color = new Color(0.95f, 0.92f, 0.84f, 0.90f);

            var comboGo = new GameObject("ComboBadge");
            comboGo.transform.SetParent(transform, false);
            comboGo.transform.localPosition = new Vector3(0f, 0.09f, tileD * 0.40f);
            comboGo.transform.localRotation = Quaternion.Euler(40f, 0f, 0f);
            _comboMesh = comboGo.AddComponent<TextMesh>();
            _comboMesh.text = string.Empty;
            _comboMesh.fontSize = 38;
            _comboMesh.characterSize = 0.0065f;
            _comboMesh.anchor = TextAnchor.MiddleCenter;
            _comboMesh.alignment = TextAlignment.Center;
            _comboMesh.color = new Color(1.0f, 0.88f, 0.30f);

            var col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.02f, 0f);
            col.size = new Vector3(tileW + 0.03f, 0.08f, tileD + 0.03f);
        }

        public Vector3 GetCardAnchorPosition()
        {
            return transform.position + new Vector3(0f, 0.034f, 0f);
        }

        public void SetTerrain(string universeId, bool animate)
        {
            var normalized = universeId ?? string.Empty;
            if (_currentUniverseId == normalized && _propRoot != null)
            {
                return;
            }

            _currentUniverseId = normalized;
            var color = string.IsNullOrEmpty(normalized)
                ? new Color(0.24f, 0.22f, 0.20f)
                : BonelliMaterialFactory.GetUniverseColor(normalized);

            var baseColor = string.IsNullOrEmpty(normalized)
                ? color
                : Color.Lerp(color, new Color(0.16f, 0.16f, 0.18f), 0.32f);
            _baseRenderer.material = BonelliMaterialFactory.CreateInkedMaterial(
                baseColor,
                0.005f,
                0.28f,
                string.IsNullOrEmpty(normalized) ? (Color?)null : color * 0.12f
            );

            RebuildBiomeProps(normalized, color);
            ApplyHighlightVisual();

            if (animate)
            {
                _popTimer = 0.38f;
            }
        }

        public void SetComboState(bool hasAffinity, bool hasResonance, int atkBonus, int defBonus)
        {
            if (_comboMesh == null)
            {
                return;
            }

            if (hasResonance)
            {
                _comboMesh.text = "RISONANZA " + FormatSigned(atkBonus) + " ATK";
                _comboMesh.color = new Color(1.0f, 0.86f, 0.22f);
            }
            else if (hasAffinity && (atkBonus != 0 || defBonus != 0))
            {
                var text = string.Empty;
                if (atkBonus != 0)
                {
                    text += FormatSigned(atkBonus) + " ATK";
                }

                if (defBonus != 0)
                {
                    if (text.Length > 0)
                    {
                        text += " ";
                    }

                    text += FormatSigned(defBonus) + " DEF";
                }

                _comboMesh.text = text;
                _comboMesh.color = new Color(0.45f, 1.0f, 0.56f);
            }
            else
            {
                _comboMesh.text = string.Empty;
            }

            ApplyHighlightVisual();
        }

        public void SetHighlight(TileHighlightState state)
        {
            if (_highlight == state)
            {
                return;
            }

            _highlight = state;
            ApplyHighlightVisual();
        }

        private void Update()
        {
            if (_popTimer > 0f)
            {
                _popTimer -= Time.deltaTime;
                var progress = 1f - Mathf.Clamp01(_popTimer / 0.38f);
                var lift = Mathf.Sin(progress * Mathf.PI) * 0.048f;
                transform.localPosition = _baseLocalPos + new Vector3(0f, lift, 0f);
            }
            else
            {
                transform.localPosition = _baseLocalPos;
            }
        }

        private void ApplyHighlightVisual()
        {
            if (_rimRenderer == null)
            {
                return;
            }

            Color rimColor;
            float emission = 0f;

            switch (_highlight)
            {
                case TileHighlightState.TributeSelected:
                    rimColor = new Color(1.0f, 0.24f, 0.18f);
                    emission = 1.1f;
                    break;
                case TileHighlightState.ValidTarget:
                    rimColor = new Color(0.32f, 0.94f, 0.56f);
                    emission = 0.7f;
                    break;
                case TileHighlightState.Hover:
                    rimColor = new Color(1.0f, 0.86f, 0.32f);
                    emission = 0.6f;
                    break;
                default:
                    rimColor = string.IsNullOrEmpty(_currentUniverseId)
                        ? new Color(0.14f, 0.13f, 0.12f)
                        : BonelliMaterialFactory.GetUniverseColor(_currentUniverseId);
                    emission = string.IsNullOrEmpty(_currentUniverseId) ? 0f : 0.18f;
                    break;
            }

            _rimRenderer.material = BonelliMaterialFactory.CreateInkedMaterial(
                rimColor,
                0.004f,
                0.1f,
                emission > 0f ? rimColor * emission : (Color?)null
            );
        }

        private void RebuildBiomeProps(string universeId, Color color)
        {
            if (_propRoot != null)
            {
                Object.Destroy(_propRoot);
                _propRoot = null;
            }

            if (string.IsNullOrEmpty(universeId))
            {
                return;
            }

            _propRoot = new GameObject("BiomeDiorama_" + universeId);
            _propRoot.transform.SetParent(transform, false);

            if (universeId == "vanguard_prime")
            {
                // Glowing sci-fi corner pylons + mini energy ring.
                var pylonMat = BonelliMaterialFactory.CreateInkedMaterial(
                    new Color(0.84f, 0.90f, 0.98f),
                    0.004f,
                    0.12f
                );
                var glowMat = BonelliMaterialFactory.CreateEmissiveMaterial(color, 1.8f);
                CreateProp(
                    PrimitiveType.Cube,
                    _propRoot.transform,
                    new Vector3(-0.13f, 0.045f, 0.14f),
                    new Vector3(0.025f, 0.08f, 0.025f),
                    pylonMat
                );
                CreateProp(
                    PrimitiveType.Cube,
                    _propRoot.transform,
                    new Vector3(0.13f, 0.045f, 0.14f),
                    new Vector3(0.025f, 0.08f, 0.025f),
                    pylonMat
                );
                CreateProp(
                    PrimitiveType.Sphere,
                    _propRoot.transform,
                    new Vector3(-0.13f, 0.095f, 0.14f),
                    new Vector3(0.026f, 0.026f, 0.026f),
                    glowMat
                );
                CreateProp(
                    PrimitiveType.Sphere,
                    _propRoot.transform,
                    new Vector3(0.13f, 0.095f, 0.14f),
                    new Vector3(0.026f, 0.026f, 0.026f),
                    glowMat
                );
            }
            else if (universeId == "noir_citadel")
            {
                // Miniature gothic lamppost + rooftop parapet blocks.
                var slateMat = BonelliMaterialFactory.CreateInkedMaterial(
                    new Color(0.18f, 0.20f, 0.26f),
                    0.004f,
                    0.35f
                );
                var lampGlow = BonelliMaterialFactory.CreateEmissiveMaterial(
                    new Color(1.0f, 0.85f, 0.45f),
                    1.9f
                );
                CreateProp(
                    PrimitiveType.Cube,
                    _propRoot.transform,
                    new Vector3(-0.125f, 0.055f, 0.135f),
                    new Vector3(0.015f, 0.11f, 0.015f),
                    slateMat
                );
                CreateProp(
                    PrimitiveType.Sphere,
                    _propRoot.transform,
                    new Vector3(-0.125f, 0.115f, 0.135f),
                    new Vector3(0.028f, 0.028f, 0.028f),
                    lampGlow
                );
                CreateProp(
                    PrimitiveType.Cube,
                    _propRoot.transform,
                    new Vector3(0.12f, 0.04f, 0.14f),
                    new Vector3(0.055f, 0.07f, 0.04f),
                    slateMat
                );
            }
            else if (universeId == "toon_rift")
            {
                // Quirky tilted comic cubes & ink splatter disc.
                var yellowMat = BonelliMaterialFactory.CreateInkedMaterial(color, 0.004f, 0.1f);
                var pinkMat = BonelliMaterialFactory.CreateInkedMaterial(
                    new Color(0.95f, 0.36f, 0.62f),
                    0.004f,
                    0.1f
                );
                var block = CreateProp(
                    PrimitiveType.Cube,
                    _propRoot.transform,
                    new Vector3(-0.12f, 0.04f, 0.14f),
                    new Vector3(0.045f, 0.05f, 0.045f),
                    yellowMat
                );
                block.transform.localRotation = Quaternion.Euler(14f, 28f, -12f);
                CreateProp(
                    PrimitiveType.Sphere,
                    _propRoot.transform,
                    new Vector3(0.125f, 0.042f, 0.135f),
                    new Vector3(0.042f, 0.042f, 0.042f),
                    pinkMat
                );
                CreateProp(
                    PrimitiveType.Cylinder,
                    _propRoot.transform,
                    new Vector3(0.11f, 0.016f, -0.11f),
                    new Vector3(0.07f, 0.004f, 0.07f),
                    BonelliMaterialFactory.CreateInkedMaterial(
                        BonelliMaterialFactory.InkBlack,
                        0f,
                        0f
                    )
                );
            }
            else if (universeId == "abyssal_forge")
            {
                // Obsidian volcanic spires + glowing lava seam bars.
                var obsidianMat = BonelliMaterialFactory.CreateInkedMaterial(
                    new Color(0.14f, 0.11f, 0.13f),
                    0.004f,
                    0.38f
                );
                var lavaMat = BonelliMaterialFactory.CreateEmissiveMaterial(
                    new Color(1.0f, 0.34f, 0.10f),
                    2.0f
                );
                var leftSpire = CreateProp(
                    PrimitiveType.Cube,
                    _propRoot.transform,
                    new Vector3(-0.13f, 0.05f, 0.135f),
                    new Vector3(0.032f, 0.10f, 0.032f),
                    obsidianMat
                );
                leftSpire.transform.localRotation = Quaternion.Euler(-12f, 20f, 10f);
                var rightSpire = CreateProp(
                    PrimitiveType.Cube,
                    _propRoot.transform,
                    new Vector3(0.13f, 0.045f, 0.135f),
                    new Vector3(0.030f, 0.085f, 0.030f),
                    obsidianMat
                );
                rightSpire.transform.localRotation = Quaternion.Euler(-8f, -25f, -14f);
                CreateProp(
                    PrimitiveType.Cube,
                    _propRoot.transform,
                    new Vector3(0f, 0.016f, 0.145f),
                    new Vector3(0.19f, 0.006f, 0.018f),
                    lavaMat
                );
            }
        }

        private static GameObject CreateProp(
            PrimitiveType type,
            Transform parent,
            Vector3 localPos,
            Vector3 localScale,
            Material material
        )
        {
            var go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().material = material;
            Object.Destroy(go.GetComponent<Collider>());
            return go;
        }

        private static string FormatSigned(int value)
        {
            return value >= 0 ? "+" + value : value.ToString();
        }
    }
}
