// Se usa la técnica Inverted Hull, con stencil. Es decir, el shader dibuja una copia del objeto
// ligeramente ensanchada/más grande, y se descartan los píxeles de la silueta original, dejando
// visible un borde alrededor, un contorno.
Shader "Custom/PickupOutlineStencil"
{
    // del material
    Properties
    {
        _OutlineColor ("Outline Color", Color) = (0.8, 0.8, 0.8, 1)           // color
        _OutlineWidth ("Outline Width (world units)", Range(0, 0.02)) = 0.006 // grosor
        _MinOutlinePixels ("Min Outline Pixels", Range(0, 6)) = 3
    }

    SubShader
    {
        Tags { 
            "RenderType" = "Opaque"  // shader opaco
            "RenderPipeline" = "UniversalPipeline" 
            "Queue" = "Geometry+500" // 2500, para que se pinte después de la máscara stencil
        }

        Pass
        {
            Name "PickupOutline"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Cull Off        // dibuja ambas caras de la malla ensanchada
            ZTest LEqual    // el contorno sigue respetando los obstáculos del escenario
            ZWrite Off      // no modifica el búfer de profundidad

            // se dibuja fuera de la silueta original marcada por la máscara
            Stencil
            {
                Ref 1
                ReadMask 1
                Comp NotEqual
                Pass Keep
            }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // valores que se reciben desde el código del material (color y grosor)
            CBUFFER_START(UnityPerMaterial)
                float4 _OutlineColor;
                float _OutlineWidth;
                float _MinOutlinePixels;
            CBUFFER_END

            // espacio del objeto
            struct Attributes
            {
                float4 positionOS : POSITION;   // posición del vértice en coordenadas locales
                float3 normalOS : NORMAL;       // normal del vértice en coordenadas locales
            };

            // espacio clip
            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
            };

            // se ensancha la copia del objeto
            Varyings Vert(Attributes input)
            {
                Varyings output;

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                
                // posición original del vértice
                float4 originalHCS = TransformWorldToHClip(positionWS);
                // posición del vértice después de ensanchar la malla
                float4 expandedHCS = TransformWorldToHClip(positionWS + normalWS * _OutlineWidth);

                if (originalHCS.w > 0.0001 && expandedHCS.w > 0.0001)
                {
                    // resolución de renderizado
                    float2 screenSize = GetScaledScreenParams().xy;

                    // posiciones normalizadas en pantalla
                    float2 originalNDC = originalHCS.xy / originalHCS.w;
                    float2 expandedNDC = expandedHCS.xy / expandedHCS.w;

                    // se expresa el desplazamiento en píxeles
                    float2 offsetPixels =
                        (expandedNDC - originalNDC) * screenSize * 0.5;

                    float pixelDistance = length(offsetPixels);

                    // se aumenta el desplazamiento si es demasiado pequeño
                    if (pixelDistance > 0.0001 &&
                        pixelDistance < _MinOutlinePixels)
                    {
                        offsetPixels *= _MinOutlinePixels / pixelDistance;

                        expandedHCS.xy = (originalNDC +
                            offsetPixels * 2.0 / screenSize) * expandedHCS.w;
                    }
                }

                output.positionHCS = expandedHCS;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // se asigna el color sin iluminación, para que se distinga en zonas
                // oscuras pero no ilumine a su alrededor
                return half4(_OutlineColor.rgb, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
