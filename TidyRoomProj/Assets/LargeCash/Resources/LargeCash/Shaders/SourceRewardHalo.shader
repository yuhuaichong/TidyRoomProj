Shader "CashRings/SourceRewardHalo" {
    Properties {
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        GrabPass { "_RewardHaloBackdrop" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend One Zero
        ColorMask [_ColorMask]
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct varying { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; float4 grab:TEXCOORD1; fixed4 color:COLOR; };
            sampler2D _RewardHaloBackdrop;
            varying vert(appdata v){varying o;o.vertex=UnityObjectToClipPos(v.vertex);o.grab=ComputeGrabScreenPos(o.vertex);o.uv=v.uv;o.color=v.color;return o;}
            fixed4 frag(varying i):SV_Target {
                float radius=length(i.uv*2-1);clip(1-radius);
                float layers=clamp(97-ceil(radius*96),0,96);
                float3 backdrop=floor(tex2Dproj(_RewardHaloBackdrop,UNITY_PROJ_COORD(i.grab)).rgb*255+.5);
                // Source: 96 concentric fills, RGB(255,217,140), alpha byte 1.
                // RGBA8 blending moves one byte toward c only while the
                // distance exceeds 127.5. Resolve once before RGB565 output.
                float3 tint=float3(255,217,140);
                float3 up=min(layers,max(0,ceil(tint-backdrop-127.5)));
                float3 down=min(layers,max(0,ceil(backdrop-tint-127.5)));
                return fixed4((backdrop+(up-down)*step(.5,i.color.a))/255,1);
            }
            ENDCG
        }
    }
}
