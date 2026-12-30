using Realities.Core.Duel;
using Realities.Unity.Visuals;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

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
        private Vector3 _dynamicTargetLocalPos;
        private float _popTimer;
        private bool _posSettled = true;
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
            _dynamicTargetLocalPos = _baseLocalPos;
            _posSettled = true;

            var tileW = 0.235f;
            var tileD = 0.265f;

            var baseGo = new GameObject("TileBase");
            baseGo.transform.SetParent(transform, false);
            baseGo.AddComponent<MeshFilter>().sharedMesh =
                ProceduralMeshBuilder.GetChamferedTileMesh(tileW, tileD, 0.024f, 0.022f);
            _baseRenderer = baseGo.AddComponent<MeshRenderer>();
            _baseRenderer.sharedMaterial = BonelliMaterialFactory.GetSharedTileBaseMaterial(
                string.Empty
            );

            var rimGo = new GameObject("TileRim");
            rimGo.transform.SetParent(transform, false);
            rimGo.transform.localPosition = new Vector3(0f, -0.005f, 0f);
            rimGo.AddComponent<MeshFilter>().sharedMesh =
                ProceduralMeshBuilder.GetChamferedTileMesh(
                    tileW + 0.032f,
                    tileD + 0.032f,
                    0.016f,
                    0.028f
                );
            _rimRenderer = rimGo.AddComponent<MeshRenderer>();
            _rimRenderer.sharedMaterial = BonelliMaterialFactory.GetSharedTileRimMaterial(
                string.Empty,
                (int)_highlight
            );

            // Single batched mesh for all 4 tiny corner LEGO studs framing the dark stone socket plate
            var studsGo = new GameObject("TileCornerStuds");
            studsGo.transform.SetParent(transform, false);
            studsGo.transform.localPosition = new Vector3(0f, 0.014f, 0f);
            studsGo.AddComponent<MeshFilter>().sharedMesh =
                ProceduralMeshBuilder.GetCornerStudsQuadMesh(
                    tileW * 0.43f,
                    tileD * 0.43f,
                    0.010f,
                    0.008f,
                    10
                );
            var studsMr = studsGo.AddComponent<MeshRenderer>();
            studsMr.sharedMaterial = BonelliMaterialFactory.GetSharedTileStudMaterial();
            studsMr.shadowCastingMode = ShadowCastingMode.Off;

            var labelGo = new GameObject("TileLabel");
            labelGo.transform.SetParent(transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 0.017f, -tileD * 0.415f);
            labelGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _labelMesh = labelGo.AddComponent<TextMesh>();
            _labelMesh.text = label;
            _labelMesh.fontSize = 80;
            _labelMesh.characterSize = 0.0026f;
            _labelMesh.anchor = TextAnchor.MiddleCenter;
            _labelMesh.alignment = TextAlignment.Center;
            _labelMesh.color = new Color(0.76f, 0.72f, 0.62f, 0.88f);
            var labelMr = labelGo.GetComponent<MeshRenderer>();
            if (labelMr != null)
            {
                labelMr.shadowCastingMode = ShadowCastingMode.Off;
                labelMr.receiveShadows = false;
            }

            var comboGo = new GameObject("ComboBadge");
            comboGo.transform.SetParent(transform, false);
            comboGo.transform.localPosition = new Vector3(0f, 0.095f, tileD * 0.43f);
            comboGo.transform.localRotation = Quaternion.Euler(40f, 0f, 0f);
            _comboMesh = comboGo.AddComponent<TextMesh>();
            _comboMesh.text = string.Empty;
            _comboMesh.fontSize = 84;
            _comboMesh.characterSize = 0.0026f;
            _comboMesh.anchor = TextAnchor.MiddleCenter;
            _comboMesh.alignment = TextAlignment.Center;
            _comboMesh.color = new Color(0.40f, 0.90f, 0.96f);
            var comboMr = comboGo.GetComponent<MeshRenderer>();
            if (comboMr != null)
            {
                comboMr.shadowCastingMode = ShadowCastingMode.Off;
                comboMr.receiveShadows = false;
            }

            var col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.024f, 0f);
            col.size = new Vector3(tileW + 0.032f, 0.09f, tileD + 0.032f);
        }

        public Vector3 GetCardAnchorPosition()
        {
            return transform.position + new Vector3(0f, 0.032f, 0f);
        }

        public void SetDynamicTargetPosition(Vector3 worldPos, bool animate)
        {
            var localTarget =
                transform.parent != null
                    ? transform.parent.InverseTransformPoint(worldPos)
                    : worldPos;
            _dynamicTargetLocalPos = localTarget;
            if (!animate)
            {
                _baseLocalPos = localTarget;
                transform.localPosition = localTarget;
                _posSettled = _popTimer <= 0f;
            }
            else if ((_baseLocalPos - localTarget).sqrMagnitude > 1e-7f)
            {
                _posSettled = false;
            }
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
                ? new Color(0.20f, 0.22f, 0.28f)
                : BonelliMaterialFactory.GetUniverseColor(normalized);

            _baseRenderer.sharedMaterial = BonelliMaterialFactory.GetSharedTileBaseMaterial(
                normalized
            );

            RebuildBiomeProps(normalized, color);
            ApplyHighlightVisual();

            if (animate)
            {
                _popTimer = 0.42f;
                _posSettled = false;
            }
        }

        public void SetComboState(
            bool hasAffinity,
            bool hasResonance,
            int genericBonus,
            int atkBonus,
            int defBonus,
            int weightMod
        )
        {
            if (_comboMesh == null)
            {
                return;
            }

            if (hasResonance)
            {
                var parts = "RISONANZA";
                if (genericBonus != 0)
                {
                    parts += " " + FormatSigned(genericBonus) + " GEN";
                }

                if (weightMod != 0)
                {
                    parts += " " + FormatSigned(weightMod) + "P";
                }

                _comboMesh.text = parts;
                _comboMesh.color = new Color(1.0f, 0.86f, 0.24f);
            }
            else if (
                hasAffinity
                && (genericBonus != 0 || atkBonus != 0 || defBonus != 0 || weightMod != 0)
            )
            {
                var text = string.Empty;
                if (genericBonus != 0)
                {
                    text += FormatSigned(genericBonus) + " GEN";
                }

                if (atkBonus != 0)
                {
                    text += (text.Length > 0 ? " " : "") + FormatSigned(atkBonus) + " ATK";
                }

                if (defBonus != 0)
                {
                    text += (text.Length > 0 ? " " : "") + FormatSigned(defBonus) + " DEF";
                }

                if (weightMod != 0)
                {
                    text += (text.Length > 0 ? " " : "") + FormatSigned(weightMod) + "P";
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
            if (_popTimer <= 0f && _posSettled)
            {
                return;
            }

            var distSq = (_baseLocalPos - _dynamicTargetLocalPos).sqrMagnitude;
            if (distSq > 1e-7f)
            {
                _baseLocalPos = Vector3.Lerp(
                    _baseLocalPos,
                    _dynamicTargetLocalPos,
                    Mathf.Clamp01(Time.deltaTime * 9f)
                );
            }
            else
            {
                _baseLocalPos = _dynamicTargetLocalPos;
            }

            if (_popTimer > 0f)
            {
                _popTimer -= Time.deltaTime;
                var progress = 1f - Mathf.Clamp01(_popTimer / 0.42f);
                var elastic = Mathf.Sin(progress * Mathf.PI) * (1f - progress * 0.35f);
                transform.localPosition = _baseLocalPos + new Vector3(0f, elastic * 0.056f, 0f);
                var scalePop = 1f + elastic * 0.07f;
                transform.localScale = new Vector3(scalePop, 1f, scalePop);
            }
            else
            {
                transform.localPosition = _baseLocalPos;
                transform.localScale = Vector3.one;
                if ((_baseLocalPos - _dynamicTargetLocalPos).sqrMagnitude <= 1e-7f)
                {
                    _baseLocalPos = _dynamicTargetLocalPos;
                    transform.localPosition = _dynamicTargetLocalPos;
                    _posSettled = true;
                }
            }
        }

        private void ApplyHighlightVisual()
        {
            if (_rimRenderer == null)
            {
                return;
            }

            _rimRenderer.sharedMaterial = BonelliMaterialFactory.GetSharedTileRimMaterial(
                _currentUniverseId,
                (int)_highlight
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
            _propRoot.transform.localScale = Vector3.one * 0.84f;

            var brickMesh = ProceduralMeshBuilder.GetLegoBrickMesh(2, 1, 2.5f, 0.022f);
            var studMesh = ProceduralMeshBuilder.GetLegoStudMesh(0.012f, 0.008f, 10);
            var crystalMesh = ProceduralMeshBuilder.GetCrystalMesh(0.018f, 0.068f);
            var darkBrickMat = BonelliMaterialFactory.GetSharedBiomeDarkBrickMaterial();

            if (universeId == "vanguard_prime")
            {
                var glowMat = BonelliMaterialFactory.GetSharedTranslucentStudMaterial(color, 1.9f);
                CreateMeshProp(
                    brickMesh,
                    _propRoot.transform,
                    new Vector3(-0.128f, 0.032f, 0.142f),
                    Quaternion.identity,
                    darkBrickMat
                );
                CreateMeshProp(
                    brickMesh,
                    _propRoot.transform,
                    new Vector3(0.128f, 0.032f, 0.142f),
                    Quaternion.identity,
                    darkBrickMat
                );
                CreateMeshProp(
                    studMesh,
                    _propRoot.transform,
                    new Vector3(-0.128f, 0.056f, 0.142f),
                    Quaternion.identity,
                    glowMat
                );
                CreateMeshProp(
                    studMesh,
                    _propRoot.transform,
                    new Vector3(0.128f, 0.056f, 0.142f),
                    Quaternion.identity,
                    glowMat
                );
                CreateMeshProp(
                    ProceduralMeshBuilder.GetChamferedTileMesh(0.22f, 0.014f, 0.006f, 0.004f),
                    _propRoot.transform,
                    new Vector3(0f, 0.016f, 0.148f),
                    Quaternion.identity,
                    glowMat
                );
                CreateBiomeParticles(_propRoot.transform, color, 5f);
            }
            else if (universeId == "noir_citadel")
            {
                var violetGlow = BonelliMaterialFactory.GetSharedTranslucentStudMaterial(
                    new Color(0.62f, 0.36f, 0.96f),
                    2.0f
                );
                CreateMeshProp(
                    ProceduralMeshBuilder.GetLegoBrickMesh(2, 2, 4.0f, 0.020f),
                    _propRoot.transform,
                    new Vector3(-0.124f, 0.044f, 0.138f),
                    Quaternion.identity,
                    darkBrickMat
                );
                CreateMeshProp(
                    studMesh,
                    _propRoot.transform,
                    new Vector3(-0.124f, 0.088f, 0.138f),
                    Quaternion.identity,
                    violetGlow
                );
                CreateMeshProp(
                    brickMesh,
                    _propRoot.transform,
                    new Vector3(0.122f, 0.032f, 0.142f),
                    Quaternion.Euler(0f, 90f, 0f),
                    darkBrickMat
                );
                CreateBiomeParticles(_propRoot.transform, new Color(0.58f, 0.38f, 0.92f), 4f);
            }
            else if (universeId == "toon_rift")
            {
                var amberGlow = BonelliMaterialFactory.GetSharedTranslucentStudMaterial(
                    new Color(0.96f, 0.64f, 0.22f),
                    2.0f
                );
                CreateMeshProp(
                    crystalMesh,
                    _propRoot.transform,
                    new Vector3(-0.124f, 0.052f, 0.140f),
                    Quaternion.Euler(14f, 22f, -12f),
                    amberGlow
                );
                CreateMeshProp(
                    brickMesh,
                    _propRoot.transform,
                    new Vector3(0.122f, 0.030f, 0.138f),
                    Quaternion.Euler(0f, -20f, 0f),
                    darkBrickMat
                );
                CreateMeshProp(
                    studMesh,
                    _propRoot.transform,
                    new Vector3(0.122f, 0.056f, 0.138f),
                    Quaternion.identity,
                    amberGlow
                );
                CreateBiomeParticles(_propRoot.transform, new Color(0.96f, 0.68f, 0.24f), 5f);
            }
            else if (universeId == "abyssal_forge")
            {
                var crimsonGlow = BonelliMaterialFactory.GetSharedTranslucentStudMaterial(
                    new Color(0.84f, 0.22f, 0.20f),
                    2.1f
                );
                CreateMeshProp(
                    ProceduralMeshBuilder.GetCrystalMesh(0.024f, 0.118f),
                    _propRoot.transform,
                    new Vector3(-0.128f, 0.054f, 0.136f),
                    Quaternion.Euler(-12f, 20f, 12f),
                    darkBrickMat
                );
                CreateMeshProp(
                    ProceduralMeshBuilder.GetCrystalMesh(0.022f, 0.098f),
                    _propRoot.transform,
                    new Vector3(0.128f, 0.048f, 0.136f),
                    Quaternion.Euler(-8f, -25f, -14f),
                    darkBrickMat
                );
                CreateMeshProp(
                    ProceduralMeshBuilder.GetBeveledBoxMesh(0.20f, 0.008f, 0.020f, 0.004f),
                    _propRoot.transform,
                    new Vector3(0f, 0.017f, 0.146f),
                    Quaternion.identity,
                    crimsonGlow
                );
                CreateBiomeParticles(_propRoot.transform, new Color(0.92f, 0.30f, 0.20f), 5f);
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
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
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
            main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.016f);
            main.startColor = new Color(color.r, color.g, color.b, 0.72f);
            main.maxParticles = 12;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = rate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.20f, 0.02f, 0.22f);

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.y = new ParticleSystem.MinMaxCurve(0.03f, 0.09f);

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = BonelliMaterialFactory.GetSharedEmissiveMaterial(color, 1.6f);
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;
        }

        private static string FormatSigned(int value)
        {
            return value >= 0 ? "+" + value : value.ToString();
        }
    }
}
