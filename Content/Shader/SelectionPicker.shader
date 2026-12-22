Shader "Hidden/ProBuilder/SelectionPicker"
{
    Properties {}

    SubShader
    {
        Tags { "ProBuilderPicker"="EdgePass" }
        ZTest LEqual
        ZWrite On
        Cull Off
        Blend Off

        UsePass "Hidden/ProBuilder/EdgePicker/EDGES"
    }

    SubShader
    {
        Tags { "ProBuilderPicker"="VertexPass" }
        ZTest LEqual
        ZWrite On
        Cull Off
        Blend Off

        UsePass "Hidden/ProBuilder/VertexPicker/VERTICES"
    }

    SubShader
    {
        Tags { "ProBuilderPicker"="Base" }
        ZTest LEqual
        ZWrite On
        Cull Back
        Blend Off

        UsePass "Hidden/ProBuilder/FacePicker/BASE"
    }
}
