using System;
using System.Collections.Generic;
using UnityEngine;

namespace SeeNone
{
    public sealed partial class IslandSession
    {
        private const string CheckpointKey = SaveKey + ".camp";
        private const float Edge = IslandTerrain.Size * 0.5f - 3f;
        private readonly List<IslandStation> stations = new List<IslandStation>();
        private readonly List<IslandStation> campStations = new List<IslandStation>();
        private readonly HashSet<int> felled = new HashSet<int>();
        private readonly List<HarvestTree> falling = new List<HarvestTree>();
        private int fixedPickupCount;
        private Transform caveRoot;
        private IslandWatcher watcher;
        private HarvestTree chosenTree;
        private IslandStation chosenStation;
        private bool watcherSelected;
        private BuildKind? pendingBuild;
        private float buildRotation;
        private bool placementValid;
        private ParticleSystem rain;

        private void InitializeCampaign()
        {
            stations.Clear();
            caveRoot = Child("Bazalt mağarası içi", islandRoot);
            art.CreateLandmarks(caveRoot);
            watcher = new IslandWatcher(art.MakeWatcher(surfaceRoot), terrain);
            player.SetAxeModel(art.CreateAxe(player.View.transform));
            Vector2 mouth = CampaignWorld.Mouth;
            Vector2 north = CampaignWorld.Outpost;
            Vector2 spring = CampaignWorld.Spring;
            Vector2 relay = CampaignWorld.Relay;
            stations.Add(new IslandStation(StationKind.CaveMouth, OnGround(mouth.x, mouth.y - 0.85f, 1.25f)));
            stations.Add(new IslandStation(StationKind.CaveExit, CampaignWorld.CaveSpawn + new Vector3(0f, 1.21f, -2.08f)));
            stations.Add(new IslandStation(StationKind.Outpost, OnGround(north.x, north.y + 0.55f, 0.99f)));
            stations.Add(new IslandStation(StationKind.Spring, OnGround(spring.x, spring.y, 0.47f)));
            stations.Add(new IslandStation(StationKind.Relay, OnGround(relay.x, relay.y - 0.44f, 1.02f)));
            stations.Add(new IslandStation(StationKind.Logbook, CampaignWorld.CaveRecord + Vector3.up * 0.58f));
            Add(Supply.Scrap, 2, north.x + 1.1f, north.y - 0.8f);
            Add(Supply.Scrap, 2, 17.7f, -14.0f);
            Add(Supply.Scrap, 2, mouth.x + 2.7f, mouth.y - 2.7f);
            AddPickup(Supply.Fuse, 1, CampaignWorld.CaveFuse + Vector3.up * 0.53f, caveRoot);
            Physics.SyncTransforms();
            PlaceScatteredSupplies();
            CreateRain();
            hud.SetMap(terrain);
        }

        private void PlaceScatteredSupplies()
        {
            var random = new System.Random(814523);
            for (int attempt = 0, placed = 0; attempt < 650 && placed < 115; attempt++)
            {
                float x = Mathf.Lerp(-90f, 29f, (float)random.NextDouble());
                float z = Mathf.Lerp(-59f, 59f, (float)random.NextDouble());
                Vector3 p = OnGround(x, z, 0.14f);
                if (p.y < 2.8f || CampaignWorld.ClearArea(x, z) || Physics.CheckSphere(p + Vector3.up * 0.27f, 0.27f)
                    || pickups.Exists(item => (item.Target - p).sqrMagnitude < 4f))
                    continue;
                Supply type = (Supply)(placed % 4);
                Add(type, type == Supply.Wood ? 2 : type == Supply.Fiber ? 3 : 2, x, z);
                placed++;
            }
        }

