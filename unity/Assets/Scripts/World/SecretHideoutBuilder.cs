using Realities.Unity.Visuals;
using UnityEngine;
#if REALITIES_HAS_URP
using UnityEngine.Rendering;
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
                _baseLocalPos + new Vector3(0f, Mathf.Sin(t * 1.4f) * 0.012f, 0f);
            transform.localRotation =
                _baseLocalRot
                * Quaternion.Euler(Mathf.Sin(t * 0.8f) * 2.0f, Mathf.Sin(t * 0.55f) * 3.8f, 0f);
        }
    }

    public sealed class CrystalSpinMotion : MonoBehaviour
    {
        private Vector3 _baseLocalPos;

        private void Awake()
        {
            _baseLocalPos = transform.localPosition;
        }

        private void Update()
        {
            transform.Rotate(0f, Time.deltaTime * 28f, 0f, Space.Self);
            transform.localPosition =
                _baseLocalPos + new Vector3(0f, Mathf.Sin(Time.time * 1.8f) * 0.025f, 0f);
        }
    }

    public sealed class CandleFlickerLight : MonoBehaviour
    {
        private Light _light;
        private float _baseIntensity = 1.8f;
        private float _seed;

        private void Awake()
        {
            _light = GetComponent<Light>();
            if (_light != null)
            {
                _baseIntensity = _light.intensity;
            }

            _seed = transform.position.x * 13.7f + transform.position.z * 7.3f;
        }

        private void Update()
        {
            if (_light == null)
            {
                return;
            }

            var t = Time.time * 5.2f;
            var n = Mathf.PerlinNoise(_seed, t) - 0.5f;
            var pulse = Mathf.Sin(t * 1.7f) * 0.06f;
            _light.intensity = _baseIntensity + n * 0.55f + pulse;
        }
    }

    public sealed class SecretHideoutBuilder : MonoBehaviour
    {
        public const float TableSurfaceY = 0.78f;

#if REALITIES_HAS_URP
        private VolumeProfile _runtimeVolumeProfile;
#endif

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
            SeatedCameraPosition = new Vector3(0f, 1.78f, -1.42f);
            SeatedCameraLookTarget = new Vector3(0f, 0.80f, 0.02f);
            StandingSpawnPosition = new Vector3(0f, 0f, -2.25f);

            var root = new GameObject("HideoutRoomRoot").transform;
            root.SetParent(transform, false);

            ConfigureAtmosphere(root);
            BuildRoomShell(root);
            BuildDuelTable(root);
            BuildOpponentSilhouette(root);
            BuildPendantLamp(root);
            BuildRoomProps(root);
        }

        private void OnDestroy()
        {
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
                    existingLights[i].intensity = 0.08f;
                    existingLights[i].color = new Color(0.42f, 0.50f, 0.72f);
                }
            }

            RenderSettings.ambientLight = new Color(0.14f, 0.15f, 0.22f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.04f, 0.045f, 0.075f);
            RenderSettings.fogDensity = 0.052f;

            var mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                mainCam.backgroundColor = new Color(0.03f, 0.035f, 0.06f);
            }

#if REALITIES_HAS_URP
            var volGo = new GameObject("HideoutPostProcessVolume");
            volGo.transform.SetParent(root, false);
            var volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "HideoutRuntimeProfile";

            var tonemap = profile.Add<Tonemapping>(true);
            tonemap.mode.Override(TonemappingMode.ACES);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.92f);
            bloom.intensity.Override(0.42f);
            bloom.scatter.Override(0.68f);

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.32f);
            vignette.smoothness.Override(0.44f);
            vignette.color.Override(new Color(0.03f, 0.03f, 0.06f, 1f));

            var colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.Override(0.18f);
            colorAdj.contrast.Override(16f);
            colorAdj.saturation.Override(10f);

            var whiteBal = profile.Add<WhiteBalance>(true);
            whiteBal.temperature.Override(7f);

            var grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.13f);

            volume.sharedProfile = profile;
            _runtimeVolumeProfile = profile;
