// 섬 지형의 먼 데 (유니티가 바닥을 뭉쳐 둔 그림 한 장으로 그림. 바위와 넓은 얼룩은 가까운 데와 같음)
Shader "Hidden/Mage/Ground (Base Pass)"
{
    Properties
    {
        [NoScaleOffset] _NoiseTex("무늬 (물의 것과 같음)", 2D) = "grey" {}
        [NoScaleOffset] _RockTex("바위 색과 높이", 2D) = "grey" {}
        [NoScaleOffset] _RockNormal("바위 결", 2D) = "bump" {}
        _RockSize("바위 무늬 한 장의 너비 (m)", Float) = 7
        _Volcano("화산 가운데 (동, 북), 검은 바위까지의 거리, 옅어지는 거리 (m)", Vector) = (0, 0, 0, 1)
        [HideInInspector] _MainTex("BaseMap", 2D) = "grey" {}
        [HideInInspector] _BaseColor("Main Color", Color) = (1, 1, 1, 1)
        [HideInInspector] _TerrainHolesTexture("Holes", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "Queue" = "Geometry-100" "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex SplatmapVert
            #pragma fragment GroundFragment
            #pragma multi_compile_fragment __ _ALPHATEST_ON
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nomatrices nolightprobe nolightmap
            #include_with_pragmas "LandPragmas.hlsl"
            #define TERRAIN_SPLAT_BASEPASS 1
            #include "Ground.hlsl"
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Terrain/Lit/SHADOWCASTER"
        UsePass "Universal Render Pipeline/Terrain/Lit/DEPTHONLY"
        UsePass "Universal Render Pipeline/Terrain/Lit/DEPTHNORMALS"
        UsePass "Universal Render Pipeline/Terrain/Lit/SCENESELECTIONPASS"
        UsePass "Hidden/Nature/Terrain/Utilities/PICKING"
    }
}
