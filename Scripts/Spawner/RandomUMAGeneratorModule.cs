using System.Collections;
using System.Collections.Generic;
using UMA;
using UMA.CharacterSystem;
using UnityEngine;

namespace PixelForgeStudiosSMCPVTLTDPK
{
    public class RandomUMAGeneratorModule : MonoBehaviour
    {
        [Header("Spawner Settings")]
        public List<UMARandomizer> Randomizers;
        public GameObject prefab;
        public GameObject ParentObject;
        public bool ShowPlaceholder;
        public bool GenerateGrid;
        public int GridXSize = 5;
        public int GridZSize = 4;
        public float GridDistance = 1.5f;
        public float RandomOffset = 0.0f;
        public bool RandomRotation;
        public string NameBase = "Pat";
        public UMARandomAvatarEvent RandomAvatarGenerated;

        private DynamicCharacterAvatar RandomAvatar;

        //private void Start()
        //{
        //    return;

        //    // Ensure UMA system is initialized
        //    StartCoroutine(InitializeAndSpawn());
        //}

        private IEnumerator InitializeAndSpawn()
        {
            // Wait for UMA context to be initialized
            while (UMAContext.Instance == null)
            {
                Debug.Log("Waiting for UMAContext to initialize...");
                yield return null;
            }

            if (ParentObject == null)
                ParentObject = this.gameObject;

            if (!GenerateGrid)
            {
                Quaternion rot = RandomRotation ? RandRotation(transform.rotation) : transform.rotation;
                yield return SpawnAndWaitForBuild(transform.position, rot);
            }
            else
            {
                float xstart = -(GridXSize * GridDistance) / 2.0f;
                int i = 0;

                for (int x = 0; x < GridXSize; x++)
                {
                    float zstart = -(GridZSize * GridDistance) / 2.0f;
                    for (int z = 0; z < GridZSize; z++)
                    {
                        Vector3 pos = new Vector3(transform.position.x + xstart, transform.position.y, transform.position.z + zstart);
                        if (RandomOffset != 0.0f)
                        {
                            pos.x += Random.Range(-RandomOffset, RandomOffset);
                            pos.z += Random.Range(-RandomOffset, RandomOffset);
                        }

                        Quaternion rot = RandomRotation ? RandRotation(transform.rotation) : transform.rotation;
                        yield return SpawnAndWaitForBuild(pos, rot);

                        ++i;
                        zstart += GridDistance;
                    }
                    xstart += GridDistance;
                }
            }
        }

        private Quaternion RandRotation(Quaternion src)
        {
            Vector3 euler = src.eulerAngles;
            return Quaternion.Euler(euler.x, Random.Range(0.0f, 359.9f), euler.z);
        }

        public IEnumerator SpawnAndWaitForBuild(Vector3 pos, Quaternion rot)
        {
            yield return new WaitUntil(() => UMAContextBase.Instance != null && (UMAContextBase.Instance.HasRace("HumanBoy") || UMAContextBase.Instance.HasRace("HumanGirl")));

            if (prefab == null)
            {
                Debug.LogError("UMA NPC prefab not assigned!");
                yield break;
            }

            GameObject go = Instantiate(prefab, pos, rot, ParentObject?.transform);

            RandomAvatar = go.GetComponent<DynamicCharacterAvatar>();
            if (RandomAvatar == null)
            {
                Debug.LogError($"Prefab {name} is missing DynamicCharacterAvatar component!");
                yield break;
            }

            // Initialize UMA Avatar
            RandomAvatar.Initialize();

            // Randomize the avatar’s race, wardrobe, and colors
            Randomize(RandomAvatar);

            // Listen for build complete event
            bool built = false;
            System.Action<UMAData> onBuilt = (data) =>
            {
                built = true;
                Debug.Log($"UMA Avatar built successfully: {name}");
            };
            RandomAvatar.CharacterCreated.AddAction(onBuilt);
            RandomAvatar.CharacterUpdated.AddAction(onBuilt);

            // Wait for UMA Generator to exist
            // Trigger build
            if (RandomAvatar != null && RandomAvatar.umaData != null)
            {
                RandomAvatar.ForceUpdate(true, true, true);
            }
            else if (RandomAvatar != null)
            {
                RandomAvatar.BuildCharacter(true);
            }

            // Wait until UMA finishes generating the mesh
            float timeout = 10f; // failsafe
            while (!built && timeout > 0f)
            {
                timeout -= Time.deltaTime;
                yield return null;
            }

            if (!built)
            {
                Debug.LogWarning($"UMA build timeout: {name}. Forcing rebuild.");
                RandomAvatar.ForceUpdate(true, true, true);
            }

            // Notify others
            RandomAvatarGenerated?.Invoke(gameObject, go);
        }

