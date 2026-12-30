using Realities.Unity.Visuals;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
#if REALITIES_HAS_URP
using UnityEngine.Rendering.Universal;
#endif

namespace Realities.Unity.World
{
    public sealed class TableBellInteractable : MonoBehaviour { }

    public sealed class OpponentIdleMotion : MonoBehaviour
    {
        private Vector3 _baseLocalPos;
        private Quaternion _baseLocalRot;

        private void Awake()
        {
            _baseLocalPos = transform.localPosition;
            _baseLocalRot = transform.localRotation;
        }

        private void Update()
        {
            var t = Time.time;
            transform.localPosition =
                _baseLocalPos + new Vector3(0f, Mathf.Sin(t * 1.15f) * 0.014f, 0f);
            transform.localRotation =
                _baseLocalRot
                * Quaternion.Euler(Mathf.Sin(t * 0.72f) * 2.2f, Mathf.Sin(t * 0.44f) * 4.2f, 0f);
        }
    }

    public sealed class CrystalSpinMotion : MonoBehaviour
    {
        private Vector3 _baseLocalPos;
        private float _speed = 22f;
        private float _phase;

        private void Awake()
        {
            _baseLocalPos = transform.localPosition;
            _phase = transform.localPosition.x * 1.7f + transform.localPosition.z * 0.9f;
            _speed = 14f + Mathf.Abs(Mathf.Sin(_phase)) * 16f;
        }

        private void Update()
        {
            transform.Rotate(0f, Time.deltaTime * _speed, 0f, Space.Self);
            transform.localPosition =
                _baseLocalPos + new Vector3(0f, Mathf.Sin(Time.time * 1.3f + _phase) * 0.08f, 0f);
        }
    }

    public sealed class ToyPadGlowPulse : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private Light _light;
        private Renderer _ringRenderer;
        private MaterialPropertyBlock _mpb;
        private Color _baseColor;
        private float _baseIntensity = 2.4f;
        private float _phase;

        public void Configure(Color baseColor, float baseIntensity, float phase)
        {
            _baseColor = baseColor;
            _baseIntensity = baseIntensity;
            _phase = phase;
            _light = GetComponent<Light>();
            _ringRenderer = GetComponent<Renderer>();
            if (_ringRenderer != null)
            {
                _mpb = new MaterialPropertyBlock();
                var hdr = _baseColor * 1.85f;
                hdr.a = _baseColor.a;
                _mpb.SetColor(BaseColorId, hdr);
                _ringRenderer.SetPropertyBlock(_mpb);
            }
        }

