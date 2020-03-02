Shader "Custom/Mask" {
    Properties {
        _Stencil ("Stencil ID", Float) = 0
         _StencilOp ("Stencil Operation", Float) = 0
         _StencilWriteMask ("Stencil Write Mask", Float) = 255
         _StencilReadMask ("Stencil Read Mask", Float) = 255
        _StencilComp ("Stencil Comparison", Float) = 8

        _ColorMask ("Color Mask", Float) = 15
    }
   SubShader {
   //In the Tags section we define different properties for the subshader.
      Tags
      {
         //The main geometry render in the Geometry Pass. By Changing the Geometry pass to -1 we make sure it renders first.
         "Queue" = "Geometry-1"
      }
         //The ZWrite On value turns on the render to Z-buffer. It's needed for proper sorting of the rendered passes.
         ZWrite On

         //We don’t want to render the color pass; ColorMask 0 will do the trick.
         ColorMask 0

         Pass {}
   }
}