#endif
        }

        private void BuildRoomShell(Transform parent)
        {
            var woodTex = BonelliMaterialFactory.GetWoodTexture();
            var plasterTex = BonelliMaterialFactory.GetPlasterTexture();
            var feltTex = BonelliMaterialFactory.GetFeltTexture();

            var floorMat = BonelliMaterialFactory.CreateTexturedInkedMaterial(
                woodTex,
                new Color(0.86f, 0.76f, 0.68f),
                new Vector2(4.0f, 4.0f),
                0f,
                0.16f,
                null,
                0.38f
            );
            var wallMat = BonelliMaterialFactory.CreateTexturedInkedMaterial(
                plasterTex,
                new Color(0.92f, 0.86f, 0.80f),
                new Vector2(3.0f, 1.8f),
                0f,
                0.18f,
                null,
                0.15f
            );
            var wainscotMat = BonelliMaterialFactory.CreateTexturedInkedMaterial(
                woodTex,
                new Color(0.58f, 0.48f, 0.40f),
                new Vector2(4f, 1f),
                0f,
                0.18f,
                null,
                0.32f
            );
            var trimMat = BonelliMaterialFactory.CreateTexturedInkedMaterial(
                woodTex,
                new Color(0.42f, 0.32f, 0.25f),
                new Vector2(2f, 0.5f),
                0.002f,
                0.14f,
                null,
                0.36f
            );
            var ceilingMat = BonelliMaterialFactory.CreateTexturedInkedMaterial(
                plasterTex,
                new Color(0.44f, 0.40f, 0.38f),
                new Vector2(3f, 3f),
                0f,
                0.24f,
                null,
                0.12f
            );
            var rugMat = BonelliMaterialFactory.CreateTexturedInkedMaterial(
                feltTex,
                new Color(0.82f, 0.26f, 0.22f),
                new Vector2(1.0f, 1.0f),
                0.002f,
                0.10f,
                null,
                0.10f
            );
            var brassMat = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.88f, 0.68f, 0.24f),
                0.002f,
                0.08f,
                null,
                0.80f
            );

            // 8m x 8m x 3.6m enclosed secret hideout shell.
            CreateBox(
                "Floor",
                parent,
                new Vector3(0f, -0.05f, 0f),
                new Vector3(8.2f, 0.1f, 8.2f),
                floorMat,
                true
            );
            CreateBox(
                "Ceiling",
                parent,
                new Vector3(0f, 3.65f, 0f),
                new Vector3(8.2f, 0.1f, 8.2f),
                ceilingMat,
                false
            );

            CreateBox(
                "WallNorth",
                parent,
                new Vector3(0f, 1.8f, 4.05f),
                new Vector3(8.2f, 3.6f, 0.1f),
                wallMat,
                true
            );
            CreateBox(
                "WallSouth",
                parent,
                new Vector3(0f, 1.8f, -4.05f),
                new Vector3(8.2f, 3.6f, 0.1f),
                wallMat,
                true
            );
            CreateBox(
                "WallEast",
                parent,
                new Vector3(4.05f, 1.8f, 0f),
                new Vector3(0.1f, 3.6f, 8.2f),
                wallMat,
                true
            );
            CreateBox(
                "WallWest",
                parent,
                new Vector3(-4.05f, 1.8f, 0f),
                new Vector3(0.1f, 3.6f, 8.2f),
                wallMat,
                true
            );

            // Woven vintage rug centered beneath the duel table with gilded border trim.
            CreateMeshObject(
                "HideoutRug",
                parent,
                ProceduralMeshBuilder.GetBeveledBoxMesh(4.0f, 0.014f, 3.35f, 0.06f),
                new Vector3(0f, 0.007f, 0f),
                Quaternion.identity,
                rugMat,
                false
            );
            CreateMeshObject(
                "HideoutRugBorder",
                parent,
                ProceduralMeshBuilder.GetBeveledBoxMesh(4.18f, 0.010f, 3.52f, 0.08f),
                new Vector3(0f, 0.004f, 0f),
                Quaternion.identity,
                brassMat,
                false
            );

            // Wainscoting panels, baseboards, chair rails, and crown molding.
            CreateBox(
                "WainscotNorth",
                parent,
                new Vector3(0f, 0.55f, 3.97f),
                new Vector3(7.9f, 1.1f, 0.06f),
                wainscotMat,
                false
            );
            CreateBox(
                "WainscotSouth",
                parent,
                new Vector3(0f, 0.55f, -3.97f),
                new Vector3(7.9f, 1.1f, 0.06f),
                wainscotMat,
                false
            );
            CreateBox(
                "WainscotEast",
                parent,
                new Vector3(3.97f, 0.55f, 0f),
                new Vector3(0.06f, 1.1f, 7.9f),
                wainscotMat,
                false
            );
            CreateBox(
                "WainscotWest",
                parent,
                new Vector3(-3.97f, 0.55f, 0f),
                new Vector3(0.06f, 1.1f, 7.9f),
                wainscotMat,
                false
            );

            // Dark wooden baseboards & upper crown molding.
            CreateBox(
                "BaseboardNorth",
                parent,
                new Vector3(0f, 0.08f, 3.94f),
                new Vector3(7.96f, 0.16f, 0.08f),
                trimMat,
                false
            );
            CreateBox(
                "BaseboardSouth",
                parent,
                new Vector3(0f, 0.08f, -3.94f),
                new Vector3(7.96f, 0.16f, 0.08f),
                trimMat,
                false
            );
            CreateBox(
                "BaseboardEast",
                parent,
                new Vector3(3.94f, 0.08f, 0f),
                new Vector3(0.08f, 0.16f, 7.96f),
                trimMat,
                false
            );
            CreateBox(
                "BaseboardWest",
                parent,
                new Vector3(-3.94f, 0.08f, 0f),
                new Vector3(0.08f, 0.16f, 7.96f),
                trimMat,
                false
            );

            CreateBox(
                "CrownNorth",
                parent,
                new Vector3(0f, 3.52f, 3.94f),
                new Vector3(7.96f, 0.16f, 0.14f),
                trimMat,
                false
            );
            CreateBox(
                "CrownSouth",
                parent,
                new Vector3(0f, 3.52f, -3.94f),
                new Vector3(7.96f, 0.16f, 0.14f),
                trimMat,
                false
            );
            CreateBox(
                "CrownEast",
                parent,
                new Vector3(3.94f, 3.52f, 0f),
                new Vector3(0.14f, 0.16f, 7.96f),
                trimMat,
                false
            );
            CreateBox(
                "CrownWest",
                parent,
                new Vector3(-3.94f, 3.52f, 0f),
                new Vector3(0.14f, 0.16f, 7.96f),
                trimMat,
                false
            );

            CreateBox(
                "ChairRailNorth",
                parent,
                new Vector3(0f, 1.12f, 3.94f),
                new Vector3(7.9f, 0.06f, 0.09f),
                trimMat,
                false
            );
            CreateBox(
                "ChairRailSouth",
                parent,
                new Vector3(0f, 1.12f, -3.94f),
                new Vector3(7.9f, 0.06f, 0.09f),
                trimMat,
                false
            );
            CreateBox(
                "ChairRailEast",
                parent,
                new Vector3(3.94f, 1.12f, 0f),
                new Vector3(0.09f, 0.06f, 7.9f),
                trimMat,
                false
            );
            CreateBox(
                "ChairRailWest",
                parent,
                new Vector3(-3.94f, 1.12f, 0f),
                new Vector3(0.09f, 0.06f, 7.9f),
                trimMat,
                false
            );

            // Recessed wainscoting decorative moldings along East & West walls.
            for (var p = -2.7f; p <= 2.71f; p += 1.35f)
            {
                CreateMeshObject(
                    "WainscotTrimN_" + p,
                    parent,
                    ProceduralMeshBuilder.GetBeveledBoxMesh(0.95f, 0.62f, 0.03f, 0.01f),
                    new Vector3(p, 0.60f, 3.93f),
                    Quaternion.identity,
                    trimMat,
                    false
                );
                CreateMeshObject(
                    "WainscotTrimS_" + p,
                    parent,
                    ProceduralMeshBuilder.GetBeveledBoxMesh(0.95f, 0.62f, 0.03f, 0.01f),
                    new Vector3(p, 0.60f, -3.93f),
                    Quaternion.identity,
                    trimMat,
                    false
                );
            }

            // Corner & mid-wall vertical wooden pilasters for architectural depth.
            float[] px = { -3.92f, -3.92f, 3.92f, 3.92f, -2.0f, 2.0f, -2.0f, 2.0f };
            float[] pz = { -3.92f, 3.92f, -3.92f, 3.92f, 3.92f, 3.92f, -3.92f, -3.92f };
            for (var i = 0; i < px.Length; i++)
            {
                CreateMeshObject(
                    "Pilaster_" + i,
                    parent,
                    ProceduralMeshBuilder.GetBeveledBoxMesh(0.22f, 3.55f, 0.16f, 0.02f),
                    new Vector3(px[i], 1.78f, pz[i]),
                    Quaternion.identity,
                    trimMat,
                    false
                );
            }

            // Ceiling rafters + cross-beams.
            for (var z = -2.4f; z <= 2.41f; z += 2.4f)
            {
                CreateMeshObject(
                    "Rafter_" + z,
                    parent,
                    ProceduralMeshBuilder.GetBeveledBoxMesh(8.0f, 0.24f, 0.26f, 0.03f),
                    new Vector3(0f, 3.45f, z),
                    Quaternion.identity,
                    trimMat,
                    false
                );
            }

            CreateMeshObject(
                "CrossBeamL",
                parent,
                ProceduralMeshBuilder.GetBeveledBoxMesh(0.22f, 0.20f, 8.0f, 0.025f),
                new Vector3(-2.0f, 3.47f, 0f),
                Quaternion.identity,
                trimMat,
                false
            );
            CreateMeshObject(
                "CrossBeamR",
                parent,
                ProceduralMeshBuilder.GetBeveledBoxMesh(0.22f, 0.20f, 8.0f, 0.025f),
                new Vector3(2.0f, 3.47f, 0f),
                Quaternion.identity,
                trimMat,
                false
            );
        }

        private void BuildDuelTable(Transform parent)
        {
            var woodTex = BonelliMaterialFactory.GetWoodTexture();
            var feltTex = BonelliMaterialFactory.GetFeltTexture();

            var woodMat = BonelliMaterialFactory.CreateTexturedInkedMaterial(
                woodTex,
                new Color(1.0f, 0.88f, 0.78f),
                new Vector2(2f, 1.5f),
                0.004f,
                0.15f,
                null,
                0.52f
            );
            var darkWoodMat = BonelliMaterialFactory.CreateTexturedInkedMaterial(
                woodTex,
                new Color(0.64f, 0.52f, 0.44f),
                new Vector2(1.5f, 1.5f),
                0.003f,
                0.18f,
                null,
                0.44f
            );
            var playmatMat = BonelliMaterialFactory.CreateTexturedInkedMaterial(
                feltTex,
                Color.white,
                new Vector2(1f, 1f),
                0.002f,
                0.08f,
                null,
                0.12f
            );
            var brassMat = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.90f, 0.70f, 0.26f),
                0.003f,
                0.08f,
                new Color(0.14f, 0.09f, 0.02f),
                0.85f
            );
            var cushionMat = BonelliMaterialFactory.CreateTexturedInkedMaterial(
                feltTex,
                new Color(0.86f, 0.28f, 0.24f),
                new Vector2(1f, 1f),
                0.003f,
                0.14f,
                null,
                0.16f
            );

            // Beveled walnut tabletop cleanly resting top face at Y = TableSurfaceY (0.78m).
            var tabletop = CreateMeshObject(
                "TableTop",
                parent,
                ProceduralMeshBuilder.GetBeveledBoxMesh(2.56f, 0.08f, 1.84f, 0.048f),
                new Vector3(0f, TableSurfaceY - 0.04f, 0f),
                Quaternion.identity,
                woodMat,
                false
            );
            var tableCol = tabletop.AddComponent<BoxCollider>();
            tableCol.size = new Vector3(2.56f, 0.08f, 1.84f);

            // Carved wooden apron rail beneath the tabletop.
            CreateMeshObject(
                "TableApron",
                parent,
                ProceduralMeshBuilder.GetBeveledBoxMesh(2.28f, 0.12f, 1.56f, 0.025f),
                new Vector3(0f, TableSurfaceY - 0.135f, 0f),
                Quaternion.identity,
                darkWoodMat,
                false
            );

            // Inlaid ornate woven baize playmat + gilded border trim + brass corner medallions.
            CreateMeshObject(
                "TablePlaymatTrim",
                parent,
                ProceduralMeshBuilder.GetBeveledBoxMesh(2.24f, 0.009f, 1.58f, 0.04f),
                new Vector3(0f, TableSurfaceY + 0.002f, 0f),
                Quaternion.identity,
                brassMat,
                false
            );
            CreateMeshObject(
                "TablePlaymat",
                parent,
                ProceduralMeshBuilder.GetBeveledBoxMesh(2.18f, 0.011f, 1.52f, 0.035f),
                new Vector3(0f, TableSurfaceY + 0.005f, 0f),
                Quaternion.identity,
                playmatMat,
                false
            );

            float[] mx = { -1.09f, 1.09f };
            float[] mz = { -0.76f, 0.76f };
            for (var i = 0; i < mx.Length; i++)
            {
                for (var j = 0; j < mz.Length; j++)
                {
                    CreateMeshObject(
                        "PlaymatCorner_" + i + "_" + j,
                        parent,
                        ProceduralMeshBuilder.GetCrystalMesh(0.030f, 0.014f),
                        new Vector3(mx[i], TableSurfaceY + 0.012f, mz[j]),
                        Quaternion.identity,
                        brassMat,
                        false
                    );
                }
            }

            // Carved card-tray rails along left and right edges of playmat.
            CreateMeshObject(
                "TableRailL",
                parent,
                ProceduralMeshBuilder.GetBeveledBoxMesh(0.04f, 0.026f, 1.58f, 0.01f),
                new Vector3(-1.17f, TableSurfaceY + 0.012f, 0f),
                Quaternion.identity,
                darkWoodMat,
                false
            );
            CreateMeshObject(
                "TableRailR",
                parent,
                ProceduralMeshBuilder.GetBeveledBoxMesh(0.04f, 0.026f, 1.58f, 0.01f),
                new Vector3(1.17f, TableSurfaceY + 0.012f, 0f),
                Quaternion.identity,
                darkWoodMat,
                false
            );

            // 4 ornate lathe-turned wooden baluster legs.
            var legMesh = ProceduralMeshBuilder.GetTableLegMesh();
            float[] lx = { -1.04f, 1.04f };
            float[] lz = { -0.70f, 0.70f };
            for (var ix = 0; ix < lx.Length; ix++)
            {
                for (var iz = 0; iz < lz.Length; iz++)
                {
                    var leg = CreateMeshObject(
                        "TableLeg_" + ix + "_" + iz,
                        parent,
                        legMesh,
                        new Vector3(lx[ix], 0f, lz[iz]),
                        Quaternion.identity,
                        darkWoodMat,
                        false
                    );
                    var col = leg.AddComponent<BoxCollider>();
                    col.center = new Vector3(0f, 0.36f, 0f);
                    col.size = new Vector3(0.14f, 0.72f, 0.14f);
                }
            }

            // Sculpted cushioned player and opponent chairs.
            BuildChair(
                parent,
                "PlayerChair",
                new Vector3(0f, 0f, -1.32f),
                0f,
                darkWoodMat,
                cushionMat,
                brassMat
            );
            BuildChair(
                parent,
                "OppChair",
                new Vector3(0f, 0f, 1.32f),
                180f,
                darkWoodMat,
                cushionMat,
                brassMat
            );

            // Inscryption-inspired lathe-domed brass turn bell on right side of table.
            var bellRoot = new GameObject("TurnBell");
            bellRoot.transform.SetParent(parent, false);
            bellRoot.transform.position = new Vector3(1.13f, TableSurfaceY + 0.012f, -0.06f);
            bellRoot.AddComponent<TableBellInteractable>();

            CreateMeshObject(
                "BellBase",
                bellRoot.transform,
                ProceduralMeshBuilder.GetChamferedTileMesh(0.16f, 0.16f, 0.018f, 0.03f),
                new Vector3(0f, 0.009f, 0f),
                Quaternion.identity,
                BonelliMaterialFactory.CreateInkedMaterial(
                    BonelliMaterialFactory.InkBlack,
                    0.002f,
                    0.08f,
                    null,
                    0.60f
                ),
                false
            );
            CreateMeshObject(
                "BellDome",
                bellRoot.transform,
                ProceduralMeshBuilder.GetBrassBellMesh(),
                new Vector3(0f, 0.014f, 0f),
                Quaternion.identity,
                brassMat,
                false
            );

            var hitCol = bellRoot.AddComponent<BoxCollider>();
            hitCol.center = new Vector3(0f, 0.055f, 0f);
            hitCol.size = new Vector3(0.18f, 0.14f, 0.18f);
            BellObject = bellRoot;

            // Gilded brass hourglass on left edge of table.
            var hourglass = new GameObject("TableHourglass").transform;
            hourglass.SetParent(parent, false);
            hourglass.position = new Vector3(-1.13f, TableSurfaceY + 0.012f, 0.06f);
            var glassMat = BonelliMaterialFactory.CreateTranslucentBeamMaterial(
                new Color(0.84f, 0.94f, 1.0f, 0.36f)
            );
            var sandMat = BonelliMaterialFactory.CreateEmissiveMaterial(
                new Color(0.96f, 0.78f, 0.32f),
                1.25f
            );
            CreateMeshObject(
                "HourglassBase",
                hourglass,
                ProceduralMeshBuilder.GetChamferedTileMesh(0.088f, 0.088f, 0.014f, 0.02f),
                new Vector3(0f, 0.007f, 0f),
                Quaternion.identity,
                brassMat,
                false
            );
            CreateMeshObject(
                "HourglassCap",
                hourglass,
                ProceduralMeshBuilder.GetChamferedTileMesh(0.088f, 0.088f, 0.014f, 0.02f),
                new Vector3(0f, 0.165f, 0f),
                Quaternion.identity,
                brassMat,
                false
            );
            CreateMeshObject(
                "HourglassGlass",
                hourglass,
                ProceduralMeshBuilder.GetCrystalMesh(0.032f, 0.145f),
                new Vector3(0f, 0.086f, 0f),
                Quaternion.identity,
                glassMat,
                false
            );
            CreateMeshObject(
                "HourglassSand",
                hourglass,
                ProceduralMeshBuilder.GetCrystalMesh(0.021f, 0.052f),
                new Vector3(0f, 0.042f, 0f),
                Quaternion.identity,
                sandMat,
                false
            );
            for (var s = 0; s < 3; s++)
            {
                var ang = s * Mathf.PI * 2f / 3f;
                CreateMeshObject(
                    "HourglassStrut_" + s,
                    hourglass,
                    ProceduralMeshBuilder.GetBeveledBoxMesh(0.009f, 0.16f, 0.009f, 0.002f),
                    new Vector3(Mathf.Cos(ang) * 0.034f, 0.086f, Mathf.Sin(ang) * 0.034f),
                    Quaternion.identity,
                    brassMat,
                    false
                );
            }
        }

        private static void BuildChair(
            Transform parent,
            string name,
            Vector3 pos,
            float yaw,
            Material woodMat,
            Material cushionMat,
            Material brassMat
        )
        {
            var chair = new GameObject(name).transform;
            chair.SetParent(parent, false);
            chair.position = pos;
            chair.rotation = Quaternion.Euler(0f, yaw, 0f);

            var legMesh = ProceduralMeshBuilder.GetTableLegMesh();
            float[] cx = { -0.22f, 0.22f };
            float[] cz = { -0.20f, 0.20f };
            for (var i = 0; i < cx.Length; i++)
            {
                for (var j = 0; j < cz.Length; j++)
                {
                    var leg = CreateMeshObject(
                        "Leg_" + i + "_" + j,
                        chair,
                        legMesh,
                        new Vector3(cx[i], 0f, cz[j]),
                        Quaternion.identity,
                        woodMat,
                        false
                    );
                    leg.transform.localScale = new Vector3(0.55f, 0.60f, 0.55f);
                }
            }

            var seat = CreateMeshObject(
                "SeatFrame",
                chair,
                ProceduralMeshBuilder.GetBeveledBoxMesh(0.56f, 0.055f, 0.50f, 0.025f),
                new Vector3(0f, 0.43f, 0f),
                Quaternion.identity,
                woodMat,
                false
            );
            var seatCol = seat.AddComponent<BoxCollider>();
            seatCol.size = new Vector3(0.56f, 0.06f, 0.50f);

            CreateMeshObject(
                "SeatCushion",
                chair,
                ProceduralMeshBuilder.GetBeveledBoxMesh(0.48f, 0.045f, 0.42f, 0.03f),
                new Vector3(0f, 0.47f, 0f),
                Quaternion.identity,
                cushionMat,
                false
            );

            CreateMeshObject(
                "BackFrame",
                chair,
                ProceduralMeshBuilder.GetBeveledBoxMesh(0.54f, 0.64f, 0.055f, 0.03f),
                new Vector3(0f, 0.78f, -0.23f),
                Quaternion.identity,
                woodMat,
                false
            );
            CreateMeshObject(
                "BackCushion",
                chair,
                ProceduralMeshBuilder.GetBeveledBoxMesh(0.42f, 0.48f, 0.045f, 0.03f),
                new Vector3(0f, 0.79f, -0.205f),
                Quaternion.identity,
                cushionMat,
                false
            );
            CreateMeshObject(
                "BackFinialL",
                chair,
                ProceduralMeshBuilder.GetCrystalMesh(0.026f, 0.075f),
                new Vector3(-0.23f, 1.13f, -0.23f),
                Quaternion.identity,
                brassMat,
                false
            );
            CreateMeshObject(
                "BackFinialR",
                chair,
                ProceduralMeshBuilder.GetCrystalMesh(0.026f, 0.075f),
                new Vector3(0.23f, 1.13f, -0.23f),
                Quaternion.identity,
                brassMat,
                false
            );
        }

        private void BuildOpponentSilhouette(Transform parent)
        {
            var cloakMat = BonelliMaterialFactory.CreateTexturedInkedMaterial(
                BonelliMaterialFactory.GetFeltTexture(),
                new Color(0.20f, 0.21f, 0.28f),
                new Vector2(2f, 2f),
                0.008f,
                0.28f,
                null,
                0.15f
            );
            var trimMat = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.76f, 0.58f, 0.22f),
                0.004f,
                0.12f,
                null,
                0.78f
            );
            var eyeMat = BonelliMaterialFactory.CreateEmissiveMaterial(
                new Color(1.0f, 0.74f, 0.28f),
                2.8f
            );

            var oppRoot = new GameObject("OpponentSilhouette");
            oppRoot.transform.SetParent(parent, false);
            oppRoot.transform.position = new Vector3(0f, 0.62f, 1.32f);

            var cloak = CreateMeshObject(
                "OpponentCloak",
                oppRoot.transform,
                ProceduralMeshBuilder.GetCloakBodyMesh(),
                Vector3.zero,
                Quaternion.identity,
                cloakMat,
                false
            );
            cloak.transform.localScale = new Vector3(1.12f, 1.08f, 0.85f);

            CreateMeshObject(
                "CloakClasp",
                oppRoot.transform,
                ProceduralMeshBuilder.GetCrystalMesh(0.032f, 0.068f),
                new Vector3(0f, 0.56f, -0.15f),
                Quaternion.identity,
                trimMat,
                false
            );

            var headPivot = new GameObject("OpponentHead");
            headPivot.transform.SetParent(oppRoot.transform, false);
            headPivot.transform.localPosition = new Vector3(0f, 0.72f, -0.02f);
            headPivot.AddComponent<OpponentIdleMotion>();

            CreateMeshObject(
                "OpponentCowl",
                headPivot.transform,
                ProceduralMeshBuilder.GetCowlHeadMesh(),
                Vector3.zero,
                Quaternion.identity,
                cloakMat,
                false
            );

            var leftEye = CreateMeshObject(
                "LeftEye",
                headPivot.transform,
                ProceduralMeshBuilder.GetCrystalMesh(0.016f, 0.022f),
                new Vector3(-0.055f, 0.02f, -0.145f),
                Quaternion.Euler(0f, 0f, 90f),
                eyeMat,
                false
            );
            leftEye.transform.localScale = new Vector3(0.9f, 1.2f, 0.5f);

            var rightEye = CreateMeshObject(
                "RightEye",
                headPivot.transform,
                ProceduralMeshBuilder.GetCrystalMesh(0.016f, 0.022f),
                new Vector3(0.055f, 0.02f, -0.145f),
                Quaternion.Euler(0f, 0f, 90f),
                eyeMat,
                false
            );
            rightEye.transform.localScale = new Vector3(0.9f, 1.2f, 0.5f);

            OpponentHeadTransform = headPivot.transform;
        }

        private void BuildPendantLamp(Transform parent)
        {
            var cordMat = BonelliMaterialFactory.CreateInkedMaterial(
                BonelliMaterialFactory.InkBlack,
                0f,
                0f
            );
            var shadeMat = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.12f, 0.24f, 0.19f),
                0.005f,
                0.15f,
                null,
                0.55f
            );
            var brassMat = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.86f, 0.66f, 0.22f),
                0.003f,
                0.1f,
                null,
                0.85f
            );
            var bulbMat = BonelliMaterialFactory.CreateEmissiveMaterial(
                new Color(1.0f, 0.85f, 0.56f),
                3.0f
            );

            CreateBox(
                "LampCord",
                parent,
                new Vector3(0f, 2.98f, 0f),
                new Vector3(0.02f, 1.32f, 0.02f),
                cordMat,
                false
            );

            var shade = CreateMeshObject(
                "LampShade",
                parent,
                ProceduralMeshBuilder.GetLampshadeMesh(),
                new Vector3(0f, 2.18f, 0f),
                Quaternion.identity,
                shadeMat,
                false
            );
            shade.transform.localScale = Vector3.one * 1.15f;

            CreateMeshObject(
                "LampSocket",
                parent,
                ProceduralMeshBuilder.GetChamferedTileMesh(0.09f, 0.09f, 0.08f, 0.02f),
                new Vector3(0f, 2.46f, 0f),
                Quaternion.identity,
                brassMat,
                false
            );

            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulb.name = "LampBulb";
            bulb.transform.SetParent(parent, false);
            bulb.transform.position = new Vector3(0f, 2.19f, 0f);
            bulb.transform.localScale = new Vector3(0.10f, 0.11f, 0.10f);
            bulb.GetComponent<Renderer>().material = bulbMat;
            Object.Destroy(bulb.GetComponent<Collider>());

            // Dramatic Inscryption-style overhead SpotLight focused squarely on the duel table.
            var spotGo = new GameObject("TableLampSpot");
            spotGo.transform.SetParent(parent, false);
            spotGo.transform.position = new Vector3(0f, 2.15f, 0f);
            spotGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var spot = spotGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1.0f, 0.84f, 0.56f);
            spot.range = 10.0f;
            spot.spotAngle = 74f;
            spot.innerSpotAngle = 42f;
            spot.intensity = 9.5f;
            spot.shadows = LightShadows.Soft;

            // Softer warm ambient fill so room corners retain readable Bonelli detail.
            var fillGo = new GameObject("TablePendantFill");
            fillGo.transform.SetParent(parent, false);
            fillGo.transform.position = new Vector3(0f, 2.02f, 0f);
            var pointLight = fillGo.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.color = new Color(1.0f, 0.78f, 0.50f);
            pointLight.range = 11.5f;
            pointLight.intensity = 2.4f;
            pointLight.shadows = LightShadows.None;

            CreateAmbientDustParticles(parent, new Vector3(0f, 1.55f, 0f));
        }

        private void BuildRoomProps(Transform parent)
        {
            var woodTex = BonelliMaterialFactory.GetWoodTexture();
            var woodMat = BonelliMaterialFactory.CreateTexturedInkedMaterial(
                woodTex,
                new Color(0.84f, 0.74f, 0.64f),
                new Vector2(1.5f, 1.5f),
                0.004f,
                0.16f,
                null,
                0.42f
            );
            var darkWoodMat = BonelliMaterialFactory.CreateTexturedInkedMaterial(
                woodTex,
                new Color(0.54f, 0.44f, 0.36f),
                new Vector2(1.5f, 1.5f),
                0.004f,
                0.20f,
                null,
                0.38f
            );
            var brassMat = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.88f, 0.68f, 0.24f),
                0.003f,
                0.10f,
                null,
                0.85f
            );
            var corkMat = BonelliMaterialFactory.CreateTexturedInkedMaterial(
                BonelliMaterialFactory.GetPlasterTexture(),
                new Color(1.36f, 1.00f, 0.62f),
                new Vector2(2f, 1.2f),
                0.003f,
                0.12f,
                null,
                0.10f
            );
            var yarnMat = BonelliMaterialFactory.CreateEmissiveMaterial(
                new Color(0.84f, 0.16f, 0.14f),
                1.2f
            );

            // Tall beveled bookshelf with horizontal shelves & brass bookends (back-left).
            var shelfFrame = CreateMeshObject(
                "BookshelfFrame",
                parent,
                ProceduralMeshBuilder.GetBeveledBoxMesh(1.66f, 2.38f, 0.46f, 0.03f),
                new Vector3(-2.75f, 1.19f, 3.68f),
                Quaternion.identity,
                darkWoodMat,
                false
            );
            var shelfCol = shelfFrame.AddComponent<BoxCollider>();
            shelfCol.size = new Vector3(1.66f, 2.38f, 0.46f);

            for (var s = 0; s < 4; s++)
            {
                CreateMeshObject(
                    "ShelfPlank_" + s,
                    parent,
                    ProceduralMeshBuilder.GetBeveledBoxMesh(1.74f, 0.055f, 0.50f, 0.015f),
                    new Vector3(-2.75f, 0.52f + s * 0.62f, 3.60f),
                    Quaternion.identity,
                    woodMat,
                    false
                );
            }

            Color[] bookColors =
            {
                new Color(0.82f, 0.24f, 0.20f),
                new Color(0.20f, 0.44f, 0.80f),
                new Color(0.88f, 0.68f, 0.20f),
                new Color(0.22f, 0.54f, 0.36f),
                new Color(0.54f, 0.28f, 0.66f),
            };
            for (var row = 0; row < 3; row++)
            {
                for (var b = 0; b < 6; b++)
                {
                    var h = 0.30f + ((row * 3 + b) % 3) * 0.045f;
                    var bookMat = BonelliMaterialFactory.CreateInkedMaterial(
                        bookColors[(row * 2 + b) % bookColors.Length],
                        0.002f,
                        0.12f,
                        null,
                        0.28f
                    );
                    CreateMeshObject(
                        "Book_" + row + "_" + b,
                        parent,
                        ProceduralMeshBuilder.GetBeveledBoxMesh(0.11f, h, 0.24f, 0.012f),
                        new Vector3(-3.32f + b * 0.22f, 0.56f + row * 0.62f + h * 0.5f, 3.44f),
                        Quaternion.Euler(0f, 0f, b == 5 ? -14f : (b == 2 ? 4f : 0f)),
                        bookMat,
                        false
                    );
                }

                CreateMeshObject(
                    "Bookend_" + row,
                    parent,
                    ProceduralMeshBuilder.GetCrystalMesh(0.032f, 0.12f),
                    new Vector3(-2.06f, 0.62f + row * 0.62f, 3.44f),
                    Quaternion.identity,
                    brassMat,
                    false
                );
            }

            // Side drafting table with flickering candlestick, ink bottle, and antique chest (back-right).
            CreateMeshObject(
                "SideTableTop",
                parent,
                ProceduralMeshBuilder.GetBeveledBoxMesh(1.26f, 0.06f, 0.64f, 0.025f),
                new Vector3(2.85f, 0.82f, 3.15f),
                Quaternion.identity,
                woodMat,
                false
            );
            float[] sx = { 2.34f, 3.36f };
            float[] sz = { 2.92f, 3.38f };
            for (var i = 0; i < sx.Length; i++)
            {
                for (var j = 0; j < sz.Length; j++)
                {
                    CreateMeshObject(
                        "SideLeg_" + i + "_" + j,
                        parent,
                        ProceduralMeshBuilder.GetTableLegMesh(),
                        new Vector3(sx[i], 0f, sz[j]),
                        Quaternion.identity,
                        darkWoodMat,
                        false
                    ).transform.localScale = new Vector3(0.55f, 1.12f, 0.55f);
                }
            }

            CreateMeshObject(
                "BrassCandlestick",
                parent,
                ProceduralMeshBuilder.GetCandlestickMesh(),
                new Vector3(2.50f, 0.85f, 3.06f),
                Quaternion.identity,
                brassMat,
                false
            );
            CreateMeshObject(
                "CandleFlame",
                parent,
                ProceduralMeshBuilder.GetCrystalMesh(0.017f, 0.052f),
                new Vector3(2.50f, 1.078f, 3.06f),
                Quaternion.identity,
                BonelliMaterialFactory.CreateEmissiveMaterial(new Color(1.0f, 0.72f, 0.22f), 3.1f),
                false
            );
            var candleLightGo = new GameObject("CandlePointLight");
            candleLightGo.transform.SetParent(parent, false);
            candleLightGo.transform.position = new Vector3(2.50f, 1.14f, 3.06f);
            var candleLight = candleLightGo.AddComponent<Light>();
            candleLight.type = LightType.Point;
            candleLight.color = new Color(1.0f, 0.68f, 0.30f);
            candleLight.range = 4.2f;
            candleLight.intensity = 1.9f;
            candleLightGo.AddComponent<CandleFlickerLight>();

            var inkBottle = CreateMeshObject(
                "InkBottle",
                parent,
                ProceduralMeshBuilder.GetBottleMesh(),
                new Vector3(2.86f, 0.85f, 3.06f),
                Quaternion.identity,
                BonelliMaterialFactory.CreateInkedMaterial(
                    new Color(0.14f, 0.24f, 0.48f),
                    0.003f,
                    0.1f,
                    null,
                    0.82f
                ),
                false
            );
            inkBottle.transform.localScale = Vector3.one * 1.18f;

            // Brass armillary/globe sculpture next to ink bottle.
            CreateMeshObject(
                "BrassGlobeBase",
                parent,
                ProceduralMeshBuilder.GetChamferedTileMesh(0.14f, 0.14f, 0.03f, 0.03f),
                new Vector3(3.22f, 0.865f, 3.14f),
                Quaternion.identity,
                brassMat,
                false
            );
            var globe = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            globe.name = "BrassGlobeSphere";
            globe.transform.SetParent(parent, false);
            globe.transform.position = new Vector3(3.22f, 1.02f, 3.14f);
            globe.transform.localScale = Vector3.one * 0.22f;
            globe.GetComponent<Renderer>().material = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.24f, 0.36f, 0.44f),
                0.003f,
                0.15f,
                null,
                0.68f
            );
            Object.Destroy(globe.GetComponent<Collider>());

            // Antique leather deck chest on the floor near East wall.
            var chest = CreateMeshObject(
                "AntiqueDeckChest",
                parent,
                ProceduralMeshBuilder.GetBeveledBoxMesh(0.76f, 0.42f, 0.46f, 0.035f),
                new Vector3(3.15f, 0.21f, 1.55f),
                Quaternion.Euler(0f, -22f, 0f),
                darkWoodMat,
                false
            );
            chest.AddComponent<BoxCollider>().size = new Vector3(0.76f, 0.42f, 0.46f);
            CreateMeshObject(
                "ChestStrap",
                chest.transform,
                ProceduralMeshBuilder.GetBeveledBoxMesh(0.78f, 0.055f, 0.48f, 0.01f),
                new Vector3(0f, 0.08f, 0f),
                Quaternion.identity,
                brassMat,
                false
            );

            // Specimen pedestal displaying a hovering faceted Cristallo di Realtà!
            CreateMeshObject(
                "CrystalPedestal",
                parent,
                ProceduralMeshBuilder.GetChamferedTileMesh(0.46f, 0.46f, 0.96f, 0.06f),
                new Vector3(3.15f, 0.48f, -2.15f),
                Quaternion.identity,
                darkWoodMat,
                false
            );
            var specimenCrystal = CreateMeshObject(
                "RealityCrystalSpecimen",
                parent,
                ProceduralMeshBuilder.GetCrystalMesh(0.14f, 0.36f),
                new Vector3(3.15f, 1.24f, -2.15f),
                Quaternion.identity,
                BonelliMaterialFactory.CreateEmissiveMaterial(new Color(0.28f, 0.86f, 1.0f), 2.2f),
                false
            );
            specimenCrystal.AddComponent<CrystalSpinMotion>();

            var crystalLightGo = new GameObject("CrystalSpecimenLight");
            crystalLightGo.transform.SetParent(parent, false);
            crystalLightGo.transform.position = new Vector3(3.15f, 1.28f, -2.15f);
            var crystalLight = crystalLightGo.AddComponent<Light>();
            crystalLight.type = LightType.Point;
            crystalLight.color = new Color(0.32f, 0.85f, 1.0f);
            crystalLight.range = 4.8f;
            crystalLight.intensity = 2.2f;

            // Secret evidence corkboard on East wall with AI Bonelli card miniatures + crimson yarn!
            CreateMeshObject(
                "CorkboardFrame",
                parent,
                ProceduralMeshBuilder.GetBeveledBoxMesh(0.08f, 1.32f, 2.04f, 0.02f),
                new Vector3(3.92f, 1.72f, 0.0f),
                Quaternion.identity,
                darkWoodMat,
                false
            );
            CreateBox(
                "CorkboardSurface",
                parent,
                new Vector3(3.87f, 1.72f, 0.0f),
                new Vector3(0.04f, 1.18f, 1.90f),
                corkMat,
                false
            );

            BuildWallArtFrame(
                parent,
                "Evidence_Scout",
                new Vector3(3.82f, 1.94f, -0.52f),
                Quaternion.Euler(0f, 90f, -5f),
                0.38f,
                "CardArt/vp_orbital_scout.png",
                darkWoodMat
            );
            BuildWallArtFrame(
                parent,
                "Evidence_Sleuth",
                new Vector3(3.82f, 1.50f, 0.04f),
                Quaternion.Euler(0f, 90f, 4f),
                0.38f,
                "CardArt/nc_alley_sleuth.png",
                darkWoodMat
            );
            BuildWallArtFrame(
                parent,
                "Evidence_Warden",
                new Vector3(3.82f, 1.88f, 0.56f),
                Quaternion.Euler(0f, 90f, 6f),
                0.38f,
                "CardArt/nc_clockwork_warden.png",
                darkWoodMat
            );

            // Red investigation yarn lines connecting the evidence photos.
            CreateYarnLine(
                parent,
                "Yarn1",
                new Vector3(3.80f, 1.98f, -0.52f),
                new Vector3(3.80f, 1.58f, 0.04f),
                yarnMat
            );
            CreateYarnLine(
                parent,
                "Yarn2",
                new Vector3(3.80f, 1.58f, 0.04f),
                new Vector3(3.80f, 1.94f, 0.56f),
                yarnMat
            );
            CreateYarnLine(
                parent,
                "Yarn3",
                new Vector3(3.80f, 1.98f, -0.52f),
                new Vector3(3.80f, 1.94f, 0.56f),
                yarnMat
            );

            // Framed Bonelli AI gallery posters on South wall (ALL high-res AI paintings!).
            BuildWallArtFrame(
                parent,
                "Poster_Lancer",
                new Vector3(-1.35f, 1.88f, -3.93f),
                Quaternion.Euler(0f, 180f, 0f),
                0.86f,
                "CardArt/vp_solar_lancer.png",
                darkWoodMat
            );
            BuildWallArtFrame(
                parent,
                "Poster_Spectre",
                new Vector3(0f, 1.95f, -3.93f),
                Quaternion.Euler(0f, 180f, 0f),
                0.94f,
                "CardArt/nc_eclipse_duelist.png",
                darkWoodMat
            );
            BuildWallArtFrame(
                parent,
                "Poster_Nova",
                new Vector3(1.35f, 1.88f, -3.93f),
                Quaternion.Euler(0f, 180f, 0f),
                0.86f,
                "CardArt/vp_nova_sovereign.png",
                darkWoodMat
            );

            // Two additional framed AI paintings on North wall framing the hideout door!
            BuildWallArtFrame(
                parent,
                "Poster_Paragon",
                new Vector3(-0.78f, 1.92f, 3.93f),
                Quaternion.identity,
                0.76f,
                "CardArt/nc_solar_paragon.png",
                darkWoodMat
            );
            BuildWallArtFrame(
                parent,
                "Poster_Aegis",
                new Vector3(2.38f, 1.92f, 3.93f),
                Quaternion.identity,
                0.76f,
                "CardArt/vp_aegis_commander.png",
                darkWoodMat
            );

            // Mullioned rain-night moonlight window on West wall + translucent volumetric beam.
            var windowGlow = BonelliMaterialFactory.CreateEmissiveMaterial(
                new Color(0.32f, 0.48f, 0.86f),
                1.3f
            );
            CreateMeshObject(
                "MoonWindowFrame",
                parent,
                ProceduralMeshBuilder.GetBeveledBoxMesh(0.08f, 1.24f, 1.48f, 0.02f),
                new Vector3(-3.94f, 2.25f, 0.2f),
                Quaternion.identity,
                darkWoodMat,
                false
            );
            CreateBox(
                "MoonWindowPane",
                parent,
                new Vector3(-3.91f, 2.25f, 0.2f),
                new Vector3(0.04f, 1.06f, 1.28f),
                windowGlow,
                false
            );
            // Cross mullions dividing window into classic Italian loft panes.
            CreateBox(
                "WindowMullionV",
                parent,
                new Vector3(-3.88f, 2.25f, 0.2f),
                new Vector3(0.05f, 1.12f, 0.06f),
                darkWoodMat,
                false
            );
            CreateBox(
                "WindowMullionH",
                parent,
                new Vector3(-3.88f, 2.25f, 0.2f),
                new Vector3(0.05f, 0.06f, 1.34f),
                darkWoodMat,
                false
            );

            var moonSpotGo = new GameObject("MoonlightSpot");
            moonSpotGo.transform.SetParent(parent, false);
            moonSpotGo.transform.position = new Vector3(-3.72f, 2.25f, 0.2f);
            moonSpotGo.transform.rotation = Quaternion.Euler(28f, 90f, 0f);
            var moonSpot = moonSpotGo.AddComponent<Light>();
            moonSpot.type = LightType.Spot;
            moonSpot.color = new Color(0.46f, 0.66f, 1.0f);
            moonSpot.range = 8.5f;
            moonSpot.spotAngle = 62f;
            moonSpot.innerSpotAngle = 28f;
            moonSpot.intensity = 4.5f;
            moonSpot.shadows = LightShadows.None;

            // Soft volumetric-style moonlight shaft slab slanting into the room.
            var beamMat = BonelliMaterialFactory.CreateTranslucentBeamMaterial(
                new Color(0.44f, 0.64f, 1.0f, 0.055f)
            );
            var shaft = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shaft.name = "MoonlightShaft";
            shaft.transform.SetParent(parent, false);
            shaft.transform.position = new Vector3(-2.3f, 1.48f, 0.2f);
            shaft.transform.rotation = Quaternion.Euler(0f, 0f, 26f);
            shaft.transform.localScale = new Vector3(3.2f, 0.92f, 1.12f);
            shaft.GetComponent<Renderer>().material = beamMat;
            Object.Destroy(shaft.GetComponent<Collider>());

            // Heavy framed hideout door on North wall with brass handle and trim panels.
            var door = CreateMeshObject(
                "HideoutDoor",
                parent,
                ProceduralMeshBuilder.GetBeveledBoxMesh(1.18f, 2.34f, 0.10f, 0.025f),
                new Vector3(0.95f, 1.17f, 3.92f),
                Quaternion.identity,
                darkWoodMat,
                false
            );
            door.AddComponent<BoxCollider>().size = new Vector3(1.18f, 2.34f, 0.10f);
            CreateMeshObject(
                "DoorHandle",
                parent,
                ProceduralMeshBuilder.GetCrystalMesh(0.036f, 0.075f),
                new Vector3(0.54f, 1.08f, 3.83f),
                Quaternion.identity,
                brassMat,
                false
            );
            CreateMeshObject(
                "DoorPanelTop",
                parent,
                ProceduralMeshBuilder.GetBeveledBoxMesh(0.84f, 0.80f, 0.04f, 0.01f),
                new Vector3(0.95f, 1.70f, 3.86f),
                Quaternion.identity,
                woodMat,
                false
            );
            CreateMeshObject(
                "DoorPanelBot",
                parent,
                ProceduralMeshBuilder.GetBeveledBoxMesh(0.84f, 0.80f, 0.04f, 0.01f),
                new Vector3(0.95f, 0.66f, 3.86f),
                Quaternion.identity,
                woodMat,
                false
            );
        }

        private static void BuildWallArtFrame(
            Transform parent,
            string name,
            Vector3 pos,
            Quaternion rot,
            float size,
            string streamingRelativePath,
            Material frameMat
        )
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;
            root.rotation = rot;

            CreateMeshObject(
                "Frame",
                root,
                ProceduralMeshBuilder.GetBeveledBoxMesh(size, size, 0.048f, 0.015f),
                Vector3.zero,
                Quaternion.identity,
                frameMat,
                false
            );

            var artTex = BonelliMaterialFactory.LoadStreamingTexture(
                streamingRelativePath,
                false,
                true
            );
            if (artTex != null)
            {
                var artQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                artQuad.name = "ArtPrint";
                artQuad.transform.SetParent(root, false);
                artQuad.transform.localPosition = new Vector3(0f, 0f, -0.028f);
                artQuad.transform.localRotation = Quaternion.identity;
                artQuad.transform.localScale = new Vector3(size * 0.84f, size * 0.84f, 1f);
                artQuad.GetComponent<Renderer>().material =
                    BonelliMaterialFactory.CreateCardFaceMaterial(artTex);
                Object.Destroy(artQuad.GetComponent<Collider>());
            }
        }

        private static void CreateYarnLine(
            Transform parent,
            string name,
            Vector3 from,
            Vector3 to,
            Material mat
        )
        {
            var mid = (from + to) * 0.5f;
            var delta = to - from;
            var dist = delta.magnitude;
            var line = GameObject.CreatePrimitive(PrimitiveType.Cube);
            line.name = name;
            line.transform.SetParent(parent, false);
            line.transform.position = mid;
            line.transform.rotation = Quaternion.LookRotation(delta.normalized, Vector3.right);
            line.transform.localScale = new Vector3(0.012f, 0.012f, dist);
            line.GetComponent<Renderer>().material = mat;
            Object.Destroy(line.GetComponent<Collider>());
        }

        private static void CreateAmbientDustParticles(Transform parent, Vector3 pos)
        {
            var go = new GameObject("HideoutDustMotes");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.0f, 7.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.06f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.022f);
            main.startColor = new Color(1.0f, 0.88f, 0.62f, 0.44f);
            main.maxParticles = 44;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 7f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(3.0f, 1.4f, 2.4f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = BonelliMaterialFactory.CreateEmissiveMaterial(
                new Color(1.0f, 0.86f, 0.56f),
                1.5f
            );
        }

        private static GameObject CreateMeshObject(
            string name,
            Transform parent,
            Mesh mesh,
            Vector3 position,
            Quaternion rotation,
            Material material,
            bool keepCollider
        )
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.material = material;
            if (keepCollider)
            {
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
            }

            return go;
        }

        private static GameObject CreateBox(
            string name,
            Transform parent,
            Vector3 position,
            Vector3 scale,
            Material material,
            bool keepCollider
        )
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material = material;
            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null)
                {
                    Object.Destroy(col);
                }
            }

            return go;
        }
    }
}
