using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mage
{
    /// <summary>섬 만들기 창 - 현장 자리: 섬 씬에서 이름이 도면 자리 id(lair_003, portal_001 …)인 오브젝트를 그 자리의 땅 위로 옮기고, 의뢰가 가리키는 무리가 씬에 있는지 봄</summary>
    public sealed partial class IslandWindow
    {
        /// <summary>자리 둘레에서 땅 높이를 재는 거리 (m). 가장 낮은 곳에 맞춰 놓아 뜨지 않게 함</summary>
        const float SiteWidth = 4f;

        /// <summary>자리가 기울었는지 보는 거리 (m)</summary>
        const float SiteSlope = 16f;

        /// <summary>둘레를 재는 쪽 수</summary>
        const int SiteTurns = 16;

        /// <summary>이보다 기울면 내리막을 봄 (높이 차이 / 거리)</summary>
        const float SiteTilt = 0.15f;

        #region AlignSites - 이름이 도면 자리 id인 오브젝트를 그 자리의 땅 위로 옮김 (넓은 것은 뜨지 않게 둘레의 가장 낮은 땅, 모닥불처럼 작은 것은 딱 그 자리). 앞(+Z)은 기운 땅이면 내리막, 아니면 정문 쪽. 던전 밖 자리도 땅 위로 맞춤
        void AlignSites()
        {
            Scene scene = SceneManager.GetActiveScene();
            // 자리 id → 도면 자리
            Dictionary<string, SiteEntry> sites = Plan.sites.ToDictionary(s => s.id, StringComparer.Ordinal);
            // 옮긴 수
            int moved = 0;
            foreach (Transform place in scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Transform>(true)))
            {
                if (!sites.TryGetValue(place.name, out SiteEntry site))
                    continue;

                // 가장 낮은 둘레 높이, 둘레를 안 보는 작은 것인지, 오르막 쪽 (기운 만큼 긺)
                float low = HeightAt(site.x, site.z);
                bool small = place.GetComponent<NightLightView>() != null;
                Vector3 uphill = Vector3.zero;
                for (int i = 0; i < SiteTurns; i++)
                {
                    // 자리에서 볼 쪽
                    Vector3 side = Quaternion.Euler(0f, 360f / SiteTurns * i, 0f) * Vector3.forward;
                    if (!small) low = Mathf.Min(low, HeightAt(site.x + side.x * SiteWidth, site.z + side.z * SiteWidth));
                    uphill += side * (HeightAt(site.x + side.x * SiteSlope, site.z + side.z * SiteSlope) / SiteSlope);
                }

                uphill *= 2f / SiteTurns;
                // 앞
                Vector3 front = uphill.magnitude > SiteTilt ? -uphill : new Vector3(Plan.gate.x - site.x, 0f, Plan.gate.z - site.z);
                place.SetPositionAndRotation(new Vector3(site.x, low, site.z), Quaternion.LookRotation(front));
                moved++;
            }

            foreach (DungeonView dungeon in scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<DungeonView>()))
            {
                // 던전 밖 자리
                Transform outside = dungeon.Outside;
                outside.position = new Vector3(outside.position.x, HeightAt(outside.position.x, outside.position.z), outside.position.z);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            Note($"자리 {moved}곳을 땅 위로 옮김");
        }
        #endregion

        #region HeightAt - 그 자리의 땅 높이 (지형이 없는 바다는 0)
        /// <param name="x">동쪽 (m)</param>
        /// <param name="z">북쪽 (m)</param>
        float HeightAt(float x, float z)
        {
            // 자리가 든 지형 장 이름
            Vector2Int tile = TileOf(x, z);
            string name = TileName(tile.x, tile.y);
            Terrain ground = Array.Find(Terrain.activeTerrains, t => t.name == name);
            return ground != null ? ground.transform.position.y + ground.SampleHeight(new Vector3(x, 0f, z)) : 0f;
        }
        #endregion

        #region WrongPacks - 씬의 적 자리에서 어긋난 것: 겹치는 자리 id, 씬에 없는 무리를 가리키는 의뢰
        static IEnumerable<string> WrongPacks()
        {
            // 씬의 바깥 적 자리 id
            FieldView field = FindFirstObjectByType<FieldView>();
            if (field == null)
                return new[] { "씬에 Field(FieldView)가 없음" };

            string[] ids = field.SpawnPoints.Select(p => p.Id).ToArray();
            return ids.GroupBy(id => id).Where(g => g.Count() > 1).Select(g => $"적 자리 id 겹침 {g.Key}")
                .Concat(AssetDatabase.FindAssets("t:QuestSO").Select(guid => AssetDatabase.LoadAssetAtPath<QuestSO>(AssetDatabase.GUIDToAssetPath(guid)))
                    .SelectMany(quest => quest.Packs.Except(ids).Select(pack => $"의뢰 {quest.Id}의 무리 {pack}가 씬에 없음")));
        }
        #endregion
    }
}
