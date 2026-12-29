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
        FieldSelected = 4,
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

            var tileW = 0.285f;
            var tileD = 0.345f;

            var baseGo = new GameObject("TileBase");
            baseGo.transform.SetParent(transform, false);
            baseGo.AddComponent<MeshFilter>().sharedMesh =
                ProceduralMeshBuilder.GetChamferedTileMesh(tileW, tileD, 0.028f, 0.036f);
            _baseRenderer = baseGo.AddComponent<MeshRenderer>();
            _baseRenderer.material = BonelliMaterialFactory.CreateTexturedInkedMaterial(
                BonelliMaterialFactory.GetFeltTexture(),
                new Color(0.54f, 0.50f, 0.46f),
                new Vector2(1.2f, 1.2f),
                0.003f,
                0.18f
            );

            var rimGo = new GameObject("TileRim");
            rimGo.transform.SetParent(transform, false);
            rimGo.transform.localPosition = new Vector3(0f, -0.006f, 0f);
            rimGo.AddComponent<MeshFilter>().sharedMesh =
                ProceduralMeshBuilder.GetChamferedTileMesh(
                    tileW + 0.036f,
                    tileD + 0.036f,
                    0.018f,
                    0.044f
                );
            _rimRenderer = rimGo.AddComponent<MeshRenderer>();
            _rimRenderer.material = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.16f, 0.14f, 0.12f),
                0.003f,
                0.12f
            );

            var labelGo = new GameObject("TileLabel");
            labelGo.transform.SetParent(transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 0.019f, -tileD * 0.415f);
            labelGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _labelMesh = labelGo.AddComponent<TextMesh>();
            _labelMesh.text = label;
            _labelMesh.fontSize = 40;
            _labelMesh.characterSize = 0.0064f;
            _labelMesh.anchor = TextAnchor.MiddleCenter;
            _labelMesh.alignment = TextAlignment.Center;
            _labelMesh.color = new Color(0.96f, 0.92f, 0.82f, 0.92f);

            var comboGo = new GameObject("ComboBadge");
            comboGo.transform.SetParent(transform, false);
            comboGo.transform.localPosition = new Vector3(0f, 0.095f, tileD * 0.42f);
            comboGo.transform.localRotation = Quaternion.Euler(40f, 0f, 0f);
            _comboMesh = comboGo.AddComponent<TextMesh>();
            _comboMesh.text = string.Empty;
            _comboMesh.fontSize = 42;
            _comboMesh.characterSize = 0.0062f;
            _comboMesh.anchor = TextAnchor.MiddleCenter;
            _comboMesh.alignment = TextAlignment.Center;
            _comboMesh.color = new Color(1.0f, 0.88f, 0.30f);

            var col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.024f, 0f);
            col.size = new Vector3(tileW + 0.036f, 0.09f, tileD + 0.036f);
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
                ? new Color(0.26f, 0.23f, 0.21f)
                : BonelliMaterialFactory.GetUniverseColor(normalized);

            var baseColor = string.IsNullOrEmpty(normalized)
                ? color
                : Color.Lerp(color, new Color(0.18f, 0.18f, 0.22f), 0.28f);
            _baseRenderer.material = BonelliMaterialFactory.CreateTexturedInkedMaterial(
                BonelliMaterialFactory.GetPlasterTexture(),
                baseColor,
                new Vector2(1.4f, 1.4f),
                0.003f,
                0.18f,
                string.IsNullOrEmpty(normalized) ? (Color?)null : color * 0.10f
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
                _comboMesh.color = new Color(1.0f, 0.86f, 0.24f);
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
                    rimColor = new Color(1.0f, 0.26f, 0.20f);
                    emission = 1.2f;
                    break;
                case TileHighlightState.FieldSelected:
                    rimColor = new Color(0.28f, 0.90f, 1.0f);
                    emission = 0.85f;
                    break;
                case TileHighlightState.ValidTarget:
                    rimColor = new Color(0.32f, 0.96f, 0.58f);
                    emission = 0.75f;
                    break;
                case TileHighlightState.Hover:
                    rimColor = new Color(1.0f, 0.86f, 0.32f);
                    emission = 0.6f;
                    break;
                default:
                    rimColor = string.IsNullOrEmpty(_currentUniverseId)
                        ? new Color(0.16f, 0.14f, 0.12f)
                        : BonelliMaterialFactory.GetUniverseColor(_currentUniverseId);
                    emission = string.IsNullOrEmpty(_currentUniverseId) ? 0f : 0.16f;
                    break;
            }

            _rimRenderer.material = BonelliMaterialFactory.CreateInkedMaterial(
                rimColor,
                0.003f,
                0.08f,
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

            var crystalMesh = ProceduralMeshBuilder.GetCrystalMesh(0.018f, 0.068f);

            if (universeId == "vanguard_prime")
            {
                // Sleek beveled tech pylons + floating cyan energy crystals.
                var pylonMat = BonelliMaterialFactory.CreateInkedMaterial(
                    new Color(0.84f, 0.90f, 0.98f),
                    0.003f,
                    0.10f
                );
                var glowMat = BonelliMaterialFactory.CreateEmissiveMaterial(color, 1.9f);
                CreateMeshProp(
                    ProceduralMeshBuilder.GetChamferedTileMesh(0.028f, 0.028f, 0.072f, 0.007f),
                    _propRoot.transform,
                    new Vector3(-0.132f, 0.044f, 0.145f),
                    Quaternion.identity,
                    pylonMat
                );
                CreateMeshProp(
                    ProceduralMeshBuilder.GetChamferedTileMesh(0.028f, 0.028f, 0.072f, 0.007f),
                    _propRoot.transform,
                    new Vector3(0.132f, 0.044f, 0.145f),
                    Quaternion.identity,
                    pylonMat
                );
                CreateMeshProp(
                    crystalMesh,
                    _propRoot.transform,
                    new Vector3(-0.132f, 0.105f, 0.145f),
                    Quaternion.identity,
                    glowMat
                );
                CreateMeshProp(
                    crystalMesh,
                    _propRoot.transform,
                    new Vector3(0.132f, 0.105f, 0.145f),
                    Quaternion.identity,
                    glowMat
                );
                CreateBiomeParticles(_propRoot.transform, color, 5f);
            }
            else if (universeId == "noir_citadel")
            {
                // Gothic wrought-iron lamp post + chamfered parapet stone.
                var slateMat = BonelliMaterialFactory.CreateInkedMaterial(
                    new Color(0.18f, 0.20f, 0.26f),
                    0.003f,
                    0.26f
                );
                var lampGlow = BonelliMaterialFactory.CreateEmissiveMaterial(
                    new Color(1.0f, 0.85f, 0.45f),
                    2.0f
                );
                var post = CreateMeshProp(
                    ProceduralMeshBuilder.GetCandlestickMesh(),
                    _propRoot.transform,
                    new Vector3(-0.128f, 0.014f, 0.138f),
                    Quaternion.identity,
                    slateMat
                );
                post.transform.localScale = new Vector3(0.45f, 0.52f, 0.45f);
                CreateMeshProp(
                    ProceduralMeshBuilder.GetCrystalMesh(0.018f, 0.036f),
                    _propRoot.transform,
                    new Vector3(-0.128f, 0.128f, 0.138f),
                    Quaternion.identity,
                    lampGlow
                );
                CreateMeshProp(
                    ProceduralMeshBuilder.GetBeveledBoxMesh(0.056f, 0.068f, 0.042f, 0.012f),
                    _propRoot.transform,
                    new Vector3(0.122f, 0.042f, 0.142f),
                    Quaternion.identity,
                    slateMat
                );
                CreateBiomeParticles(_propRoot.transform, new Color(0.75f, 0.82f, 0.96f), 4f);
            }
            else if (universeId == "toon_rift")
            {
                // Whimsical emerald prism crystals & golden floating star shards.
                var goldMat = BonelliMaterialFactory.CreateInkedMaterial(color, 0.003f, 0.08f);
                var emeraldGlow = BonelliMaterialFactory.CreateEmissiveMaterial(
                    new Color(0.28f, 0.92f, 0.56f),
                    1.7f
                );
                CreateMeshProp(
                    crystalMesh,
                    _propRoot.transform,
                    new Vector3(-0.124f, 0.052f, 0.140f),
                    Quaternion.Euler(14f, 22f, -12f),
                    emeraldGlow
                );
                CreateMeshProp(
                    ProceduralMeshBuilder.GetCrystalMesh(0.022f, 0.044f),
                    _propRoot.transform,
                    new Vector3(0.126f, 0.048f, 0.138f),
                    Quaternion.Euler(-12f, -20f, 16f),
                    goldMat
                );
                CreateBiomeParticles(_propRoot.transform, new Color(0.98f, 0.82f, 0.24f), 6f);
            }
            else if (universeId == "abyssal_forge")
            {
                // Jagged obsidian crystal spires + glowing molten seam.
                var obsidianMat = BonelliMaterialFactory.CreateInkedMaterial(
                    new Color(0.14f, 0.10f, 0.12f),
                    0.003f,
                    0.28f
                );
                var lavaMat = BonelliMaterialFactory.CreateEmissiveMaterial(
                    new Color(1.0f, 0.34f, 0.10f),
                    2.1f
                );
                CreateMeshProp(
                    ProceduralMeshBuilder.GetCrystalMesh(0.024f, 0.115f),
                    _propRoot.transform,
                    new Vector3(-0.130f, 0.054f, 0.136f),
                    Quaternion.Euler(-12f, 20f, 12f),
                    obsidianMat
                );
                CreateMeshProp(
                    ProceduralMeshBuilder.GetCrystalMesh(0.022f, 0.095f),
                    _propRoot.transform,
                    new Vector3(0.130f, 0.048f, 0.136f),
                    Quaternion.Euler(-8f, -25f, -14f),
                    obsidianMat
                );
                CreateMeshProp(
                    ProceduralMeshBuilder.GetBeveledBoxMesh(0.19f, 0.008f, 0.020f, 0.005f),
                    _propRoot.transform,
                    new Vector3(0f, 0.017f, 0.146f),
                    Quaternion.identity,
                    lavaMat
                );
                CreateBiomeParticles(_propRoot.transform, new Color(1.0f, 0.42f, 0.14f), 7f);
            }
        }

        private static GameObject CreateMeshProp(
            Mesh mesh,
            Transform parent,
            Vector3 localPos,
            Quaternion localRot,
            Material material
        )
        {
            var go = new GameObject("BiomeProp");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().material = material;
            return go;
        }

        private static void CreateBiomeParticles(Transform parent, Color color, float rate)
        {
            var go = new GameObject("BiomeParticles");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.03f, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.018f);
            main.startColor = new Color(color.r, color.g, color.b, 0.72f);
            main.maxParticles = 14;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = rate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.24f, 0.02f, 0.28f);

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.y = new ParticleSystem.MinMaxCurve(0.03f, 0.09f);

            go.GetComponent<ParticleSystemRenderer>().material =
                BonelliMaterialFactory.CreateEmissiveMaterial(color, 1.6f);
        }

        private static string FormatSigned(int value)
        {
            return value >= 0 ? "+" + value : value.ToString();
        }
    }
}