        private void Update()
        {
            var t = Time.time * 1.35f + _phase;
            var wave =
                0.88f + Mathf.Sin(t) * 0.12f + (Mathf.PerlinNoise(_phase, t * 2.1f) - 0.5f) * 0.08f;
            if (_light != null)
            {
                _light.intensity = _baseIntensity * wave;
            }

            if (_ringRenderer != null && _mpb != null)
            {
                var hdr = _baseColor * (1.85f * wave);
                hdr.a = _baseColor.a;
                _mpb.SetColor(BaseColorId, hdr);
                _ringRenderer.SetPropertyBlock(_mpb);
            }
        }
    }

    public sealed class FloatingVortonIslandMotion : MonoBehaviour
    {
        private Vector3 _baseLocalPos;
        private float _phase;
        private float _amp = 0.18f;
        private float _speed = 0.42f;
        private float _yawDrift = 1.6f;

        private void Awake()
        {
            _baseLocalPos = transform.localPosition;
            _phase = _baseLocalPos.x * 0.43f + _baseLocalPos.z * 0.37f;
            _amp = 0.10f + Mathf.Abs(Mathf.Sin(_phase)) * 0.22f;
            _speed = 0.26f + Mathf.Abs(Mathf.Cos(_phase)) * 0.22f;
            _yawDrift = Mathf.Sin(_phase) * 2.4f;
        }

        private void Update()
        {
            var t = Time.time * _speed + _phase;
            transform.localPosition =
                _baseLocalPos
                + new Vector3(
                    Mathf.Cos(t * 0.6f) * _amp * 0.22f,
                    Mathf.Sin(t) * _amp,
                    Mathf.Sin(t * 0.5f) * _amp * 0.18f
                );
            transform.Rotate(0f, Time.deltaTime * _yawDrift, 0f, Space.Self);
        }
    }

    public sealed class EerieEyeFlicker : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private Renderer _renderer;
        private MaterialPropertyBlock _mpb;
        private Color _baseColor;
        private float _phase;

        public void Configure(Color baseColor, float phase)
        {
            _baseColor = baseColor;
            _phase = phase;
            _renderer = GetComponent<Renderer>();
            if (_renderer != null)
            {
                _mpb = new MaterialPropertyBlock();
                _mpb.SetColor(BaseColorId, _baseColor);
                _renderer.SetPropertyBlock(_mpb);
            }
        }

        private void Update()
        {
            if (_renderer == null || _mpb == null)
            {
                return;
            }

            var t = Time.time;
            var flicker = 0.78f + Mathf.Sin(t * 1.9f + _phase) * 0.16f;
            var blinkWindow = Mathf.Repeat(t + _phase * 0.3f, 6.5f);
            if (blinkWindow > 6.22f && blinkWindow < 6.36f)
            {
                flicker = 0.08f;
            }

            _mpb.SetColor(BaseColorId, _baseColor * flicker);
            _renderer.SetPropertyBlock(_mpb);
        }
    }

    public sealed class SecretHideoutBuilder : MonoBehaviour
    {
        public const float TableSurfaceY = 0.78f;
        private const float TableRadius = 1.42f;
        private const float DaisRadius = 4.50f;

        private Light _tableFocusSpot;
        private ParticleSystem _cosmicDustParticles;

#if REALITIES_HAS_URP
        private VolumeProfile _runtimeVolumeProfile;
        private Bloom _ppBloom;
        private ChromaticAberration _ppChromatic;
        private LensDistortion _ppLens;
        private FilmGrain _ppGrain;
        private SplitToning _ppSplit;
#endif

        public bool IsToasterMode { get; private set; }
        public Vector3 TableCenter { get; private set; }
        public Vector3 SeatedCameraPosition { get; private set; }
        public Vector3 SeatedCameraLookTarget { get; private set; }
        public Vector3 StandingSpawnPosition { get; private set; }
        public GameObject BellObject { get; private set; }
        public Transform OpponentHeadTransform { get; private set; }

        public void BuildHideoutIfNeeded()
        {
            if (transform.Find("HideoutRoomRoot") != null)
            {
                return;
            }

            TableCenter = new Vector3(0f, TableSurfaceY, 0f);
            SeatedCameraPosition = new Vector3(0f, 1.56f, -1.72f);
            SeatedCameraLookTarget = new Vector3(0f, 0.84f, 0.10f);
            StandingSpawnPosition = new Vector3(0f, 0f, -2.55f);

            var root = new GameObject("HideoutRoomRoot").transform;
            root.SetParent(transform, false);

            var staticRoot = new GameObject("StaticWorldRoot").transform;
            staticRoot.SetParent(root, false);

            ConfigureAtmosphere(root);
            BuildVortonHubDais(staticRoot);
            BuildCircularToyPadTable(staticRoot, root);
            BuildOpponentSilhouette(root);
            BuildVortonCosmicAbyss(root);
            StaticBatchingUtility.Combine(staticRoot.gameObject);
        }

        public void SetToasterMode(bool enabled)
        {
            IsToasterMode = enabled;
            if (enabled)
            {
                Shader.EnableKeyword("REALITIES_TOASTER_MODE");
            }
            else
            {
                Shader.DisableKeyword("REALITIES_TOASTER_MODE");
            }

#if REALITIES_HAS_URP
            if (_ppBloom != null)
            {
                _ppBloom.active = !enabled;
            }

            if (_ppChromatic != null)
            {
                _ppChromatic.active = !enabled;
            }

            if (_ppLens != null)
            {
                _ppLens.active = !enabled;
            }

            if (_ppGrain != null)
            {
                _ppGrain.active = !enabled;
            }

            if (_ppSplit != null)
            {
                _ppSplit.active = !enabled;
            }
#endif

            if (_tableFocusSpot != null)
            {
                _tableFocusSpot.shadows = enabled ? LightShadows.None : LightShadows.Soft;
            }

            if (_cosmicDustParticles != null)
            {
                if (enabled)
                {
                    _cosmicDustParticles.Stop(
                        true,
                        ParticleSystemStopBehavior.StopEmittingAndClear
                    );
                }
                else
                {
                    _cosmicDustParticles.Play();
                }
            }
        }

        private void OnDestroy()
        {
            Shader.DisableKeyword("REALITIES_TOASTER_MODE");
#if REALITIES_HAS_URP
            if (_runtimeVolumeProfile != null)
            {
                Object.Destroy(_runtimeVolumeProfile);
                _runtimeVolumeProfile = null;
            }
#endif
        }

        private void ConfigureAtmosphere(Transform root)
        {
#if UNITY_6000_7_OR_NEWER
            var existingLights = Object.FindObjectsByType<Light>();
#else
            var existingLights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
#endif
            for (var i = 0; i < existingLights.Length; i++)
            {
                if (existingLights[i].type == LightType.Directional)
                {
                    existingLights[i].intensity = 0.05f;
                    existingLights[i].color = new Color(0.26f, 0.36f, 0.56f);
                }
            }

            RenderSettings.ambientLight = new Color(0.035f, 0.042f, 0.062f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.014f, 0.018f, 0.032f);
            RenderSettings.fogDensity = 0.052f;

            var mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                mainCam.backgroundColor = new Color(0.010f, 0.013f, 0.024f);
            }

#if REALITIES_HAS_URP
            var volGo = new GameObject("HideoutPostProcessVolume");
            volGo.transform.SetParent(root, false);
            var volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "VortonAnalogRuntimeProfile";

            var tonemap = profile.Add<Tonemapping>(true);
            tonemap.mode.Override(TonemappingMode.ACES);

            _ppBloom = profile.Add<Bloom>(true);
            _ppBloom.threshold.Override(0.72f);
            _ppBloom.intensity.Override(0.58f);
            _ppBloom.scatter.Override(0.72f);

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.46f);
            vignette.smoothness.Override(0.42f);
            vignette.color.Override(new Color(0.006f, 0.008f, 0.014f, 1f));

            var colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.Override(-0.08f);
            colorAdj.contrast.Override(24f);
            colorAdj.saturation.Override(-20f);
            colorAdj.colorFilter.Override(new Color(0.92f, 0.97f, 1.0f, 1f));

            _ppChromatic = profile.Add<ChromaticAberration>(true);
            _ppChromatic.intensity.Override(0.16f);

            _ppLens = profile.Add<LensDistortion>(true);
            _ppLens.intensity.Override(-0.07f);
            _ppLens.scale.Override(1.02f);

            _ppGrain = profile.Add<FilmGrain>(true);
            _ppGrain.type.Override(FilmGrainLookup.Medium3);
            _ppGrain.intensity.Override(0.38f);
            _ppGrain.response.Override(0.70f);

            _ppSplit = profile.Add<SplitToning>(true);
            _ppSplit.shadows.Override(new Color(0.28f, 0.36f, 0.48f, 1f));
            _ppSplit.highlights.Override(new Color(0.62f, 0.56f, 0.52f, 1f));
            _ppSplit.balance.Override(-18f);

            volume.sharedProfile = profile;
            _runtimeVolumeProfile = profile;