        private void PrepareCampaign()
        {
            pendingBuild = null;
            buildRotation = 0f;
            art.HideGuide();
            campStations.Clear();
            felled.Clear();
            foreach (int id in state.felled)
                felled.Add(id);
            falling.Clear();
            foreach (HarvestTree tree in art.HarvestTrees.Values)
            {
                bool cut = felled.Contains(tree.Id);
                tree.Reset(cut);
                if (cut)
                    PlaceTimber(tree);
            }
            watcher.Reset();
            art.RestoreChest(state.key>0);
            player.SetLantern(state.lantern);
            foreach (CampPiece piece in state.pieces)
                SpawnPiece(piece);
            SetCaveView(state.inCave);
            player.SetTorch(state.inCave);
        }

        private void CreateRain()
        {
            var rainRoot = Child("Kıyı sağanağı", player.View.transform);
            rainRoot.localPosition = Vector3.up * 6f;
            rainRoot.rotation = Quaternion.identity;
            rain = rainRoot.gameObject.AddComponent<ParticleSystem>();
            var main = rain.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startSpeed = 12f;
            main.startLifetime = 0.85f;
            main.startSize = 0.034f;
            main.startColor = new Color(0.68f, 0.83f, 0.87f, 0.49f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 480;
            var shape = rain.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(19f, 12f, 0.12f);
            shape.rotation = new Vector3(90f, 0f, 0f);
            var emission = rain.emission;
            emission.rateOverTime = 0f;
            var renderer = rain.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = new Material(Resources.Load<Shader>("SoftParticle"));
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 3f;
            renderer.velocityScale = 0.06f;
            rain.Play();
        }

        private static float Storm(float time)
        {
            float phase = time % 173f;
            return Mathf.Clamp01(Mathf.Min((phase - 115f) / 13f, (173f - phase) / 11f));
        }

        private void TickCampaign(float dt, bool nearFire, bool sheltered)
        {
            for (int i = falling.Count - 1; i >= 0; i--)
            {
                HarvestTree tree = falling[i];
                if (tree.Tick(dt))
                    continue;
                falling.RemoveAt(i);
                PlaceTimber(tree);
                Say("Karaçam devrildi. Kütüğe bakıp Etkileş'e dokun.");
            }
            art.AnimateKit(dt,state);
            watcher.Tick(dt, state, player, nearFire, out bool arrived, out bool struck);
            if (arrived)
                Say("Ağaçların arasından ses geldi. Ateşin çevresi daha güvenli.");
            if (struck)
            {
                Say("Sis gözcüsü yaklaştı. Ateşe yönel veya onu geri püskürt.");
                PlayFeedback();
            }
            if (!state.inCave && !nearFire && !sheltered)
                state.warmth = Mathf.Max(0f, state.warmth - Storm(state.time) * 0.21f * dt);
        }

        private void SetCaveView(bool inside)
        {
            caveRoot.gameObject.SetActive(inside);
            surfaceRoot.gameObject.SetActive(!inside);
            if (inside)
                presence.Reset();
            player.View.clearFlags = inside ? CameraClearFlags.SolidColor : CameraClearFlags.Skybox;
            player.View.backgroundColor = new Color(0.019f, 0.026f, 0.025f);
            Physics.SyncTransforms();
        }

        private bool FindCampaignTarget(Ray ray, bool hitWorld, RaycastHit hit, ref float closest)
        {
            chosenStation = null;
            chosenTree = null;
            watcherSelected = false;

            foreach (IslandStation station in stations)
                ConsiderStation(station, ray, ref closest);
            if (!state.inCave)
                foreach (IslandStation station in campStations)
                    ConsiderStation(station, ray, ref closest);

            float watcherScore = watcher.Active && !state.inCave
                ? AimScore(ray, watcher.Target, 2.4f, 0.86f, 0.05f) : float.PositiveInfinity;
            if (watcherScore < closest)
            {
                chosenStation = null;
                watcherSelected = true;
                closest = watcherScore;
            }

            if (!state.inCave)
            {
                if (hitWorld && hit.distance <= 3.15f && art.HarvestTrees.TryGetValue(hit.collider, out HarvestTree tree))
                    ConsiderTree(tree, hit.distance * 0.70f, ref closest);
                else
                {
                    foreach (HarvestTree nearby in art.HarvestTrees.Values)
                    {
                        if (!nearby.Collider.enabled)
                            continue;
                        Vector3 target = nearby.Model.transform.position + Vector3.up * 1.3f;
                        if ((target - ray.origin).sqrMagnitude > 8.4f)
                            continue;
                        ConsiderTree(nearby, AimScore(ray, target, 2.90f, 0.94f, 0.65f), ref closest);
                    }
                }
            }
            return chosenStation != null || chosenTree != null || watcherSelected;
        }

        private void ConsiderTree(HarvestTree tree, float score, ref float closest)
        {
            if (score >= closest)
                return;
            chosenStation = null;
            watcherSelected = false;
            chosenTree = tree;
            closest = score;
        }

        private void ConsiderStation(IslandStation station, Ray ray, ref float closest)
        {
            if (state.inCave != (station.Target.y < -10f))
                return;
            float score = AimScore(ray, station.Target, 4.25f, 0.80f, 0.46f);
            if (score >= closest)
                return;
            chosenStation = station;
            closest = score;
        }

        private static float AimScore(Ray ray, Vector3 target, float reach, float aim, float cover)
        {
            Vector3 delta = target - ray.origin;
            float distance = delta.magnitude;
            if (distance > reach || distance < 0.04f)
                return float.PositiveInfinity;
            Vector3 direction = delta / distance;
            float alignment = Vector3.Dot(direction, ray.direction);
            float wanted = distance < 1.6f ? Mathf.Min(aim, 0.34f) : aim;
            if (alignment < wanted || Physics.Raycast(ray.origin, direction, Mathf.Max(0f, distance - cover),
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return float.PositiveInfinity;
            return distance * (1.50f - alignment);
        }

        private bool InteractCampaign()
        {
            if (pendingBuild.HasValue)
            {
                ConfirmBuild();
                return true;
            }
            if (watcherSelected)
            {
                watcher.Repel(state.time, state.axe);
                if (state.axe)
                    player.SwingAxe();
                Say(state.axe ? "Balta darbesi sis gözcüsünü uzaklaştırdı." : "Sis gözcüsü geri çekildi.");
                PlayFeedback();
                return true;
            }
            if (chosenTree != null)
            {
                Chop(chosenTree);
                return true;
            }
            if (chosenStation == null)
                return false;
            switch (chosenStation.Kind)
            {
                case StationKind.CaveMouth: EnterCave(); break;
                case StationKind.CaveExit: LeaveCave(); break;
                case StationKind.Outpost:
                    if (state.key == 0)
                    {
                        state.Collect(Supply.Key, 1);
                        art.Inspect(player.View.transform,"Key");
                        state.Collect(Supply.Water, 2);
                        state.Collect(Supply.Fruit, 2);
                        Say("İstasyon sandığı açıldı. Aktarıcı anahtarı, su ve erzak alındı.");
                    }
                    else
                        Say("İstasyon kaydı: Yedek sigorta güneybatıdaki bazalt mağarasında.");
                    break;
                case StationKind.Logbook:
                    Say("Bakım notu: Sigortayı kuzey galerisine bıraktım. Doğu kolundan da ulaşılabiliyor.");
                    break;
                case StationKind.Spring:
                    if (state.water >= 6 && state.thirst >= 98f)
                        Say("Mataraların dolu.");
                    else
                    {
                        state.water = Mathf.Max(state.water, 6);
                        state.thirst = 100f;
                        Say("Pınardan içtin ve mataraları doldurdun.");
                    }
                    break;
                case StationKind.Relay:
                    if (state.relayReady)
                        Say("Aktarıcı çalışıyor. Zirvedeki sehpayı şafakta kullan.");
                    else if (state.RepairRelay())
                        Say("Aktarıcı çalışıyor. Şamandıranın fişeğiyle şafakta zirveye dön.");
                    else
                        Say("Aktarıcı için kuzey istasyonunun anahtarı ve mağaradaki sigorta gerekiyor.");
                    break;
                case StationKind.Shelter:
                    Rest();
                    break;
                case StationKind.Collector:
                case StationKind.Garden:
                    CampPiece piece = chosenStation.Piece;
                    if (state.Harvest(piece))
                        Say(piece.kind == BuildKind.Collector ? "+2 Su" : "+3 Meyve");
                    else
                        Say(piece.kind == BuildKind.Collector ? "Toplayıcı henüz dolmadı." : "Meyveler henüz olgunlaşmadı.");
                    break;
            }
            PlayFeedback();
            Save();
            return true;
        }

        private void EnterCave()
        {
            if (player.Swimming)
            {
                Say("Mağaraya girmek için kuru zemine çık.");
                return;
            }
            state.playerX = player.Position.x;
            state.playerZ = player.Position.z;
            state.playerYaw = player.Yaw;
            state.surfaceY = player.Position.y;
            state.savedHeight = true;
            state.inCave = true;
            SetCaveView(true);
            player.Spawn(CampaignWorld.CaveSpawn + Vector3.up * 0.07f, 0f);
            player.SetTorch(true);
            DrawWorld(state.time, SurvivalRules.Night(state.time));
            Say("Bazalt mağarası. Sarı levha çıkışı işaretliyor.");
        }

        private void LeaveCave()
        {
            state.inCave = false;
            SetCaveView(false);
            Vector2 mouth = CampaignWorld.Mouth;
            player.Spawn(OnGround(mouth.x, mouth.y - 2.35f, 0.07f), 180f);
            DrawWorld(state.time, SurvivalRules.Night(state.time));
            Say("Kıyıya döndün.");
        }

        private void Chop(HarvestTree tree)
        {
            if (!state.axe)
            {
                Say("Ağaç kesmek için çantadan taş balta üret.");
                return;
            }
            player.SwingAxe();
            tree.Hits++;
            if (tree.Hits < 3)
                Say($"Karaçam · Darbe {tree.Hits}/3");
            else
            {
                felled.Add(tree.Id);
                tree.StartFall(tree.Model.transform.position - player.Position);
                falling.Add(tree);
                state.Collect(Supply.Fiber, 1);
                Say("Karaçam devriliyor. +1 Lif");
                Save();
            }
            if (chopSound != null)
            {
                feedback.pitch = 1f;
                feedback.PlayOneShot(chopSound, 0.53f);
            }
        }

        private void PlaceTimber(HarvestTree tree)
        {
            int id = SurvivalState.TimberPickupId(tree.Id);
            if (collected.Contains(id))
                return;
            Vector3 trunk = tree.Model.transform.position;
            Vector3 offset = tree.Upright * Vector3.right * 1.05f;
            AddPickup(Supply.Wood, 6, OnGround(trunk.x + offset.x, trunk.z + offset.z, 0.09f), campObjects, id);
        }

        private void Rest()
        {
            if (!state.fireBuilt || DistanceXZ(player.Position, state.fireX, state.fireZ) >= 8.5f)
            {
                Say("Dinlenmek için barınağın yanında bir kamp ateşi gerekiyor.");
                return;
            }
            if (state.hasRested && state.time - state.checkpointTime < 35f)
            {
                Say("Biraz zaman geçince yeniden dinlenebilirsin.");
                return;
            }
            state.time += 25f;
            state.health = Mathf.Min(100f, state.health + 16f);
            state.warmth = Mathf.Min(100f, state.warmth + 28f);
            state.stamina = 100f;
            state.thirst = Mathf.Max(0f, state.thirst - 4f);
            state.hunger = Mathf.Max(0f, state.hunger - 3f);
            state.hasRested = true;
            state.checkpointTime = state.time;
            Save();
            PlayerPrefs.SetString(CheckpointKey, PlayerPrefs.GetString(SaveKey));
            PlayerPrefs.Save();
            Say("Kampta dinlendin. Yeniden başlama noktası kaydedildi.");
        }

        private void SaveEndingCheckpoint()
        {
            var checkpoint = Load();
            if (checkpoint == null)
                return;
            checkpoint.playerX = state.shelterX;
            checkpoint.playerZ = state.shelterZ;
            checkpoint.playerYaw = state.shelterYaw;
            checkpoint.surfaceY = terrain.At(state.shelterX, state.shelterZ) + 0.08f;
            checkpoint.health = Mathf.Max(state.health, 70f);
            checkpoint.warmth = Mathf.Max(state.warmth, 70f);
            checkpoint.thirst = Mathf.Max(state.thirst, 55f);
            checkpoint.hunger = Mathf.Max(state.hunger, 55f);
            checkpoint.stamina = 100f;
            checkpoint.exhausted = false;
            PlayerPrefs.SetString(CheckpointKey, JsonUtility.ToJson(checkpoint));
            PlayerPrefs.Save();
        }

        private string CampaignPrompt()
        {
            if (pendingBuild.HasValue)
                return placementValid ? "Yerleştir" : "Kuru ve düz zemin bul";
            if (watcherSelected)
                return "Sis gözcüsünü püskürt";
            if (chosenTree != null)
                return !state.axe ? "Karaçam · Balta gerekli" : $"Kes · Karaçam ({chosenTree.Hits}/3)";
            if (chosenStation == null)
                return "";
            switch (chosenStation.Kind)
            {
                case StationKind.CaveMouth: return "Bazalt mağarasına gir";
                case StationKind.CaveExit: return "Kıyıya dön";
                case StationKind.Outpost: return "İstasyon sandığını incele";
                case StationKind.Logbook: return "Bakım notunu oku";
                case StationKind.Spring: return "Pınardan doldur";
                case StationKind.Relay: return state.relayReady ? "Aktarıcıyı incele" : "Aktarıcıyı onar";
                case StationKind.Shelter: return "Dinlen ve kayıt noktası oluştur";
                case StationKind.Collector: return chosenStation.Piece.readyAt <= state.time ? "Biriken suyu al" : "Toplayıcı doluyor";
                case StationKind.Garden: return chosenStation.Piece.readyAt <= state.time ? "Meyveleri hasat et" : "Meyveler büyüyor";
                default: return "";
            }
        }

        private void SpawnPiece(CampPiece piece)
        {
            Vector3 position = OnGround(piece.x, piece.z, 0.03f);
            art.BuildPiece(piece, position, campObjects);
            if (piece.kind == BuildKind.Collector)
                campStations.Add(new IslandStation(StationKind.Collector, position + Vector3.up * 0.94f, piece));
            if (piece.kind == BuildKind.Garden)
                campStations.Add(new IslandStation(StationKind.Garden, position + Vector3.up * 0.36f, piece));
        }

        private void BeginBuild(BuildKind kind)
        {
            if (state.inCave || !state.CanBuild(kind))
                return;
            pendingBuild = kind;
            buildRotation = 0f;
            ChangeScreen("play");
            Say("Önizlemeyi kuru zemine taşı, ardından yerleştir.");
        }

        private void CancelBuild()
        {
            pendingBuild = null;
            art.HideGuide();
            hud.SetBuilding(false);
        }

        private bool BuildLocation(BuildKind kind, out Vector3 location, out float yaw, out Vector3 size)
        {
            yaw = Mathf.Round(player.Yaw / 15f) * 15f + buildRotation;
            Vector3 forward = Quaternion.Euler(0f, player.Yaw, 0f) * Vector3.forward;
            Vector3 center = player.Position + forward * (kind == BuildKind.Shelter ? 2.8f : 2.45f);
            location = OnGround(center.x, center.z, 0.035f);
            switch (kind)
            {
                case BuildKind.Fire: size = new Vector3(1.45f, 0.62f, 1.45f); break;
                case BuildKind.Shelter: size = new Vector3(2.05f, 1.66f, 2.52f); break;
                case BuildKind.Wall: size = new Vector3(2.34f, 1.91f, 0.36f); break;
                case BuildKind.Platform: size = new Vector3(2.36f, 0.42f, 2.36f); break;
                case BuildKind.Collector: size = new Vector3(1.58f, 1.34f, 1.09f); break;
                default: size = new Vector3(1.58f, 0.47f, 1.39f); break;
            }

            if (state.inCave || player.Swimming || location.y < SurvivalRules.HighestWater + 0.35f
                || Mathf.Abs(center.y - location.y) > 1.3f || Mathf.Abs(center.x) >= Edge || Mathf.Abs(center.z) >= Edge)
                return false;

            var rotation = Quaternion.Euler(0f, yaw, 0f);
            float threshold = kind == BuildKind.Wall ? 0.53f : 0.32f;
            for (int corner = 0; corner < 4; corner++)
            {
                Vector3 offset = rotation * new Vector3(size.x * 0.49f * (corner % 2 == 0 ? -1 : 1),
                    0f, size.z * 0.49f * (corner < 2 ? -1 : 1));
                if (Mathf.Abs(terrain.At(location.x + offset.x, location.z + offset.z) - location.y) > threshold)
                    return false;
            }
            if (DistanceXZ(location, CampaignWorld.Mouth.x, CampaignWorld.Mouth.y) < 3.8f
                || DistanceXZ(location, CampaignWorld.Outpost.x, CampaignWorld.Outpost.y) < 4f
                || DistanceXZ(location, CampaignWorld.Spring.x, CampaignWorld.Spring.y) < 2.6f
                || DistanceXZ(location, SummitPoint.x, SummitPoint.y) < 3.5f
                || DistanceXZ(location, CampaignWorld.Relay.x, CampaignWorld.Relay.y) < 1.8f)
                return false;
            if (state.fireBuilt && DistanceXZ(location, state.fireX, state.fireZ) < 1.85f
                || state.shelterBuilt && DistanceXZ(location, state.shelterX, state.shelterZ) < 1.92f)
                return false;

            foreach (CampPiece piece in state.pieces)
                if (DistanceXZ(location, piece.x, piece.z) < 1.28f)
                    return false;
            Vector3 probe = location + Vector3.up * (0.32f + size.y * 0.47f);
            return !Physics.CheckBox(probe, size * 0.48f, rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private void ConfirmBuild()
        {
            BuildKind kind = pendingBuild.Value;
            if (!BuildLocation(kind, out Vector3 location, out float yaw, out _))
            {
                Say("Bu zemin eğimli, ıslak veya dolu.");
                return;
            }
            if (!state.Build(kind, location.x, location.z, yaw))
            {
                CancelBuild();
                Say("Kalan malzeme bu yapı için yeterli değil.");
                return;
            }
            switch (kind)
            {
                case BuildKind.Fire: SpawnFire(location); break;
                case BuildKind.Shelter: SpawnShelter(location, yaw); break;
                default: SpawnPiece(state.pieces[state.pieces.Count - 1]); break;
            }
            CancelBuild();
            PlayFeedback();
            Say($"{IslandHud.BuildName(kind)} hazır.");
            Save();
        }

        private void Craft(CraftKind kind)
        {
            if (screen != "bag" || !state.Craft(kind))
                return;
            player.SetLantern(state.lantern);
            if(kind==CraftKind.Rope || kind==CraftKind.Bandage) art.Inspect(player.View.transform,kind.ToString());
            hud.RefreshBag(state);
            PlayFeedback();
            Save();
        }

        private void DrawPlacement()
        {
            if (!pendingBuild.HasValue)
                return;
            placementValid = BuildLocation(pendingBuild.Value, out Vector3 location, out float yaw, out Vector3 size);
            art.ShowGuide(location + Vector3.up * (size.y * 0.5f), size, yaw, placementValid);
        }
    }
}
