using Realities.Unity.Visuals;
using UnityEngine;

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

    public sealed class SecretHideoutBuilder : MonoBehaviour
    {
        public const float TableSurfaceY = 0.78f;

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
            SeatedCameraPosition = new Vector3(0f, 1.56f, -1.24f);
            SeatedCameraLookTarget = new Vector3(0f, 0.82f, 0.06f);
            StandingSpawnPosition = new Vector3(0f, 0f, -2.05f);

            var root = new GameObject("HideoutRoomRoot").transform;
            root.SetParent(transform, false);

            ConfigureAtmosphere();
            BuildRoomShell(root);
            BuildDuelTable(root);
            BuildOpponentSilhouette(root);
            BuildPendantLamp(root);
            BuildRoomProps(root);
        }

        private void ConfigureAtmosphere()
        {
            var existingLights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (var i = 0; i < existingLights.Length; i++)
            {
                if (existingLights[i].type == LightType.Directional)
                {
                    existingLights[i].intensity = 0.14f;
                    existingLights[i].color = new Color(0.50f, 0.56f, 0.72f);
                }
            }

            RenderSettings.ambientLight = new Color(0.18f, 0.18f, 0.24f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.05f, 0.05f, 0.08f);
            RenderSettings.fogDensity = 0.055f;

            var mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                mainCam.backgroundColor = new Color(0.04f, 0.04f, 0.07f);
            }
        }

        private void BuildRoomShell(Transform parent)
        {
            var woodTex = BonelliMaterialFactory.GetWoodTexture();
            var plasterTex = BonelliMaterialFactory.GetPlasterTexture();
            var feltTex = BonelliMaterialFactory.GetFeltTexture();

            var floorMat = BonelliMaterialFactory.CreateTexturedInkedMaterial(
                woodTex,
                new Color(0.84f, 0.74f, 0.66f),
                new Vector2(3.5f, 3.5f),
                0f,
                0.16f
            );
            var wallMat = BonelliMaterialFactory.CreateTexturedInkedMaterial(
                plasterTex,
                new Color(0.92f, 0.86f, 0.80f),
                new Vector2(3f, 1.6f),
                0f,
                0.18f
            );
            var wainscotMat = BonelliMaterialFactory.CreateTexturedInkedMaterial(
                woodTex,
                new Color(0.62f, 0.52f, 0.44f),
                new Vector2(4f, 1f),
                0f,
                0.16f
            );
            var trimMat = BonelliMaterialFactory.CreateTexturedInkedMaterial(
                woodTex,
                new Color(0.46f, 0.36f, 0.28f),
                new Vector2(2f, 0.5f),
                0.002f,
                0.12f
            );
            var ceilingMat = BonelliMaterialFactory.CreateTexturedInkedMaterial(
                plasterTex,
                new Color(0.48f, 0.44f, 0.42f),
                new Vector2(3f, 3f),
                0f,
                0.22f
            );
            var rugMat = BonelliMaterialFactory.CreateTexturedInkedMaterial(
                feltTex,
                new Color(1.0f, 0.44f, 0.36f),
                new Vector2(2.4f, 1.8f),
                0.002f,
                0.10f
            );

            // 8m x 8m x 3.6m enclosed secret hideout shell (outline 0 so walls never turn dark).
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

            // Woven vintage rug centered beneath the duel table.
            CreateMeshObject(
                "HideoutRug",
                parent,
                ProceduralMeshBuilder.GetBeveledBoxMesh(3.8f, 0.014f, 3.2f, 0.06f),
                new Vector3(0f, 0.007f, 0f),
                Quaternion.identity,
                rugMat,
                false
            );
            CreateMeshObject(
                "HideoutRugBorder",
                parent,
                ProceduralMeshBuilder.GetBeveledBoxMesh(3.96f, 0.010f, 3.36f, 0.08f),
                new Vector3(0f, 0.004f, 0f),
                Quaternion.identity,
                BonelliMaterialFactory.CreateInkedMaterial(
                    new Color(0.68f, 0.50f, 0.22f),
                    0f,
                    0.1f
                ),
                false
            );

            // Wainscoting panels + molding rail.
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

            // Ceiling rafters.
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
                0.15f
            );
            var darkWoodMat = BonelliMaterialFactory.CreateTexturedInkedMaterial(
                woodTex,
                new Color(0.68f, 0.56f, 0.48f),
                new Vector2(1.5f, 1.5f),
                0.003f,
                0.18f
            );
            var playmatMat = BonelliMaterialFactory.CreateTexturedInkedMaterial(
                feltTex,
                new Color(0.92f, 0.96f, 0.98f),
                new Vector2(2.2f, 1.4f),
                0.002f,
                0.10f
            );
            var brassMat = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.88f, 0.68f, 0.24f),
                0.003f,
                0.10f,
                new Color(0.12f, 0.08f, 0.02f)
            );
            var cushionMat = BonelliMaterialFactory.CreateTexturedInkedMaterial(
                feltTex,
                new Color(0.82f, 0.34f, 0.30f),
                new Vector2(1f, 1f),
                0.003f,
                0.14f
            );

            // Beveled walnut tabletop cleanly resting top face at Y = TableSurfaceY (0.78m).
            var tabletop = CreateMeshObject(
                "TableTop",
                parent,
                ProceduralMeshBuilder.GetBeveledBoxMesh(2.20f, 0.08f, 1.52f, 0.045f),
                new Vector3(0f, TableSurfaceY - 0.04f, 0f),
                Quaternion.identity,
                woodMat,
                false
            );
            var tableCol = tabletop.AddComponent<BoxCollider>();
            tableCol.size = new Vector3(2.20f, 0.08f, 1.52f);

            // Carved wooden apron rail beneath the tabletop.
            CreateMeshObject(
                "TableApron",
                parent,
                ProceduralMeshBuilder.GetBeveledBoxMesh(1.94f, 0.11f, 1.26f, 0.025f),
                new Vector3(0f, TableSurfaceY - 0.13f, 0f),
                Quaternion.identity,
                darkWoodMat,
                false
            );

            // Inlaid woven felt playmat + gilded border trim.
            CreateMeshObject(
                "TablePlaymatTrim",
                parent,
                ProceduralMeshBuilder.GetBeveledBoxMesh(1.96f, 0.009f, 1.28f, 0.04f),
                new Vector3(0f, TableSurfaceY + 0.002f, 0f),
                Quaternion.identity,
                brassMat,
                false
            );
            CreateMeshObject(
                "TablePlaymat",
                parent,
                ProceduralMeshBuilder.GetBeveledBoxMesh(1.90f, 0.011f, 1.22f, 0.035f),
                new Vector3(0f, TableSurfaceY + 0.005f, 0f),
                Quaternion.identity,
                playmatMat,
                false
            );

            // 4 ornate lathe-turned wooden baluster legs.
            var legMesh = ProceduralMeshBuilder.GetTableLegMesh();
            float[] lx = { -0.90f, 0.90f };
            float[] lz = { -0.56f, 0.56f };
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
                new Vector3(0f, 0f, -1.18f),
                0f,
                darkWoodMat,
                cushionMat,
                brassMat
            );
            BuildChair(
                parent,
                "OppChair",
                new Vector3(0f, 0f, 1.18f),
                180f,
                darkWoodMat,
                cushionMat,
                brassMat
            );

            // Inscryption-inspired lathe-domed brass turn bell on right side of table.
            var bellRoot = new GameObject("TurnBell");
            bellRoot.transform.SetParent(parent, false);
            bellRoot.transform.position = new Vector3(0.92f, TableSurfaceY + 0.012f, -0.10f);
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
                    0.08f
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
                new Color(0.22f, 0.22f, 0.28f),
                new Vector2(2f, 2f),
                0.008f,
                0.28f
            );
            var trimMat = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.56f, 0.42f, 0.18f),
                0.004f,
                0.15f
            );
            var eyeMat = BonelliMaterialFactory.CreateEmissiveMaterial(
                new Color(1.0f, 0.74f, 0.28f),
                2.2f
            );

            var oppRoot = new GameObject("OpponentSilhouette");
            oppRoot.transform.SetParent(parent, false);
            oppRoot.transform.position = new Vector3(0f, 0.62f, 1.18f);

            // Draped hooded cloak body (smooth lathe profile).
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

            // Mantle collar clasp.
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
                new Color(0.14f, 0.24f, 0.20f),
                0.005f,
                0.15f
            );
            var brassMat = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.84f, 0.64f, 0.22f),
                0.003f,
                0.1f
            );
            var bulbMat = BonelliMaterialFactory.CreateEmissiveMaterial(
                new Color(1.0f, 0.85f, 0.56f),
                2.2f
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

            var lightGo = new GameObject("TablePendantLight");
            lightGo.transform.SetParent(parent, false);
            lightGo.transform.position = new Vector3(0f, 2.08f, 0f);
            var pointLight = lightGo.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.color = new Color(1.0f, 0.80f, 0.52f);
            pointLight.range = 10.5f;
            pointLight.intensity = 5.4f;
            pointLight.shadows = LightShadows.Soft;

            // Atmospheric floating dust motes illuminated by the lamp.
            CreateAmbientDustParticles(parent, new Vector3(0f, 1.55f, 0f));
        }

        private void BuildRoomProps(Transform parent)
        {
            var woodTex = BonelliMaterialFactory.GetWoodTexture();
            var woodMat = BonelliMaterialFactory.CreateTexturedInkedMaterial(
                woodTex,
                new Color(0.82f, 0.72f, 0.62f),
                new Vector2(1.5f, 1.5f),
                0.004f,
                0.16f
            );
            var darkWoodMat = BonelliMaterialFactory.CreateTexturedInkedMaterial(
                woodTex,
                new Color(0.56f, 0.46f, 0.38f),
                new Vector2(1.5f, 1.5f),
                0.004f,
                0.20f
            );
            var brassMat = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.86f, 0.66f, 0.22f),
                0.003f,
                0.12f
            );
            var corkMat = BonelliMaterialFactory.CreateTexturedInkedMaterial(
                BonelliMaterialFactory.GetPlasterTexture(),
                new Color(1.42f, 1.06f, 0.68f),
                new Vector2(2f, 1.2f),
                0.003f,
                0.12f
            );

            // Tall beveled bookshelf filled with varied comic/lore volumes (back-left).
            var shelfFrame = CreateMeshObject(
                "BookshelfFrame",
                parent,
                ProceduralMeshBuilder.GetBeveledBoxMesh(1.60f, 2.36f, 0.46f, 0.03f),
                new Vector3(-2.75f, 1.18f, 3.66f),
                Quaternion.identity,
                darkWoodMat,
                false
            );
            var shelfCol = shelfFrame.AddComponent<BoxCollider>();
            shelfCol.size = new Vector3(1.60f, 2.36f, 0.46f);

            Color[] bookColors =
            {
                new Color(0.84f, 0.26f, 0.22f),
                new Color(0.22f, 0.46f, 0.84f),
                new Color(0.90f, 0.70f, 0.20f),
                new Color(0.24f, 0.58f, 0.38f),
                new Color(0.56f, 0.30f, 0.68f),
            };
            for (var row = 0; row < 3; row++)
            {
                for (var b = 0; b < 6; b++)
                {
                    var h = 0.30f + ((row * 3 + b) % 3) * 0.04f;
                    var bookMat = BonelliMaterialFactory.CreateInkedMaterial(
                        bookColors[(row * 2 + b) % bookColors.Length],
                        0.002f,
                        0.12f
                    );
                    CreateMeshObject(
                        "Book_" + row + "_" + b,
                        parent,
                        ProceduralMeshBuilder.GetBeveledBoxMesh(0.11f, h, 0.22f, 0.012f),
                        new Vector3(-3.32f + b * 0.22f, 0.56f + row * 0.62f + h * 0.5f, 3.44f),
                        Quaternion.Euler(0f, 0f, b == 5 ? -10f : 0f),
                        bookMat,
                        false
                    );
                }
            }

            // Side drafting table with brass candlestick and glass ink bottle (back-right).
            CreateMeshObject(
                "SideTableTop",
                parent,
                ProceduralMeshBuilder.GetBeveledBoxMesh(1.10f, 0.06f, 0.62f, 0.025f),
                new Vector3(2.85f, 0.82f, 3.15f),
                Quaternion.identity,
                woodMat,
                false
            );
            float[] sx = { 2.40f, 3.30f };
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
                new Vector3(2.58f, 0.85f, 3.08f),
                Quaternion.identity,
                brassMat,
                false
            );
            var flame = CreateMeshObject(
                "CandleFlame",
                parent,
                ProceduralMeshBuilder.GetCrystalMesh(0.016f, 0.048f),
                new Vector3(2.58f, 1.075f, 3.08f),
                Quaternion.identity,
                BonelliMaterialFactory.CreateEmissiveMaterial(new Color(1.0f, 0.72f, 0.22f), 2.5f),
                false
            );
            flame.transform.localScale = Vector3.one;

            var inkBottle = CreateMeshObject(
                "InkBottle",
                parent,
                ProceduralMeshBuilder.GetBottleMesh(),
                new Vector3(2.92f, 0.85f, 3.06f),
                Quaternion.identity,
                BonelliMaterialFactory.CreateInkedMaterial(
                    new Color(0.14f, 0.22f, 0.42f),
                    0.003f,
                    0.1f
                ),
                false
            );
            inkBottle.transform.localScale = Vector3.one * 1.15f;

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
                BonelliMaterialFactory.CreateEmissiveMaterial(new Color(0.28f, 0.86f, 1.0f), 1.9f),
                false
            );
            specimenCrystal.AddComponent<CrystalSpinMotion>();

            var crystalLightGo = new GameObject("CrystalSpecimenLight");
            crystalLightGo.transform.SetParent(parent, false);
            crystalLightGo.transform.position = new Vector3(3.15f, 1.28f, -2.15f);
            var crystalLight = crystalLightGo.AddComponent<Light>();
            crystalLight.type = LightType.Point;
            crystalLight.color = new Color(0.32f, 0.85f, 1.0f);
            crystalLight.range = 4.6f;
            crystalLight.intensity = 2.0f;

            // Secret evidence corkboard on East wall.
            CreateMeshObject(
                "CorkboardFrame",
                parent,
                ProceduralMeshBuilder.GetBeveledBoxMesh(0.08f, 1.25f, 1.95f, 0.02f),
                new Vector3(3.92f, 1.72f, 0.0f),
                Quaternion.identity,
                darkWoodMat,
                false
            );
            CreateBox(
                "CorkboardSurface",
                parent,
                new Vector3(3.87f, 1.72f, 0.0f),
                new Vector3(0.04f, 1.10f, 1.80f),
                corkMat,
                false
            );
            var noteMat = BonelliMaterialFactory.CreateInkedMaterial(
                BonelliMaterialFactory.ComicPaperCream,
                0.002f,
                0.05f
            );
            CreateBox(
                "PinnedNote1",
                parent,
                new Vector3(3.83f, 1.90f, -0.45f),
                new Vector3(0.02f, 0.28f, 0.24f),
                noteMat,
                false
            );
            CreateBox(
                "PinnedNote2",
                parent,
                new Vector3(3.83f, 1.56f, 0.10f),
                new Vector3(0.02f, 0.28f, 0.30f),
                noteMat,
                false
            );
            CreateBox(
                "PinnedNote3",
                parent,
                new Vector3(3.83f, 1.84f, 0.52f),
                new Vector3(0.02f, 0.24f, 0.22f),
                noteMat,
                false
            );

            // Framed Bonelli artwork gallery on South wall behind the player chair.
            BuildWallArtFrame(
                parent,
                "Poster_Lancer",
                new Vector3(-1.35f, 1.85f, -3.93f),
                "CardArt/vp_solar_lancer.png",
                darkWoodMat
            );
            BuildWallArtFrame(
                parent,
                "Poster_Spectre",
                new Vector3(0f, 1.92f, -3.93f),
                "CardArt/nc_eclipse_duelist.png",
                darkWoodMat
            );
            BuildWallArtFrame(
                parent,
                "Poster_Leo",
                new Vector3(1.35f, 1.85f, -3.93f),
                "CardArt/tr_ink_courier.png",
                darkWoodMat
            );

            // Shuttered cool moonlight window on West wall.
            var windowGlow = BonelliMaterialFactory.CreateEmissiveMaterial(
                new Color(0.34f, 0.48f, 0.82f),
                1.0f
            );
            CreateMeshObject(
                "MoonWindowFrame",
                parent,
                ProceduralMeshBuilder.GetBeveledBoxMesh(0.08f, 1.12f, 1.38f, 0.02f),
                new Vector3(-3.94f, 2.25f, 0.2f),
                Quaternion.identity,
                darkWoodMat,
                false
            );
            CreateBox(
                "MoonWindowPane",
                parent,
                new Vector3(-3.91f, 2.25f, 0.2f),
                new Vector3(0.04f, 0.94f, 1.18f),
                windowGlow,
                false
            );

            var moonLightGo = new GameObject("MoonlightBounce");
            moonLightGo.transform.SetParent(parent, false);
            moonLightGo.transform.position = new Vector3(-3.4f, 2.2f, 0.2f);
            var moonLight = moonLightGo.AddComponent<Light>();
            moonLight.type = LightType.Point;
            moonLight.color = new Color(0.46f, 0.64f, 1.0f);
            moonLight.range = 6.5f;
            moonLight.intensity = 1.9f;

            // Heavy framed hideout door on North wall.
            var door = CreateMeshObject(
                "HideoutDoor",
                parent,
                ProceduralMeshBuilder.GetBeveledBoxMesh(1.18f, 2.34f, 0.10f, 0.025f),
                new Vector3(0.95f, 1.17f, 3.92f),
                Quaternion.identity,
                darkWoodMat,
                false
            );
            var doorCol = door.AddComponent<BoxCollider>();
            doorCol.size = new Vector3(1.18f, 2.34f, 0.10f);
            CreateMeshObject(
                "DoorHandle",
                parent,
                ProceduralMeshBuilder.GetCrystalMesh(0.036f, 0.075f),
                new Vector3(0.54f, 1.08f, 3.83f),
                Quaternion.identity,
                brassMat,
                false
            );
        }

        private static void BuildWallArtFrame(
            Transform parent,
            string name,
            Vector3 pos,
            string streamingRelativePath,
            Material frameMat
        )
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;

            CreateMeshObject(
                "Frame",
                root,
                ProceduralMeshBuilder.GetBeveledBoxMesh(0.86f, 0.86f, 0.05f, 0.015f),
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
                artQuad.transform.localPosition = new Vector3(0f, 0f, 0.03f);
                artQuad.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                artQuad.transform.localScale = new Vector3(0.72f, 0.72f, 1f);
                artQuad.GetComponent<Renderer>().material =
                    BonelliMaterialFactory.CreateCardFaceMaterial(artTex);
                Object.Destroy(artQuad.GetComponent<Collider>());
            }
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
            main.startColor = new Color(1.0f, 0.88f, 0.62f, 0.42f);
            main.maxParticles = 38;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 6f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(2.8f, 1.3f, 2.2f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = BonelliMaterialFactory.CreateEmissiveMaterial(
                new Color(1.0f, 0.86f, 0.56f),
                1.4f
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
