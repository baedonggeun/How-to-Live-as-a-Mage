// 섬 지형 (칠하기는 Ground.hlsl). 그림자·깊이는 URP 지형 셰이더 것을 씀
Shader "Mage/Ground"
{
    Properties
    {
        [NoScaleOffset] _NoiseTex("무늬 (물의 것과 같음)", 2D) = "grey" {}
        [NoScaleOffset] _RockTex("바위 색과 높이", 2D) = "grey" {}
        [NoScaleOffset] _RockNormal("바위 결", 2D) = "bump" {}
        _RockSize("바위 무늬 한 장의 너비 (m)", Float) = 7
        _Volcano("화산 가운데 (동, 북), 검은 바위까지의 거리, 옅어지는 거리 (m)", Vector) = (0, 0, 0, 1)
        [HideInInspector] [PerRendererData] _NumLayersCount("Total Layer Count", Float) = 1.0
        [HideInInspector] _Control("Control (RGBA)", 2D) = "red" {}
        [HideInInspector] _Splat3("_Splat3", 2D) = "grey" {}
        [HideInInspector] _Normal3("_Normal3", 2D) = "bump" {}
        [HideInInspector] _Mask3("_Mask3", 2D) = "grey" {}
        [HideInInspector] _Splat2("_Splat2", 2D) = "grey" {}
        [HideInInspector] _Normal2("_Normal2", 2D) = "bump" {}
        [HideInInspector] _Mask2("_Mask2", 2D) = "grey" {}
        [HideInInspector] _Splat1("_Splat1", 2D) = "grey" {}
        [HideInInspector] _Normal1("_Normal1", 2D) = "bump" {}
        [HideInInspector] _Mask1("_Mask1", 2D) = "grey" {}
        [HideInInspector] _Splat0("_Splat0", 2D) = "grey" {}
        [HideInInspector] _Normal0("_Normal0", 2D) = "bump" {}
        [HideInInspector] _Mask0("_Mask0", 2D) = "grey" {}
        [HideInInspector] [Gamma] _Metallic0("_Metallic0", Range(0.0, 1.0)) = 0.0
        [HideInInspector] _Smoothness0("_Smoothness0", Range(0.0, 1.0)) = 0.0
        [HideInInspector] [Gamma] _Metallic1("_Metallic1", Range(0.0, 1.0)) = 0.0
        [HideInInspector] _Smoothness1("_Smoothness1", Range(0.0, 1.0)) = 0.0
        [HideInInspector] [Gamma] _Metallic2("_Metallic2", Range(0.0, 1.0)) = 0.0
        [HideInInspector] _Smoothness2("_Smoothness2", Range(0.0, 1.0)) = 0.0
        [HideInInspector] [Gamma] _Metallic3("_Metallic3", Range(0.0, 1.0)) = 0.0
        [HideInInspector] _Smoothness3("_Smoothness3", Range(0.0, 1.0)) = 0.0
        [HideInInspector] _MainTex("BaseMap", 2D) = "grey" {}
        [HideInInspector] _BaseColor("Main Color", Color) = (1, 1, 1, 1)
        [HideInInspector] _TerrainHolesTexture("Holes", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "Queue" = "Geometry-100" "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "False" "TerrainCompatible" = "True" }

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
            #include "Ground.hlsl"
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Terrain/Lit/SHADOWCASTER"
        UsePass "Universal Render Pipeline/Terrain/Lit/DEPTHONLY"
        UsePass "Universal Render Pipeline/Terrain/Lit/DEPTHNORMALS"
        UsePass "Universal Render Pipeline/Terrain/Lit/SCENESELECTIONPASS"
        UsePass "Hidden/Nature/Terrain/Utilities/PICKING"
    }

    Dependency "AddPassShader" = "Hidden/Mage/Ground (Add Pass)"
    Dependency "BaseMapShader" = "Hidden/Mage/Ground (Base Pass)"
    Dependency "BaseMapGenShader" = "Hidden/Universal Render Pipeline/Terrain/Lit (Basemap Gen)"
}