#endif
        }

        private void BuildVortonHubDais(Transform parent)
        {
            var stoneTex = BonelliMaterialFactory.GetVortonStoneTexture();
            var brickTex = BonelliMaterialFactory.GetLegoBrickTexture();

            var daisMat = BonelliMaterialFactory.CreateAnalogMaterial(
                stoneTex,
                new Color(0.54f, 0.56f, 0.62f),
                new Vector2(3.5f, 3.5f),
                0f,
                0.30f,
                0.24f,
                140f,
                26f,
                null,
                null,
                0.16f
            );
            var rimBrickMat = BonelliMaterialFactory.CreateAnalogMaterial(
                brickTex,
                new Color(0.42f, 0.44f, 0.52f),
                new Vector2(2f, 1f),
                0.002f,
                0.28f,
                0.22f,
                140f,
                24f,
                null,
                null,
                0.28f
            );
            var cyanStudMat = BonelliMaterialFactory.GetSharedTranslucentStudMaterial(
                new Color(0.26f, 0.86f, 0.94f),
                1.4f
            );

            // Walkable dark circular stone dais suspended in Vorton cosmic abyss (NO walls/ceiling/portal).
            var daisMesh = ProceduralMeshBuilder.GetCylinderDiscMesh(DaisRadius, 0.42f, 48);
            CreateMeshObject(
                "VortonHubDais",
                parent,
                daisMesh,
                new Vector3(0f, -0.21f, 0f),
                Quaternion.identity,
                daisMat,
                true
            );

            // Lower tapering underside rock core
            CreateMeshObject(
                "VortonDaisUnderRock",
                parent,
                ProceduralMeshBuilder.GetJaggedRockMesh(DaisRadius * 0.92f, 3.2f, 77),
                new Vector3(0f, -0.40f, 0f),
                Quaternion.identity,
                daisMat,
                false,
                false
            );

            // Outer broken ring trim
            CreateMeshObject(
                "VortonDaisRim",
                parent,
                ProceduralMeshBuilder.GetAnnularRingMesh(
                    DaisRadius - 0.34f,
                    DaisRadius + 0.08f,
                    0.14f,
                    48
                ),
                new Vector3(0f, 0.02f, 0f),
                Quaternion.identity,
                rimBrickMat,
                false
            );

            // Modular perimeter brick masonry markers along the open dais edge
            var brick4x2 = ProceduralMeshBuilder.GetLegoBrickMesh(4, 2, 2.5f, 0.085f);
            var studMesh = ProceduralMeshBuilder.GetLegoStudMesh(0.032f, 0.018f, 10);
            for (var i = 0; i < 16; i++)
            {
                if (i == 0 || i == 4 || i == 11)
                {
                    continue;
                }

                var ang = (i / 16f) * Mathf.PI * 2f;
                var px = Mathf.Cos(ang) * (DaisRadius - 0.22f);
                var pz = Mathf.Sin(ang) * (DaisRadius - 0.22f);
                var rot = Quaternion.Euler(0f, -ang * Mathf.Rad2Deg + 90f, 0f);
                CreateMeshObject(
                    "DaisEdgeBrick_" + i,
                    parent,
                    brick4x2,
                    new Vector3(px, 0.08f, pz),
                    rot,
                    rimBrickMat,
                    false
                );

                if (i % 3 == 0)
                {
                    CreateMeshObject(
                        "DaisEdgeStud_" + i,
                        parent,
                        studMesh,
                        new Vector3(px * 0.96f, 0.11f, pz * 0.96f),
                        Quaternion.identity,
                        cyanStudMat,
                        false,
                        false
                    );
                }
            }
        }

        private void BuildCircularToyPadTable(Transform staticParent, Transform dynamicParent)
        {
            var stoneTex = BonelliMaterialFactory.GetVortonStoneTexture();
            var brickTex = BonelliMaterialFactory.GetLegoBrickTexture();
            var padSurfaceTex = BonelliMaterialFactory.GetToyPadSurfaceTexture();
            var padEmissionTex = BonelliMaterialFactory.GetToyPadEmissionTexture();

            var tableTopMat = BonelliMaterialFactory.CreateAnalogMaterial(
                padSurfaceTex,
                Color.white,
                Vector2.one,
                0.002f,
                0.10f,
                0.14f,
                0f,
                38f,
                padEmissionTex,
                new Color(1.55f, 1.55f, 1.55f, 1f),
                0.24f,
                new Color(0.32f, 0.80f, 0.92f, 1f)
            );
            var stoneMat = BonelliMaterialFactory.CreateAnalogMaterial(
                stoneTex,
                new Color(0.56f, 0.58f, 0.64f),
                new Vector2(2f, 2f),
                0.0025f,
                0.28f,
                0.22f,
                140f,
                26f,
                null,
                null,
                0.18f
            );
            var brickDarkMat = BonelliMaterialFactory.CreateAnalogMaterial(
                brickTex,
                new Color(0.46f, 0.48f, 0.54f),
                new Vector2(1.5f, 1.5f),
                0.0025f,
                0.26f,
                0.20f,
                140f,
                26f,
                null,
                null,
                0.34f
            );
            var cableMat = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.06f, 0.06f, 0.08f),
                0.0015f,
                0.22f,
                null,
                0.38f
            );
            var boneMat = BonelliMaterialFactory.CreateAnalogMaterial(
                BonelliMaterialFactory.GetAgedParchmentTexture(),
                new Color(0.82f, 0.76f, 0.64f),
                Vector2.one,
                0.002f,
                0.22f,
                0.18f,
                140f,
                28f,
                null,
                null,
                0.16f
            );
            var ironMat = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.26f, 0.24f, 0.22f),
                0.0025f,
                0.24f,
                null,
                0.56f
            );

            var cyanColor = new Color(0.30f, 0.88f, 0.96f);
            var violetColor = new Color(0.64f, 0.36f, 0.98f);
            var amberColor = new Color(0.96f, 0.64f, 0.22f);

            var cyanStudMat = BonelliMaterialFactory.GetSharedTranslucentStudMaterial(
                cyanColor,
                2.2f
            );
            var violetStudMat = BonelliMaterialFactory.GetSharedTranslucentStudMaterial(
                violetColor,
                2.2f
            );
            var amberStudMat = BonelliMaterialFactory.GetSharedTranslucentStudMaterial(
                amberColor,
                2.2f
            );

            // Massive circular LEGO Dimensions Toy Pad tabletop resting top face at Y = TableSurfaceY (0.78m).
            var tabletop = CreateMeshObject(
                "TableTop",
                staticParent,
                ProceduralMeshBuilder.GetCylinderDiscMesh(TableRadius, 0.11f, 64),
                new Vector3(0f, TableSurfaceY - 0.055f, 0f),
                Quaternion.identity,
                tableTopMat,
                true
            );
            tabletop.name = "CircularToyPadTableTop";

            // Stepped heavy circular stone & brick pedestal descending to Y = 0
            CreateMeshObject(
                "ToyPadBevelCollar",
                staticParent,
                ProceduralMeshBuilder.GetAnnularRingMesh(
                    TableRadius - 0.06f,
                    TableRadius + 0.05f,
                    0.09f,
                    56
                ),
                new Vector3(0f, TableSurfaceY - 0.062f, 0f),
                Quaternion.identity,
                brickDarkMat,
                false
            );
            CreateMeshObject(
                "TablePedestalUpper",
                staticParent,
                ProceduralMeshBuilder.GetCylinderDiscMesh(1.06f, 0.24f, 36),
                new Vector3(0f, 0.56f, 0f),
                Quaternion.identity,
                stoneMat,
                false
            );
            CreateMeshObject(
                "TablePedestalCore",
                staticParent,
                ProceduralMeshBuilder.GetCylinderDiscMesh(0.76f, 0.44f, 28),
                new Vector3(0f, 0.26f, 0f),
                Quaternion.identity,
                stoneMat,
                true
            );
            CreateMeshObject(
                "TablePedestalBase",
                staticParent,
                ProceduralMeshBuilder.GetCylinderDiscMesh(1.18f, 0.10f, 36),
                new Vector3(0f, 0.05f, 0f),
                Quaternion.identity,
                brickDarkMat,
                false
            );

            // Vertical masonry ribs around pedestal
            for (var r = 0; r < 8; r++)
            {
                var ang = (r / 8f) * Mathf.PI * 2f;
                var rx = Mathf.Cos(ang) * 0.84f;
                var rz = Mathf.Sin(ang) * 0.84f;
                CreateMeshObject(
                    "PedestalRib_" + r,
                    staticParent,
                    ProceduralMeshBuilder.GetBeveledBoxMesh(0.14f, 0.54f, 0.22f, 0.015f),
                    new Vector3(rx, 0.32f, rz),
                    Quaternion.Euler(0f, -ang * Mathf.Rad2Deg + 90f, 0f),
                    brickDarkMat,
                    false
                );
            }

            // 3 Embedded Circular Glowing Toy Pad Landing Zones (flush glowing rings + pulsing point lights)
            BuildToyPadGlowZone(
                dynamicParent,
                "LeftCyanPad",
                new Vector3(-0.78f, TableSurfaceY, 0f),
                0.37f,
                0.415f,
                cyanColor,
                0f
            );
            BuildToyPadGlowZone(
                dynamicParent,
                "CenterVioletPad",
                new Vector3(0f, TableSurfaceY, 0f),
                0.41f,
                0.455f,
                violetColor,
                2.1f
            );
            BuildToyPadGlowZone(
                dynamicParent,
                "RightAmberPad",
                new Vector3(0.78f, TableSurfaceY, 0f),
                0.37f,
                0.415f,
                amberColor,
                4.2f
            );

            // Circular perimeter LEGO brick masonry directly on the table surface (NO portal arch in background!)
            var brick2x4 = ProceduralMeshBuilder.GetLegoBrickMesh(4, 2, 2.0f, 0.044f);
            var brick2x2 = ProceduralMeshBuilder.GetLegoBrickMesh(2, 2, 2.0f, 0.044f);
            var brick1x2 = ProceduralMeshBuilder.GetLegoBrickMesh(2, 1, 3.0f, 0.044f);
            var studSmall = ProceduralMeshBuilder.GetLegoStudMesh(0.015f, 0.010f, 10);

            // Leave center-front (player side ~-90°) open and center-back (opponent view ~+90°) low/open
            float[] brickAngles =
            {
                -152f,
                -135f,
                -120f,
                -35f,
                -20f,
                18f,
                34f,
                50f,
                130f,
                146f,
                162f,
                -172f,
                8f,
                174f,
            };
            for (var i = 0; i < brickAngles.Length; i++)
            {
                var rad = brickAngles[i] * Mathf.Deg2Rad;
                var bx = Mathf.Cos(rad) * 1.35f;
                var bz = Mathf.Sin(rad) * 1.35f;
                var rot = Quaternion.Euler(0f, -brickAngles[i] + 90f, 0f);
                var mesh = i % 3 == 0 ? brick2x4 : (i % 3 == 1 ? brick2x2 : brick1x2);
                var hOff = i % 3 == 2 ? 0.026f : 0.018f;
                CreateMeshObject(
                    "PerimeterBrick_" + i,
                    staticParent,
                    mesh,
                    new Vector3(bx, TableSurfaceY + hOff, bz),
                    rot,
                    i % 2 == 0 ? brickDarkMat : stoneMat,
                    false
                );

                // Glowing translucent LEGO studs dotted along perimeter bricks
                var studMat =
                    i % 3 == 0 ? cyanStudMat : (i % 3 == 1 ? amberStudMat : violetStudMat);
                CreateMeshObject(
                    "PerimeterGlowStud_" + i,
                    staticParent,
                    studSmall,
                    new Vector3(bx * 0.98f, TableSurfaceY + hOff + 0.024f, bz * 0.98f),
                    Quaternion.identity,
                    studMat,
                    false,
                    false
                );
            }

            // Small low-profile angular LEGO brick mini-arches (~0.14m-0.19m tall) directly on table perimeter
            BuildMiniLegoArch(
                staticParent,
                "MiniArch_Left",
                158f,
                1.34f,
                0.16f,
                brickDarkMat,
                cyanStudMat
            );
            BuildMiniLegoArch(
                staticParent,
                "MiniArch_Right",
                22f,
                1.34f,
                0.16f,
                brickDarkMat,
                amberStudMat
            );
            BuildMiniLegoArch(
                staticParent,
                "MiniArch_RearLeft",
                132f,
                1.33f,
                0.19f,
                stoneMat,
                violetStudMat
            );
            BuildMiniLegoArch(
                staticParent,
                "MiniArch_RearRight",
                48f,
                1.33f,
                0.19f,
                stoneMat,
                cyanStudMat
            );

            // Exposed dark wiring / cables snaking along the outer table rim
            for (var c = 0; c < 10; c++)
            {
                var a0 = (c * 36f - 170f) * Mathf.Deg2Rad;
                var a1 = a0 + 0.42f;
                var p0 = new Vector3(
                    Mathf.Cos(a0) * 1.29f,
                    TableSurfaceY + 0.008f,
                    Mathf.Sin(a0) * 1.29f
                );
                var p1 = new Vector3(
                    Mathf.Cos(a1) * 1.27f,
                    TableSurfaceY + 0.008f,
                    Mathf.Sin(a1) * 1.27f
                );
                var mid = (p0 + p1) * 0.5f;
                var delta = p1 - p0;
                CreateMeshObject(
                    "RimCable_" + c,
                    staticParent,
                    ProceduralMeshBuilder.GetBeveledBoxMesh(
                        0.011f,
                        0.011f,
                        delta.magnitude,
                        0.003f
                    ),
                    mid,
                    Quaternion.LookRotation(delta.normalized, Vector3.up),
                    cableMat,
                    false,
                    false
                );
            }

            // 5 Raised Triangular Keystone reliefs (Scale, Locate, Shift, Chroma, Elemental)
            var keystoneMesh = ProceduralMeshBuilder.GetKeystoneTriangleMesh(0.068f, 0.018f);
            Vector3[] ksPositions =
            {
                new Vector3(-0.46f, TableSurfaceY + 0.008f, 0.72f),
                new Vector3(0.0f, TableSurfaceY + 0.008f, 0.92f),
                new Vector3(0.46f, TableSurfaceY + 0.008f, 0.72f),
                new Vector3(-0.56f, TableSurfaceY + 0.008f, -0.78f),
                new Vector3(0.56f, TableSurfaceY + 0.008f, -0.78f),
            };
            Material[] ksMats =
            {
                cyanStudMat,
                violetStudMat,
                violetStudMat,
                cyanStudMat,
                amberStudMat,
            };
            for (var k = 0; k < ksPositions.Length; k++)
            {
                CreateMeshObject(
                    "KeystoneRelief_" + k,
                    staticParent,
                    keystoneMesh,
                    ksPositions[k],
                    Quaternion.Euler(0f, k * 24f, 0f),
                    ksMats[k],
                    false,
                    false
                );
            }

            // Scattered loose LEGO bricks, stud tokens, Inscryption teeth, and bone counters (outside card slots)
            BuildScatteredGamePieces(
                staticParent,
                brickDarkMat,
                boneMat,
                cyanStudMat,
                violetStudMat,
                amberStudMat
            );

            // Tarnished iron-and-bone ritual Turn Bell on right margin of Toy Pad
            var bellRoot = new GameObject("TurnBell");
            bellRoot.transform.SetParent(dynamicParent, false);
            bellRoot.transform.position = new Vector3(1.18f, TableSurfaceY + 0.010f, -0.06f);
            bellRoot.AddComponent<TableBellInteractable>();

            CreateMeshObject(
                "BellBase",
                bellRoot.transform,
                ProceduralMeshBuilder.GetLegoBrickMesh(4, 4, 1.0f, 0.038f),
                new Vector3(0f, 0.008f, 0f),
                Quaternion.identity,
                stoneMat,
                false
            );
            CreateMeshObject(
                "BellDome",
                bellRoot.transform,
                ProceduralMeshBuilder.GetBrassBellMesh(),
                new Vector3(0f, 0.016f, 0f),
                Quaternion.identity,
                ironMat,
                false
            );
            CreateMeshObject(
                "BellStudCap",
                bellRoot.transform,
                ProceduralMeshBuilder.GetLegoStudMesh(0.019f, 0.012f, 12),
                new Vector3(0f, 0.116f, 0f),
                Quaternion.identity,
                amberStudMat,
                false,
                false
            );

            var hitCol = bellRoot.AddComponent<BoxCollider>();
            hitCol.center = new Vector3(0f, 0.058f, 0f);
            hitCol.size = new Vector3(0.18f, 0.14f, 0.18f);
            BellObject = bellRoot;
        }

        private void BuildToyPadGlowZone(
            Transform parent,
            string name,
            Vector3 centerPos,
            float innerR,
            float outerR,
            Color color,
            float phase
        )
        {
            var ringMat = BonelliMaterialFactory.GetSharedVfxUnlitMaterial();
            var ringGo = CreateMeshObject(
                name + "_GlowRing",
                parent,
                ProceduralMeshBuilder.GetAnnularRingMesh(innerR, outerR, 0.005f, 48),
                new Vector3(centerPos.x, centerPos.y + 0.002f, centerPos.z),
                Quaternion.identity,
                ringMat,
                false,
                false
            );
            var pulseRing = ringGo.AddComponent<ToyPadGlowPulse>();
            pulseRing.Configure(color, 1.85f, phase);

            var lightGo = new GameObject(name + "_PointLight");
            lightGo.transform.SetParent(parent, false);
            lightGo.transform.position = new Vector3(centerPos.x, centerPos.y + 0.24f, centerPos.z);
            var lt = lightGo.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = color;
            lt.range = 2.9f;
            lt.intensity = 2.6f;
            lt.shadows = LightShadows.None;
            var pulseLight = lightGo.AddComponent<ToyPadGlowPulse>();
            pulseLight.Configure(color, 2.6f, phase);
        }

        private void BuildMiniLegoArch(
            Transform parent,
            string name,
            float angleDeg,
            float radius,
            float height,
            Material brickMat,
            Material studMat
        )
        {
            var rad = angleDeg * Mathf.Deg2Rad;
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.localPosition = new Vector3(
                Mathf.Cos(rad) * radius,
                TableSurfaceY,
                Mathf.Sin(rad) * radius
            );
            root.localRotation = Quaternion.Euler(0f, -angleDeg + 90f, 0f);

            var pillar = ProceduralMeshBuilder.GetLegoBrickMesh(2, 2, 3.0f, 0.036f);
            var span = ProceduralMeshBuilder.GetLegoBrickMesh(6, 2, 1.5f, 0.036f);
            var stud = ProceduralMeshBuilder.GetLegoStudMesh(0.014f, 0.010f, 10);

            CreateMeshObject(
                "PillarL",
                root,
                pillar,
                new Vector3(-0.088f, height * 0.22f, 0f),
                Quaternion.identity,
                brickMat,
                false
            );
            CreateMeshObject(
                "PillarR",
                root,
                pillar,
                new Vector3(0.088f, height * 0.22f, 0f),
                Quaternion.identity,
                brickMat,
                false
            );
            CreateMeshObject(
                "PillarLTop",
                root,
                pillar,
                new Vector3(-0.088f, height * 0.56f, 0f),
                Quaternion.identity,
                brickMat,
                false
            );
            CreateMeshObject(
                "PillarRTop",
                root,
                pillar,
                new Vector3(0.088f, height * 0.56f, 0f),
                Quaternion.identity,
                brickMat,
                false
            );
            CreateMeshObject(
                "ArchBridge",
                root,
                span,
                new Vector3(0f, height * 0.84f, 0f),
                Quaternion.identity,
                brickMat,
                false
            );
            CreateMeshObject(
                "ArchStudL",
                root,
                stud,
                new Vector3(-0.07f, height * 0.96f, 0f),
                Quaternion.identity,
                studMat,
                false,
                false
            );
            CreateMeshObject(
                "ArchStudC",
                root,
                stud,
                new Vector3(0f, height * 0.96f, 0f),
                Quaternion.identity,
                studMat,
                false,
                false
            );
            CreateMeshObject(
                "ArchStudR",
                root,
                stud,
                new Vector3(0.07f, height * 0.96f, 0f),
                Quaternion.identity,
                studMat,
                false,
                false
            );
        }

        private void BuildScatteredGamePieces(
            Transform parent,
            Material brickMat,
            Material boneMat,
            Material cyanStudMat,
            Material violetStudMat,
            Material amberStudMat
        )
        {
            var looseBrick = ProceduralMeshBuilder.GetLegoBrickMesh(2, 1, 2.0f, 0.036f);
            var studMesh = ProceduralMeshBuilder.GetLegoStudMesh(0.015f, 0.009f, 10);
            var toothMesh = ProceduralMeshBuilder.GetToothMesh(1.05f);
            var boneMesh = ProceduralMeshBuilder.GetBoneCounterMesh(1.0f);

            // Loose LEGO brick pieces outside card zones
            Vector3[] brickPos =
            {
                new Vector3(-1.12f, TableSurfaceY + 0.014f, -0.34f),
                new Vector3(-1.06f, TableSurfaceY + 0.014f, 0.24f),
                new Vector3(1.10f, TableSurfaceY + 0.014f, 0.36f),
                new Vector3(-0.82f, TableSurfaceY + 0.014f, -0.92f),
                new Vector3(0.84f, TableSurfaceY + 0.014f, -0.92f),
            };
            for (var i = 0; i < brickPos.Length; i++)
            {
                CreateMeshObject(
                    "LooseBrick_" + i,
                    parent,
                    looseBrick,
                    brickPos[i],
                    Quaternion.Euler(0f, 22f + i * 47f, 0f),
                    brickMat,
                    false,
                    false
                );
            }

            // Scattered translucent stud tokens
            Vector3[] studPos =
            {
                new Vector3(-1.18f, TableSurfaceY + 0.006f, -0.10f),
                new Vector3(-1.12f, TableSurfaceY + 0.006f, -0.16f),
                new Vector3(-1.14f, TableSurfaceY + 0.006f, 0.08f),
                new Vector3(1.06f, TableSurfaceY + 0.006f, -0.26f),
                new Vector3(1.12f, TableSurfaceY + 0.006f, -0.32f),
                new Vector3(-0.34f, TableSurfaceY + 0.006f, 1.06f),
                new Vector3(0.30f, TableSurfaceY + 0.006f, 1.08f),
                new Vector3(1.04f, TableSurfaceY + 0.006f, 0.56f),
                new Vector3(-0.98f, TableSurfaceY + 0.006f, 0.64f),
            };
            Material[] studMats = { cyanStudMat, amberStudMat, violetStudMat };
            for (var i = 0; i < studPos.Length; i++)
            {
                CreateMeshObject(
                    "StudToken_" + i,
                    parent,
                    studMesh,
                    studPos[i],
                    Quaternion.identity,
                    studMats[i % studMats.Length],
                    false,
                    false
                );
            }

            // Inscryption-style tooth counters clustered near the player flanks
            Vector3[] teethPos =
            {
                new Vector3(-1.04f, TableSurfaceY + 0.005f, -0.52f),
                new Vector3(-1.08f, TableSurfaceY + 0.005f, -0.46f),
                new Vector3(-0.99f, TableSurfaceY + 0.005f, -0.42f),
                new Vector3(1.12f, TableSurfaceY + 0.005f, 0.16f),
                new Vector3(1.08f, TableSurfaceY + 0.005f, 0.22f),
            };
            for (var i = 0; i < teethPos.Length; i++)
            {
                CreateMeshObject(
                    "ToothCounter_" + i,
                    parent,
                    toothMesh,
                    teethPos[i],
                    Quaternion.Euler(78f, i * 63f, 18f),
                    boneMat,
                    false,
                    false
                );
            }

            // Small notched bone counters
            Vector3[] bonePos =
            {
                new Vector3(-1.12f, TableSurfaceY + 0.007f, -0.62f),
                new Vector3(1.06f, TableSurfaceY + 0.007f, 0.08f),
                new Vector3(-0.18f, TableSurfaceY + 0.007f, 1.06f),
                new Vector3(0.18f, TableSurfaceY + 0.007f, 1.04f),
            };
            for (var i = 0; i < bonePos.Length; i++)
            {
                CreateMeshObject(
                    "BoneCounter_" + i,
                    parent,
                    boneMesh,
                    bonePos[i],
                    Quaternion.Euler(0f, 15f + i * 52f, 0f),
                    boneMat,
                    false,
                    false
                );
            }
        }

        private void BuildOpponentSilhouette(Transform parent)
        {
            var cloakMat = BonelliMaterialFactory.CreateAnalogMaterial(
                BonelliMaterialFactory.GetVortonStoneTexture(),
                new Color(0.05f, 0.055f, 0.08f),
                new Vector2(2f, 2f),
                0.006f,
                0.42f,
                0.30f,
                140f,
                20f,
                null,
                null,
                0.10f,
                new Color(0.20f, 0.42f, 0.56f, 1f)
            );
            var clawMat = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.08f, 0.08f, 0.10f),
                0.003f,
                0.34f,
                null,
                0.18f
            );
            var eyeColor = new Color(0.68f, 0.96f, 1.0f, 1f);
            var eyeMat = BonelliMaterialFactory.GetSharedVfxUnlitMaterial();

            var oppRoot = new GameObject("OpponentSilhouette");
            oppRoot.transform.SetParent(parent, false);
            oppRoot.transform.position = new Vector3(0f, 0.56f, 1.56f);

            var cloak = CreateMeshObject(
                "OpponentCloak",
                oppRoot.transform,
                ProceduralMeshBuilder.GetCloakBodyMesh(),
                Vector3.zero,
                Quaternion.identity,
                cloakMat,
                false
            );
            cloak.transform.localScale = new Vector3(1.24f, 1.18f, 0.94f);

            // Menacing hunched shoulders & dark clawed hands hovering near the shadowed far rim
            var leftHand = CreateMeshObject(
                "OpponentHandL",
                oppRoot.transform,
                ProceduralMeshBuilder.GetBeveledBoxMesh(0.11f, 0.036f, 0.14f, 0.01f),
                new Vector3(-0.34f, 0.25f, -0.34f),
                Quaternion.Euler(14f, 16f, -8f),
                clawMat,
                false
            );
            var rightHand = CreateMeshObject(
                "OpponentHandR",
                oppRoot.transform,
                ProceduralMeshBuilder.GetBeveledBoxMesh(0.11f, 0.036f, 0.14f, 0.01f),
                new Vector3(0.34f, 0.25f, -0.34f),
                Quaternion.Euler(14f, -16f, 8f),
                clawMat,
                false
            );
            for (var f = -1; f <= 1; f++)
            {
                CreateMeshObject(
                    "ClawL_" + f,
                    leftHand.transform,
                    ProceduralMeshBuilder.GetToothMesh(1.3f),
                    new Vector3(f * 0.032f, -0.008f, -0.075f),
                    Quaternion.Euler(-76f, 0f, 0f),
                    clawMat,
                    false
                );
                CreateMeshObject(
                    "ClawR_" + f,
                    rightHand.transform,
                    ProceduralMeshBuilder.GetToothMesh(1.3f),
                    new Vector3(f * 0.032f, -0.008f, -0.075f),
                    Quaternion.Euler(-76f, 0f, 0f),
                    clawMat,
                    false
                );
            }

            var headPivot = new GameObject("OpponentHead");
            headPivot.transform.SetParent(oppRoot.transform, false);
            headPivot.transform.localPosition = new Vector3(0f, 0.78f, -0.05f);
            headPivot.AddComponent<OpponentIdleMotion>();

            var cowl = CreateMeshObject(
                "OpponentCowl",
                headPivot.transform,
                ProceduralMeshBuilder.GetCowlHeadMesh(),
                Vector3.zero,
                Quaternion.identity,
                cloakMat,
                false
            );
            cowl.transform.localScale = new Vector3(1.16f, 1.18f, 1.24f);

            var leftEye = CreateMeshObject(
                "LeftEye",
                headPivot.transform,
                ProceduralMeshBuilder.GetCrystalMesh(0.011f, 0.034f),
                new Vector3(-0.056f, 0.015f, -0.178f),
                Quaternion.Euler(0f, 0f, 90f),
                eyeMat,
                false,
                false
            );
            leftEye.transform.localScale = new Vector3(0.55f, 1.15f, 0.45f);
            leftEye.AddComponent<EerieEyeFlicker>().Configure(eyeColor * 2.2f, 0.0f);

            var rightEye = CreateMeshObject(
                "RightEye",
                headPivot.transform,
                ProceduralMeshBuilder.GetCrystalMesh(0.011f, 0.034f),
                new Vector3(0.056f, 0.015f, -0.178f),
                Quaternion.Euler(0f, 0f, 90f),
                eyeMat,
                false,
                false
            );
            rightEye.transform.localScale = new Vector3(0.55f, 1.15f, 0.45f);
            rightEye.AddComponent<EerieEyeFlicker>().Configure(eyeColor * 2.2f, 0.0f);

            OpponentHeadTransform = headPivot.transform;
        }

        private void BuildVortonCosmicAbyss(Transform parent)
        {
            // Tight cool overhead focus light so cards remain readable while opponent & void stay steeped in gloom.
            var spotGo = new GameObject("TableFocusSpot");
            spotGo.transform.SetParent(parent, false);
            spotGo.transform.position = new Vector3(0f, 2.35f, -0.18f);
            spotGo.transform.rotation = Quaternion.Euler(84f, 0f, 0f);
            var spot = spotGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(0.68f, 0.80f, 0.90f);
            spot.range = 6.5f;
            spot.spotAngle = 56f;
            spot.innerSpotAngle = 28f;
            spot.intensity = 2.2f;
            spot.shadows = LightShadows.Soft;
            _tableFocusSpot = spot;

            var rockMat = BonelliMaterialFactory.CreateAnalogMaterial(
                BonelliMaterialFactory.GetVortonStoneTexture(),
                new Color(0.32f, 0.34f, 0.42f),
                new Vector2(2f, 2f),
                0.004f,
                0.34f,
                0.26f,
                120f,
                22f,
                null,
                null,
                0.12f
            );
            var brickMat = BonelliMaterialFactory.CreateAnalogMaterial(
                BonelliMaterialFactory.GetLegoBrickTexture(),
                new Color(0.28f, 0.30f, 0.38f),
                Vector2.one,
                0.003f,
                0.30f,
                0.24f,
                120f,
                22f,
                null,
                null,
                0.24f
            );
            var crystalMats = new Material[]
            {
                BonelliMaterialFactory.GetSharedEmissiveMaterial(
                    new Color(0.24f, 0.82f, 0.92f),
                    1.6f
                ),
                BonelliMaterialFactory.GetSharedEmissiveMaterial(
                    new Color(0.56f, 0.32f, 0.94f),
                    1.6f
                ),
                BonelliMaterialFactory.GetSharedEmissiveMaterial(
                    new Color(0.90f, 0.58f, 0.20f),
                    1.6f
                ),
            };

            // 12 distant crumbling floating rock platforms made of LEGO bricks encircling Vorton abyss
            var islandBrick = ProceduralMeshBuilder.GetLegoBrickMesh(4, 2, 2.5f, 0.14f);
            var islandDebris = ProceduralMeshBuilder.GetLegoBrickMesh(2, 2, 2.0f, 0.10f);
            var studMesh = ProceduralMeshBuilder.GetLegoStudMesh(0.06f, 0.035f, 10);

            for (var i = 0; i < 12; i++)
            {
                var angDeg = -25f + i * 21f; // layered arc behind opponent and flanking abyss
                var rad = angDeg * Mathf.Deg2Rad;
                var dist = 5.8f + (i % 4) * 2.9f;
                var height = 0.6f + Mathf.Sin(i * 1.37f) * 2.1f + (i % 3) * 0.7f;
                var radius = 0.68f + (i % 3) * 0.34f;
                var depth = 0.88f + (i % 4) * 0.42f;

                var islRoot = new GameObject("VortonFloatingIsland_" + i).transform;
                islRoot.SetParent(parent, false);
                islRoot.localPosition = new Vector3(
                    Mathf.Cos(rad) * dist,
                    height,
                    Mathf.Sin(rad) * dist
                );
                islRoot.localRotation = Quaternion.Euler(0f, i * 37f, 0f);
                islRoot.gameObject.AddComponent<FloatingVortonIslandMotion>();

                CreateMeshObject(
                    "IslandRock",
                    islRoot,
                    ProceduralMeshBuilder.GetJaggedRockMesh(radius, depth, 400 + i * 19),
                    Vector3.zero,
                    Quaternion.identity,
                    rockMat,
                    false,
                    false,
                    false
                );

                // Crumbling LEGO brick cap & dangling debris
                CreateMeshObject(
                    "IslandBrickCap",
                    islRoot,
                    islandBrick,
                    new Vector3(0f, 0.07f, 0f),
                    Quaternion.Euler(0f, i * 19f, 0f),
                    brickMat,
                    false,
                    false,
                    false
                );
                CreateMeshObject(
                    "IslandDebris",
                    islRoot,
                    islandDebris,
                    new Vector3(radius * 0.55f, -depth * 0.48f, radius * 0.25f),
                    Quaternion.Euler(18f, 34f, -22f),
                    brickMat,
                    false,
                    false,
                    false
                );

                // Dim glowing Vorton crystal or stud accent
                var accentMat = crystalMats[i % crystalMats.Length];
                if (i % 2 == 0)
                {
                    var cryst = CreateMeshObject(
                        "IslandCrystal",
                        islRoot,
                        ProceduralMeshBuilder.GetCrystalMesh(0.14f, 0.42f),
                        new Vector3(-radius * 0.28f, 0.48f, 0.14f),
                        Quaternion.Euler(12f, 0f, -10f),
                        accentMat,
                        false,
                        false,
                        false
                    );
                    cryst.AddComponent<CrystalSpinMotion>();
                }
                else
                {
                    CreateMeshObject(
                        "IslandStudBeacon",
                        islRoot,
                        studMesh,
                        new Vector3(0f, 0.16f, 0f),
                        Quaternion.identity,
                        accentMat,
                        false,
                        false,
                        false
                    );
                }
            }

            _cosmicDustParticles = CreateCosmicDustParticles(parent, new Vector3(0f, 1.85f, 1.2f));
        }

        private static ParticleSystem CreateCosmicDustParticles(Transform parent, Vector3 pos)
        {
            var go = new GameObject("VortonCosmicDust");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5.5f, 10.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.015f, 0.055f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.024f);
            main.startColor = new Color(0.54f, 0.72f, 0.86f, 0.30f);
            main.maxParticles = 64;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 8f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(11.0f, 4.2f, 9.0f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = BonelliMaterialFactory.GetSharedEmissiveMaterial(
                new Color(0.46f, 0.68f, 0.88f),
                1.25f
            );
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ps;
        }

        private static GameObject CreateMeshObject(
            string name,
            Transform parent,
            Mesh mesh,
            Vector3 position,
            Quaternion rotation,
            Material material,
            bool keepCollider,
            bool castShadows = true,
            bool receiveShadows = true
        )
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = receiveShadows;
            if (keepCollider)
            {
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
            }

            return go;
        }
    }
}
