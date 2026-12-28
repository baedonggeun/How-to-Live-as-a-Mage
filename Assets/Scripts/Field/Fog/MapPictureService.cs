using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mage
{
    /// <summary>지도 그림 캡슐 (MonoBehaviour 아님. FieldState가 만들고 나갈 때 지움): 땅 지도의 색을 안개 지도가 밝힌 칸에만 칠한 그림 하나. 메뉴 지도와 미니맵이 같은 그림을 보임. 처음에 한 번 다 칠하고, 그 뒤로는 새로 밝힌 칸만 칠함</summary>
    public sealed partial class MapPictureService : IDisposable
    {
        /// <summary>안개 칸 하나를 나눈 점 수 (한 줄. 칸 16m면 한 점이 8m)</summary>
        const int Detail = 2;

        /// <summary>안 밝힌 곳 색</summary>
        static readonly Color32 HiddenColor = new(18, 20, 24, 230);

        /// <summary>바다 색</summary>
        static readonly Color32 SeaColor = new(44, 74, 98, 255);

        /// <summary>깊은 물 색 (호수·강)</summary>
        static readonly Color32 WaterColor = new(66, 108, 138, 255);

        /// <summary>얕은 물 색</summary>
        static readonly Color32 ShallowColor = new(92, 136, 156, 255);

        /// <summary>진흙 색</summary>
        static readonly Color32 MudColor = new(84, 74, 54, 255);

        /// <summary>뜨거운 땅 색</summary>
        static readonly Color32 HotColor = new(126, 66, 44, 255);

        /// <summary>용암 색</summary>
        static readonly Color32 LavaColor = new(214, 92, 34, 255);

        /// <summary>땅 번호마다의 색 (서쪽 숲, 가운데 숲, 동쪽 숲, 온천 기슭, 드라이어드 숲, 언덕 들, 벼랑길, 골짜기, 갈대 늪, 화산, 하늘섬 산, 큰 늪)</summary>
        static readonly Color32[] LandColors =
        {
            new(98, 122, 80, 255), new(106, 132, 86, 255), new(94, 118, 84, 255), new(142, 130, 104, 255),
            new(62, 96, 66, 255), new(146, 150, 96, 255), new(134, 130, 116, 255), new(116, 118, 124, 255),
            new(124, 132, 90, 255), new(92, 82, 80, 255), new(206, 212, 218, 255), new(82, 98, 74, 255),
        };

        /// <summary>안개 지도</summary>
        readonly FogMapService _fog;

        /// <summary>땅 지도</summary>
        readonly LandMapService _land;

        /// <summary>안개 지도가 새로 밝힌 칸 중 칠한 수</summary>
        int _painted;

        /// <summary>지도 그림 (안개 지도와 같은 네모를 덮음)</summary>
        public Texture2D Texture { get; }

        #region MapPictureService - 안개 지도와 땅 지도를 받아 그림을 만들고 앞서 밝힌 칸까지 칠함
        /// <param name="fog">안개 지도</param>
        /// <param name="land">땅 지도</param>
        public MapPictureService(FogMapService fog, LandMapService land)
        {
            _fog = fog ?? throw new ArgumentNullException(nameof(fog));
            _land = land ?? throw new ArgumentNullException(nameof(land));
            Texture = new Texture2D(fog.Width * Detail, fog.Height * Detail, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            Paint(false);
        }
        #endregion

        #region Paint - 그림을 처음부터 다 칠함 (안 밝힌 칸은 안개 색)
        /// <param name="all">안 밝힌 칸도 땅 색으로 칠할지 (디버그 진입점만 켬)</param>
        void Paint(bool all)
        {
            // 그림의 점 (아래 줄부터)
            var pixels = new Color32[Texture.width * Texture.height];
            for (int y = 0; y < Texture.height; y++)
                for (int x = 0; x < Texture.width; x++)
                    pixels[y * Texture.width + x] = all || _fog.IsRevealed(x / Detail, y / Detail) ? ColorAt(x, y) : HiddenColor;
            Texture.SetPixels32(pixels);
            Texture.Apply(false);
            _painted = _fog.Opened.Count;
        }
        #endregion

        #region Refresh - 새로 밝힌 칸을 칠함 (없으면 아무것도 안 함. 지도가 보일 때마다 부름)
        public void Refresh()
        {
            if (_painted == _fog.Opened.Count) return;
            for (; _painted < _fog.Opened.Count; _painted++)
            {
                // 밝힌 칸의 왼쪽 아래 점
                int left = _fog.Opened[_painted] % _fog.Width * Detail;
                int bottom = _fog.Opened[_painted] / _fog.Width * Detail;
                for (int y = bottom; y < bottom + Detail; y++)
                    for (int x = left; x < left + Detail; x++)
                        Texture.SetPixel(x, y, ColorAt(x, y));
            }
            Texture.Apply(false);
        }
        #endregion

        #region ColorAt - 그 점의 땅 색 (바닥이 물·진흙·뜨거운 땅·용암이면 그 색)
        /// <param name="x">가로 점</param>
        /// <param name="y">세로 점</param>
        Color32 ColorAt(int x, int y)
        {
            // 점 가운데 자리
            var at = new Vector3(
                _fog.Area.xMin + (x + 0.5f) * FogMapService.CellSize / Detail, 0f,
                _fog.Area.yMin + (y + 0.5f) * FogMapService.CellSize / Detail);
            // 땅 번호
            int land = _land.LandAt(at);
            if (land >= LandColors.Length) return SeaColor;
            return _land.GroundAt(at) switch
            {
                GroundKind.DeepWater => WaterColor,
                GroundKind.ShallowWater => ShallowColor,
                GroundKind.Mud => MudColor,
                GroundKind.Hot => HotColor,
                GroundKind.Lava => LavaColor,
                _ => LandColors[land],
            };
        }
        #endregion

        #region Dispose - 만든 그림을 지움
        public void Dispose()
        {
            if (Texture != null) Object.Destroy(Texture);
        }
        #endregion
    }
}
