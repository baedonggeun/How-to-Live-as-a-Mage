using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    // 먼 곳 안개와 땅에 깔린 낮은 안개: 셈한 정도와 빛을 셰이더에 넣음 (거리와 높이에 따른 식은 Sky.hlsl). 낮은 안개는 언덕 위든 골짜기든 바로 아래 땅에서 재야 해서, 들어올 때 지형 높이를 성긴 지도로 옮겨 둠
    public sealed partial class SkyController
    {
        /// <summary>땅 높이 지도 한 칸의 너비 (m)</summary>
        const float GroundCell = 8f;

        /// <summary>바다 물낯의 높이 (m. 바다 위에서는 바닥이 아니라 물낯에서 잼)</summary>
        const float SeaLevel = 0f;

        /// <summary>전역 셰이더 값: 땅을 비추는 조명이 있는 쪽, 먼 곳 안개</summary>
        static readonly int SkyLampId = Shader.PropertyToID("_SkyLamp");

        /// <summary>전역 셰이더 값: 낮은 안개의 빛, 낮은 안개</summary>
        static readonly int SkyMistId = Shader.PropertyToID("_SkyMist");

        /// <summary>전역 셰이더 값: 낮은 안개가 조명 쪽에서 더 내는 빛</summary>
        static readonly int SkyMistGlowId = Shader.PropertyToID("_SkyMistGlow");

        /// <summary>전역 셰이더 값: 땅 높이 지도, 그 자리</summary>
        static readonly int SkyGroundId = Shader.PropertyToID("_SkyGround"), SkyGroundPlaceId = Shader.PropertyToID("_SkyGroundPlace");

        /// <summary>먼 곳 안개의 세기 (0 = 끔, 1 = 정한 만큼)</summary>
        [SerializeField, Min(0f)] float _hazeStrength = 1f;

        /// <summary>낮은 안개의 세기 (0 = 끔, 1 = 정한 만큼)</summary>
        [SerializeField, Min(0f)] float _mistStrength = 1f;

        /// <summary>땅 높이 지도 (칸마다 m. 들어올 때 만듦)</summary>
        Texture2D _groundMap;

        /// <summary>땅 높이 지도의 남서쪽 구석 (x = 동쪽, y = 북쪽, m)</summary>
        Vector2 _groundCorner;

        #region InitFog - 지형 높이를 성긴 지도로 옮겨 셰이더에 넣음 (지형이 없으면 물낯 높이의 평평한 땅)
        /// <param name="terrains">지형 (비어 있어도 됨)</param>
        void InitFog(IReadOnlyList<Terrain> terrains)
        {
            if (terrains == null) throw new ArgumentNullException(nameof(terrains));
            // 지형을 다 담는 네모의 남서쪽 구석과 북동쪽 구석 (x = 동쪽, y = 북쪽)
            var from = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 to = -from;
            foreach (Terrain terrain in terrains)
            {
                Vector3 corner = terrain.transform.position, size = terrain.terrainData.size;
                from = Vector2.Min(from, new Vector2(corner.x, corner.z));
                to = Vector2.Max(to, new Vector2(corner.x + size.x, corner.z + size.z));
            }
            if (terrains.Count == 0) (from, to) = (Vector2.zero, Vector2.one * GroundCell);
            // 칸 수와 칸마다의 높이 (지형 장이 없는 데는 물낯)
            int width = Mathf.RoundToInt((to.x - from.x) / GroundCell), depth = Mathf.RoundToInt((to.y - from.y) / GroundCell);
            var heights = new float[width * depth];
            Array.Fill(heights, SeaLevel);
            foreach (Terrain terrain in terrains)
            {
                TerrainData data = terrain.terrainData;
                Vector3 corner = terrain.transform.position;
                // 이 장의 한 줄 칸 수와 첫 칸
                int cells = Mathf.RoundToInt(data.size.x / GroundCell);
                int left = Mathf.RoundToInt((corner.x - from.x) / GroundCell), near = Mathf.RoundToInt((corner.z - from.y) / GroundCell);
                for (int z = 0; z < cells; z++)
                for (int x = 0; x < cells; x++)
                    heights[(near + z) * width + left + x] = Mathf.Max(SeaLevel, corner.y + data.GetInterpolatedHeight((x + 0.5f) / cells, (z + 0.5f) / cells));
            }
            _groundMap = new Texture2D(width, depth, TextureFormat.RFloat, false, true) { name = "SkyGround", wrapMode = TextureWrapMode.Clamp };
            _groundMap.SetPixelData(heights, 0);
            _groundMap.Apply(false, true);
            _groundCorner = from;
            Shader.SetGlobalTexture(SkyGroundId, _groundMap);
            Shader.SetGlobalVector(SkyGroundPlaceId, new Vector4(from.x, from.y, 1f / (to.x - from.x), 1f / (to.y - from.y)));
        }
        #endregion

        #region ApplyFog - 안개 둘을 셰이더에 넣음
        /// <param name="look">하늘과 빛</param>
        void ApplyFog(in SkySpec look)
        {
            Shader.SetGlobalVector(SkyLampId, With(look.LampFrom, Mathf.Clamp01(look.Haze * _hazeStrength)));
            Shader.SetGlobalVector(SkyMistId, With(look.MistLight, Mathf.Clamp01(look.Mist * _mistStrength)));
            Shader.SetGlobalVector(SkyMistGlowId, look.MistGlow);
        }
        #endregion
    }
}
