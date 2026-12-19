// Tele vieja con estática. Pensado para un RawImage de UI (funciona en cualquier pipeline).
// Mantiene el nombre "Custom/RetroGlitch" para que tu material siga funcionando.
Shader "Custom/RetroGlitch"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Intensity ("Glitch Intensity", Range(0,1)) = 0
        _Scanlines ("Scanlines", Range(0,1)) = 0.5
        _RGBSplit ("RGB Split", Range(0,0.05)) = 0.01
        _Noise ("Noise", Range(0,1)) = 0.3
        _BlockShift ("Distortion", Range(0,0.3)) = 0.1
        _Fade ("Fade To Static", Range(0,1)) = 0
        _PixelRes ("Pixel Resolution", Vector) = (320,180,0,0)
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            sampler2D _MainTex;
            float _Intensity;
            float _Scanlines;
            float _RGBSplit;
            float _Noise;
            float _BlockShift;
            float _Fade;
            float4 _PixelRes; // x=ancho, y=alto (lo rellena el controlador)

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float hash11(float n)
            {
                return frac(sin(n) * 43758.5453);
            }

            float hash21(float2 p)
            {
                return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float I = _Intensity;

                // Reloj de la estática: 30 fotogramas por segundo
                float tq = fmod(floor(_Time.y * 30.0), 1000.0);

                // 1) Pérdida de sincronía vertical: la imagen "salta" hacia arriba/abajo
                float jump = step(0.82, hash11(tq * 0.37));
                uv.y = frac(uv.y + jump * (hash11(tq) - 0.5) * 0.5 * I);

                // 2) Banda de interferencia que sube por la pantalla
                float barPos = frac(_Time.y * 0.35);
                float bar = smoothstep(0.12, 0.0, abs(uv.y - barPos));
                uv.x += bar * sin(uv.y * 120.0 + _Time.y * 30.0) * _BlockShift * 0.4 * I;

                // 3) Ondulación horizontal + temblor por líneas
                uv.x += sin(uv.y * 35.0 + _Time.y * 18.0) * 0.004 * I;
                float row = floor(uv.y * _PixelRes.y);
                uv.x += (hash21(float2(row, tq)) - 0.5) * 0.012 * I;

                // 4) Separación RGB (más fuerte dentro de la banda)
                float split = _RGBSplit * I * (1.0 + bar * 3.0);
                float r = tex2D(_MainTex, uv + float2(split, 0)).r;
                float g = tex2D(_MainTex, uv).g;
                float b = tex2D(_MainTex, uv - float2(split, 0)).b;
                float3 col = float3(r, g, b);

                // 5) Menos color, como una tele vieja
                float luma = dot(col, float3(0.299, 0.587, 0.114));
                col = lerp(col, float3(luma, luma, luma), 0.5 * I);

                // 6) Scanlines (una por fila de píxeles de la vista)
                float scan = sin(uv.y * _PixelRes.y * 3.14159265) * 0.5 + 0.5;
                col *= 1.0 - scan * _Scanlines * I * 0.5;

                // 7) Nieve/estática: grano un poco más grueso que el píxel
                float2 cell = floor(uv * _PixelRes.xy * 0.5);
                float snow = hash21(cell + float2(tq * 17.3, tq * 5.9));
                col += (snow - 0.5) * _Noise * I;

                // 8) Brillo de la banda y parpadeo general
                col += bar * 0.18 * I;
                col *= 1.0 + (hash11(tq * 5.3) - 0.5) * 0.25 * I;

                // 9) Viñeta
                float2 d = i.uv - 0.5;
                col *= 1.0 - dot(d, d) * 1.2 * I;

                // 10) Final: toda la pantalla se convierte en estática pura
                float3 staticCol = float3(snow, snow, snow) * 0.85;
                col = lerp(col, staticCol, _Fade);

                return fixed4(saturate(col), 1);
            }
            ENDCG
        }
    }
}