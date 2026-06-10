Shader "Custom/StencilWriter"
{
    Properties
    {
        _Color("Color", Color) = (1,1,1,1)
    }
        SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry-1" }
        Pass
        {
            Stencil
            {
                Ref 1
                Comp always
                Pass replace
            }

            ZWrite Off
            ColorMask 0 // Ничего не рисуем (только Stencil)
        }
    }
}