        public void Randomize(DynamicCharacterAvatar Avatar)
        {
            if (Avatar == null)
                return;

            Avatar.WardrobeRecipes.Clear();

            if (Randomizers == null || Randomizers.Count == 0)
                return;

            UMARandomizer randomizer = Randomizers.Count == 1
                ? Randomizers[0]
                : Randomizers[Random.Range(0, Randomizers.Count)];

            if (randomizer == null)
                return;

            RandomAvatar ra = randomizer.GetRandomAvatar();
            Avatar.ChangeRaceData(ra.RaceName);

            var isMale = ra.RaceName == "HumanBoy";
            if (Manager.Instance)
            {
                if (isMale)
                {
                    Avatar.gameObject.name = Manager.Instance.GetRandomEnemyBoyName();
                }
                else
                {
                    Avatar.gameObject.name = Manager.Instance.GetRandomEnemyGirlName();
                }
            }

            Avatar.predefinedDNA = ra.GetRandomDNA();

            var randomSlots = ra.GetRandomSlots();

            // Shared Colors
            if (ra.SharedColors != null && ra.SharedColors.Count > 0)
            {
                foreach (RandomColors rc in ra.SharedColors)
                {
                    if (rc.ColorTable != null)
                        Avatar.SetColor(rc.ColorName, GetRandomColor(rc), false);
                }
            }

            // Random wardrobe slots
            foreach (var kvp in randomSlots)
            {
                List<RandomWardrobeSlot> slots = kvp.Value;
                RandomWardrobeSlot selected = GetRandomWardrobe(slots);
                if (selected?.WardrobeSlot != null)
                    AddRandomSlot(Avatar, selected);
            }
        }

        public RandomWardrobeSlot GetRandomWardrobe(List<RandomWardrobeSlot> wardrobeSlots)
        {
            if (wardrobeSlots == null || wardrobeSlots.Count == 0)
                return null;

            int total = 0;
            foreach (var w in wardrobeSlots)
                total += w.Chance;

            int pick = Random.Range(0, total);
            int cumulative = 0;
            foreach (var w in wardrobeSlots)
            {
                cumulative += w.Chance;
                if (pick < cumulative)
                    return w;
            }

            return wardrobeSlots[wardrobeSlots.Count - 1];
        }

        private OverlayColorData GetRandomColor(RandomColors rc)
        {
            if (rc.ColorTable == null || rc.ColorTable.colors.Length == 0)
                return null;

            int index = Random.Range(0, rc.ColorTable.colors.Length);
            return rc.ColorTable.colors[index];
        }

        private void AddRandomSlot(DynamicCharacterAvatar avatar, RandomWardrobeSlot uwr)
        {
            avatar.SetSlot(uwr.WardrobeSlot);
            if (uwr.Colors != null)
            {
                foreach (RandomColors rc in uwr.Colors)
                {
                    if (rc.ColorTable != null)
                        avatar.SetColor(rc.ColorName, GetRandomColor(rc), false);
                }
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (ShowPlaceholder)
                Gizmos.DrawCube(transform.position, Vector3.one);
        }
#endif
    }
}
