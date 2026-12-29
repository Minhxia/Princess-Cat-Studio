// Se dibujan varias copias de la silueta original del objeto, desplazadas en espacio de pantalla.
// En vez de ensanchar la geometría según sus normales, se desplaza cada copia hacia uno de los 8
// vecinos del píxel original. Con stencil se descartan los píxeles de la silueta original,
// dejando visible un borde alrededor, un contorno de grosor constante en píxeles.
Shader "Custom/PickupOutlineStencil"
{
    // del material
    Properties
    {
        _OutlineColor ("Outline Color", Color) = (0.8, 0.8, 0.8, 1) // color
        _OutlinePixels ("Outline Pixels", Range(0, 1)) = 1         // grosor en píxeles de la Render Texture

        // propiedades configuradas desde PickupOutline para cada renderizador
        [HideInInspector] _UseMeshOffsets ("Use Mesh Offsets", Float) = 0
        [HideInInspector] _OutlineOffset ("Outline Offset", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque" // shader opaco
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry+500" // 2500, para que se pinte después de la máscara stencil
        }

        Pass
        {
            Name "PickupOutline"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Cull Off        // dibuja ambas caras de la copia de la malla
            ZTest LEqual    // el contorno sigue respetando los obstáculos del escenario
            ZWrite Off      // no modifica el búfer de profundidad

            // se dibuja fuera de la silueta original marcada por la máscara
            // en el área interior, el stencil tiene el valor 1 y estos píxeles se descartan
            Stencil
            {
                Ref 1
                ReadMask 1    // sólo se comprueba el bit utilizado por nuestra máscara
                Comp NotEqual // donde la máscara no ha marcado la silueta
                Pass Keep    // no se modifica el valor del stencil
            }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // valores que se reciben del material y los que configura el script PickupOutline
            CBUFFER_START(UnityPerMaterial)
                float4 _OutlineColor;
                float4 _OutlineOffset;
                float _OutlinePixels;
                float _UseMeshOffsets;
            CBUFFER_END

            // espacio del objeto
            struct Attributes
            {
                float4 positionOS : POSITION; // posición del vértice en coordenadas locales
                float2 offset : TEXCOORD0;     // UV reutilizado para guardar la dirección de la copia
            };

            // espacio clip
            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
            };

            // se desplaza la copia de la silueta en espacio de pantalla
            Varyings Vert(Attributes input)
            {
                Varyings output;
                // posición original del vértice en el espacio clip
                float4 positionHCS = TransformObjectToHClip(input.positionOS.xyz);

                // si se utiliza la malla auxiliar, la dirección se obtiene de sus UV
                // en el otro caso se toma la dirección que se ha asignado al renderizador
                // no se usan las normales del vértice para desplazar la silueta
                float2 direction = _UseMeshOffsets > 0.5
                    ? input.offset : _OutlineOffset.xy;

                // se obtiene la resolución real del renderizado (la de la Render Texture),
                // no la resolución de la ventana del juego, para que el grosor sea constante
                float2 screenSize = max(GetScaledScreenParams().xy, float2(1.0, 1.0));
                // se convierte el desplazamiento de píxeles a coordenadas normalizadas de pantalla
                // se multiplica por 2 porque sus coordenadas recorren el intervalo de -1 a 1
                float2 offsetNDC = 2.0 * direction * _OutlinePixels / screenSize;

                // se multiplica por w para pasar de coordenadas normalizadas a espacio clip
                // cuando se haga la división por w, el desplazamiento en pantalla será el mismo
                // independientemente de lo lejos o cerca que esté el objeto de la cámara
                positionHCS.xy += offsetNDC * positionHCS.w;

                // sólo se modifican las coordenadas x e y; se conserva la profundidad original
                // para que el contorno siga respetando los obstáculos
                output.positionHCS = positionHCS;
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
