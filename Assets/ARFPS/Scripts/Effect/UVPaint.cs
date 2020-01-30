// Decompiled with JetBrains decompiler
// Type: iRobi.UVPaint
// Assembly: iRobi, Version=1.0.6430.21931, Culture=neutral, PublicKeyToken=null
// MVID: 894DD7B3-8246-4FD0-AF8A-782452301728
// Assembly location: /Users/artilla/Dev/workspace/unity/testdecals/Assets/iRobi/UVPaint/Plugins/iRobi.dll

using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ARFPS
{
    public class UVPaint_Options
    {
    }

    public class IgnoreUVPaint : MonoBehaviour
    {
    }

    public class RestoreContainer : MonoBehaviour
    {
        public List<Dictionary<string, Texture>> Texture_by_Property = new List<Dictionary<string, Texture>>();
        public Texture[] Textures;
    }

    public class UVPaint : MonoBehaviour
  {
    private static UVPaint_Options option = (UVPaint_Options) null;
    private static float Decal_Size = 1f;
    private static bool is_TwoSided = false;
    private static float Angle_in_Degrees = 0.0f;
    private static Color Decal_Color = Color.white;
    private static float Normalized_Alpha = 1f;
    private static string Shader_Property_Name = "_MainTex";
    private static bool Edit_As_SharedMaterial = false;
    private static Vector4 UVPosition = new Vector4(0.0f, 0.0f, 1f, 1f);
    private static Shader PC;
    private static Shader PCTwoSides;
    private static Shader PCRestore;
    private static Material WorkMaterial;
    private static Texture2D emptyTexture;
    private static Renderer QuadRenderer;
    private static Transform QuadTransform;
    private static Shader EmptyShader;
    private static Shader IgnoreProjector;
    private static Projector projector;
    private static Camera newcam;
    private static Transform Dec;
    private static GameObject fix;
    private static List<string> Shader_Propeties;
    private static RenderTexture depth_Texture;
    private static Matrix4x4 texMatrix;
    private static Texture2D ug;
    private static float Normalized_Deep_Alpha;
    private static int FrameID;
    private static bool ColorStarted;
    private static bool AlphaStarted;

    [Obsolete("This Constructor has been deprecated. Use UVPaint.Create (GameObject TargetGameObject,Vector3 SpotPosition,Quaternion SpotRotation,Texture2D Decal, UVPaint Options[] ", true)]
    public static void Brush(GameObject TargetGameObject, Vector3 SpotPosition, Quaternion SpotRotation, Texture2D Decal, float Size, Color DecalColor)
    {
      UVPaint.Detect();
      UVPaint.CommonSet();
      UVPaint.Dec.gameObject.SetActive(true);
      UVPaint.Dec.position = SpotPosition;
      UVPaint.Dec.rotation = SpotRotation;
      UVPaint.projector.orthographicSize = 0.3f * Size;
      UVPaint.projector.material = UVPaint.GetMaterial(false);
      UVPaint.projector.material.color = DecalColor;
      UVPaint.projector.ignoreLayers = 0;
      UVPaint.newcam.orthographicSize = UVPaint.projector.orthographicSize;
      UVPaint.newcam.cullingMask = -1;
      Plane[] frustumPlanes = GeometryUtility.CalculateFrustumPlanes(UVPaint.newcam);
      int num = 32;
      Renderer[] componentsInChildren = TargetGameObject.GetComponentsInChildren<Renderer>();
      UVPaint.projector.gameObject.layer = 31;
      for (int index1 = 0; index1 < componentsInChildren.Length; ++index1)
      {
        if ((UnityEngine.Object) componentsInChildren[index1].GetComponent<IgnoreUVPaint>() == (UnityEngine.Object) null && GeometryUtility.TestPlanesAABB(frustumPlanes, componentsInChildren[index1].bounds))
        {
          int layer = componentsInChildren[index1].gameObject.layer;
          --num;
          componentsInChildren[index1].gameObject.layer = num;
          UVPaint.projector.ignoreLayers = ~(1 << num);
          UVPaint.newcam.cullingMask = int.MinValue | 1 << num;
          bool flag = false;
          RestoreContainer restoreContainer;
          if ((UnityEngine.Object) (restoreContainer = componentsInChildren[index1].GetComponent<RestoreContainer>()) == (UnityEngine.Object) null)
          {
            restoreContainer = componentsInChildren[index1].gameObject.AddComponent<RestoreContainer>();
            flag = true;
          }
          if (flag)
            restoreContainer.Textures = new Texture[componentsInChildren[index1].materials.Length];
          List<Shader> shaderList = new List<Shader>();
          for (int index2 = 0; index2 < componentsInChildren[index1].materials.Length; ++index2)
            shaderList.Add(componentsInChildren[index1].materials[index2].shader);
          for (int index2 = 0; index2 < componentsInChildren[index1].materials.Length; ++index2)
          {
            Shader shader = componentsInChildren[index1].materials[index2].shader;
            componentsInChildren[index1].materials[index2].shader = UVPaint.EmptyShader;
            for (int index3 = 0; index3 < componentsInChildren[index1].materials.Length; ++index3)
            {
              if ((UnityEngine.Object) componentsInChildren[index1].materials[index3] != (UnityEngine.Object) componentsInChildren[index1].materials[index2])
                componentsInChildren[index1].materials[index3].shader = UVPaint.IgnoreProjector;
            }
            if (!(bool) ((UnityEngine.Object) componentsInChildren[index1].materials[index2].mainTexture))
              componentsInChildren[index1].materials[index2].mainTexture = (Texture) new Texture2D(512, 512);
            if (flag)
              restoreContainer.Textures[index2] = componentsInChildren[index1].materials[index2].mainTexture;
            RenderTexture renderTexture = new RenderTexture(componentsInChildren[index1].materials[index2].mainTexture.width, componentsInChildren[index1].materials[index2].mainTexture.height, 24, RenderTextureFormat.Default);
            renderTexture.wrapMode = TextureWrapMode.Repeat;
            renderTexture.name = "TotalRen";
            UVPaint.projector.material.mainTexture = componentsInChildren[index1].materials[index2].mainTexture;
            UVPaint.projector.material.SetTexture("_Dec", (Texture) Decal);
            UVPaint.newcam.targetTexture = renderTexture;
            UVPaint.newcam.Render();
            if (componentsInChildren[index1].materials[index2].mainTexture.name.Equals("TotalRen") || componentsInChildren[index1].materials[index2].mainTexture.name.Equals("TotalFor"))
              UnityEngine.Object.Destroy((UnityEngine.Object) componentsInChildren[index1].materials[index2].mainTexture);
            componentsInChildren[index1].materials[index2].mainTexture = (Texture) renderTexture;
            componentsInChildren[index1].materials[index2].shader = shader;
            for (int index3 = 0; index3 < componentsInChildren[index1].materials.Length; ++index3)
              componentsInChildren[index1].materials[index3].shader = shaderList[index3];
          }
          componentsInChildren[index1].gameObject.layer = layer;
        }
      }
      UVPaint.projector.material = (Material) null;
      UVPaint.newcam.targetTexture = (RenderTexture) null;
      UVPaint.Dec.gameObject.SetActive(false);
    }

    public static void FIX(Renderer REN)
    {
      UVPaint.Detect();
      UVPaint.Dec.gameObject.SetActive(true);
      UVPaint.Dec.position = REN.gameObject.transform.position;
      UVPaint.Dec.rotation = REN.gameObject.transform.rotation;
      UVPaint.Dec.forward = -UVPaint.Dec.forward;
      UVPaint.Dec.Translate(-UVPaint.Dec.forward * 0.3f, Space.World);
      UVPaint.projector.orthographicSize = 0.3f;
      UVPaint.projector.material = UVPaint.GetMaterial(false);
      UVPaint.projector.ignoreLayers = 0;
      UVPaint.newcam.orthographicSize = UVPaint.projector.orthographicSize;
      UVPaint.newcam.cullingMask = -1;
      UVPaint.QuadTransform.gameObject.SetActive(true);
      UVPaint.QuadTransform.parent = UVPaint.Dec;
      UVPaint.QuadTransform.localScale = new Vector3(0.6f, 0.6f, 1f);
      UVPaint.QuadTransform.localPosition = new Vector3(0.0f, 0.0f, 1f);
      UVPaint.QuadTransform.localRotation = new Quaternion();
      int num1 = 32;
      UVPaint.projector.gameObject.layer = 31;
      int layer = REN.gameObject.layer;
      int num2 = num1 - 1;
      REN.gameObject.layer = num2;
      UVPaint.projector.ignoreLayers = ~(1 << num2);
      UVPaint.newcam.cullingMask = int.MinValue | 1 << num2;
      List<Shader> shaderList = new List<Shader>();
      for (int index = 0; index < REN.materials.Length; ++index)
        shaderList.Add(REN.materials[index].shader);
      for (int index1 = 0; index1 < REN.materials.Length; ++index1)
      {
        REN.materials[index1].shader = UVPaint.EmptyShader;
        for (int index2 = 0; index2 < REN.materials.Length; ++index2)
        {
          if ((UnityEngine.Object) REN.materials[index2] != (UnityEngine.Object) REN.materials[index1])
            REN.materials[index2].shader = UVPaint.IgnoreProjector;
        }
        if (!(bool) ((UnityEngine.Object) REN.materials[index1].mainTexture))
          REN.materials[index1].mainTexture = (Texture) new Texture2D(512, 512);
        RenderTexture renderTexture = new RenderTexture(REN.materials[index1].mainTexture.width, REN.materials[index1].mainTexture.width, 24, RenderTextureFormat.Default);
        renderTexture.wrapMode = TextureWrapMode.Repeat;
        if ((UnityEngine.Object) UVPaint.emptyTexture == (UnityEngine.Object) null)
          UVPaint.emptyTexture = Resources.Load("empty") as Texture2D;
        UVPaint.projector.material.SetTexture("_Dec", (Texture) UVPaint.emptyTexture);
        UVPaint.QuadRenderer.material.mainTexture = REN.materials[index1].mainTexture;
        UVPaint.newcam.enabled = true;
        UVPaint.projector.enabled = true;
        UVPaint.newcam.targetTexture = renderTexture;
        Texture2D texture2D = new Texture2D(REN.materials[index1].mainTexture.width, REN.materials[index1].mainTexture.width, TextureFormat.ARGB32, false);
        UVPaint.newcam.Render();
        RenderTexture.active = renderTexture;
        texture2D.ReadPixels(new Rect(0.0f, 0.0f, (float) renderTexture.width, (float) renderTexture.height), 0, 0);
        texture2D.name = "TotalFor";
        texture2D.Apply();
        UVPaint.newcam.targetTexture = (RenderTexture) null;
        RenderTexture.active = (RenderTexture) null;
        UnityEngine.Object.Destroy((UnityEngine.Object) renderTexture);
        if (REN.materials[index1].mainTexture.name.Equals("TotalRen"))
          UnityEngine.Object.Destroy((UnityEngine.Object) REN.materials[index1].mainTexture);
        REN.materials[index1].mainTexture = (Texture) texture2D;
        for (int index2 = 0; index2 < REN.materials.Length; ++index2)
          REN.materials[index2].shader = shaderList[index2];
      }
      REN.gameObject.layer = layer;
      UVPaint.QuadRenderer.material.mainTexture = (Texture) null;
      UVPaint.projector.material = (Material) null;
      UVPaint.newcam.targetTexture = (RenderTexture) null;
      UVPaint.Dec.gameObject.SetActive(false);
    }

    public static void FIX(Renderer REN, string PathToSaveImage)
    {
      UVPaint.Detect();
      UVPaint.Dec.gameObject.SetActive(true);
      UVPaint.Dec.position = REN.gameObject.transform.position;
      UVPaint.Dec.rotation = REN.gameObject.transform.rotation;
      UVPaint.Dec.forward = -UVPaint.Dec.forward;
      UVPaint.Dec.Translate(-UVPaint.Dec.forward * 0.3f, Space.World);
      UVPaint.projector.orthographicSize = 0.3f;
      UVPaint.projector.material = UVPaint.GetMaterial(false);
      UVPaint.projector.ignoreLayers = 0;
      UVPaint.newcam.orthographicSize = UVPaint.projector.orthographicSize;
      UVPaint.newcam.cullingMask = -1;
      UVPaint.QuadTransform.gameObject.SetActive(true);
      UVPaint.QuadTransform.parent = UVPaint.Dec;
      UVPaint.QuadTransform.localScale = new Vector3(0.6f, 0.6f, 1f);
      UVPaint.QuadTransform.localPosition = new Vector3(0.0f, 0.0f, 1f);
      UVPaint.QuadTransform.localRotation = new Quaternion();
      int num1 = 32;
      UVPaint.projector.gameObject.layer = 31;
      int layer = REN.gameObject.layer;
      int num2 = num1 - 1;
      REN.gameObject.layer = num2;
      UVPaint.projector.ignoreLayers = ~(1 << num2);
      UVPaint.newcam.cullingMask = int.MinValue | 1 << num2;
      RestoreContainer component = REN.GetComponent<RestoreContainer>();
      Material[] sharedMaterials = REN.sharedMaterials;
      if ((UnityEngine.Object) component != (UnityEngine.Object) null)
      {
        List<Shader> shaderList = new List<Shader>();
        for (int index = 0; index < sharedMaterials.Length; ++index)
          shaderList.Add(sharedMaterials[index].shader);
        for (int index1 = 0; index1 < sharedMaterials.Length; ++index1)
        {
          foreach (KeyValuePair<string, Texture> keyValuePair in component.Texture_by_Property[index1])
          {
            UVPaint.Shader_Property_Name = keyValuePair.Key;
            if (sharedMaterials[index1].HasProperty(UVPaint.Shader_Property_Name))
            {
              Texture texture = sharedMaterials[index1].GetTexture(UVPaint.Shader_Property_Name);
              sharedMaterials[index1].shader = UVPaint.EmptyShader;
              for (int index2 = 0; index2 < sharedMaterials.Length; ++index2)
              {
                if ((UnityEngine.Object) sharedMaterials[index2] != (UnityEngine.Object) sharedMaterials[index1])
                  sharedMaterials[index2].shader = UVPaint.IgnoreProjector;
              }
              if (!(bool) ((UnityEngine.Object) texture))
              {
                texture = (Texture) new Texture2D(512, 512);
                sharedMaterials[index1].SetTexture(UVPaint.Shader_Property_Name, texture);
              }
              RenderTexture renderTexture = new RenderTexture(texture.width, texture.width, 24, RenderTextureFormat.Default);
              renderTexture.wrapMode = TextureWrapMode.Repeat;
              UVPaint.QuadRenderer.material.mainTexture = texture;
              if ((UnityEngine.Object) UVPaint.emptyTexture == (UnityEngine.Object) null)
                UVPaint.emptyTexture = Resources.Load("empty") as Texture2D;
              UVPaint.projector.material.SetTexture("_Dec", (Texture) UVPaint.emptyTexture);
              UVPaint.newcam.enabled = true;
              UVPaint.projector.enabled = true;
              UVPaint.newcam.targetTexture = renderTexture;
              Texture2D tex = new Texture2D(texture.width, texture.width, TextureFormat.ARGB32, false);
              UVPaint.newcam.Render();
              RenderTexture.active = renderTexture;
              tex.ReadPixels(new Rect(0.0f, 0.0f, (float) renderTexture.width, (float) renderTexture.height), 0, 0);
              tex.name = "TotalFor";
              tex.Apply();
              UVPaint.newcam.targetTexture = (RenderTexture) null;
              RenderTexture.active = (RenderTexture) null;
              UnityEngine.Object.Destroy((UnityEngine.Object) renderTexture);
              if (texture.name.Equals("TotalRen"))
                UnityEngine.Object.Destroy((UnityEngine.Object) texture);
              byte[] png = tex.EncodeToPNG();
              if (!PathToSaveImage.EndsWith("/"))
                PathToSaveImage += "/";
              File.WriteAllBytes(PathToSaveImage + REN.name + UVPaint.Shader_Property_Name + (object) index1 + ".png", png);
              sharedMaterials[index1].SetTexture(UVPaint.Shader_Property_Name, (Texture) tex);
              for (int index2 = 0; index2 < sharedMaterials.Length; ++index2)
                sharedMaterials[index2].shader = shaderList[index2];
            }
          }
        }
      }
      REN.gameObject.layer = layer;
      UVPaint.QuadRenderer.material.mainTexture = (Texture) null;
      UVPaint.projector.material = (Material) null;
      UVPaint.newcam.targetTexture = (RenderTexture) null;
      UVPaint.Dec.gameObject.SetActive(false);
      UVPaint.Reset_All_Options();
    }

    private static void CommonSet()
    {
      FixRenDec.Fixed = false;
      if (!((UnityEngine.Object) UVPaint.fix != (UnityEngine.Object) null))
        return;
      UVPaint.fix = new GameObject("fixalldec");
      UnityEngine.Object.DontDestroyOnLoad((UnityEngine.Object) UVPaint.fix);
      UVPaint.fix.AddComponent<FixRenDec>();
    }

    private static void Detect()
    {
      if ((UnityEngine.Object) UVPaint.WorkMaterial == (UnityEngine.Object) null)
      {
        UVPaint.Shader_Propeties = new List<string>();
        UVPaint.QuadRenderer = GameObject.CreatePrimitive(PrimitiveType.Quad).GetComponent<Renderer>();
        UVPaint.QuadRenderer.gameObject.name = "UVPaint Quad Renderer";
        UVPaint.QuadRenderer.material = Resources.Load("UNLITmat") as Material;
        UVPaint.QuadTransform = UVPaint.QuadRenderer.GetComponent<Transform>();
        UnityEngine.Object.Destroy((UnityEngine.Object) UVPaint.QuadTransform.GetComponent<Collider>());
        UVPaint.QuadTransform.gameObject.AddComponent<IgnoreUVPaint>();
        UnityEngine.Object.DontDestroyOnLoad((UnityEngine.Object) UVPaint.QuadTransform);
        UVPaint.QuadTransform.gameObject.layer = 31;
        UVPaint.QuadTransform.gameObject.SetActive(false);
        UVPaint.EmptyShader = Resources.Load("emptyShader") as Shader;
        UVPaint.IgnoreProjector = Resources.Load("Ign") as Shader;
        UVPaint.Dec = new GameObject("UVPaint Decal Service").GetComponent<Transform>();
        UVPaint.Dec.gameObject.SetActive(false);
        UnityEngine.Object.DontDestroyOnLoad((UnityEngine.Object) UVPaint.Dec);
        UVPaint.depth_Texture = new RenderTexture(256, 256, 16, RenderTextureFormat.Depth);
        UVPaint.texMatrix = Matrix4x4.identity;
        UVPaint.texMatrix[0, 0] = 0.5f;
        UVPaint.texMatrix[1, 1] = 0.5f;
        UVPaint.texMatrix[2, 2] = 0.5f;
        UVPaint.texMatrix[0, 3] = 0.5f;
        UVPaint.texMatrix[1, 3] = 0.5f;
        UVPaint.texMatrix[2, 3] = 0.5f;
        UVPaint.ug = Resources.Load("ug") as Texture2D;
        UnityEngine.Object.DontDestroyOnLoad((UnityEngine.Object) UVPaint.ug);
        Shader.SetGlobalTexture("_FalloffTex", (Texture) UVPaint.ug);
        UVPaint.projector = UVPaint.Dec.gameObject.AddComponent<Projector>();
        UVPaint.projector.orthographic = true;
        UVPaint.projector.farClipPlane = 9999f;
        UVPaint.newcam = UVPaint.Dec.gameObject.AddComponent<Camera>();
        UVPaint.newcam.aspect = 1f;
        UVPaint.newcam.orthographic = true;
        UVPaint.newcam.clearFlags = CameraClearFlags.Color;
        UVPaint.Dec.gameObject.SetActive(true);
        ShadeCont component = (Resources.Load("ShadeCont") as GameObject).GetComponent<ShadeCont>();
        UVPaint.PC = component.PC;
        UVPaint.PCTwoSides = component.PCTwoSides;
        UVPaint.PCRestore = component.RestorePC;
        UVPaint.WorkMaterial = new Material(UVPaint.PC);
      }
      else
        Shader.SetGlobalTexture("_FalloffTex", (Texture) UVPaint.ug);
    }

    private static Material GetMaterial(bool TwoSides)
    {
      UVPaint.WorkMaterial.shader = !TwoSides ? UVPaint.PC : UVPaint.PCTwoSides;
      return UVPaint.WorkMaterial;
    }

    private static Material GetMaterialRestore()
    {
      UVPaint.WorkMaterial.shader = UVPaint.PCRestore;
      return UVPaint.WorkMaterial;
    }

    [Obsolete("This Constructor has been deprecated. Use UVPaint.Create (GameObject TargetGameObject,Vector3 SpotPosition,Quaternion SpotRotation,Texture2D Decal, UVPaint Options[] ", false)]
    public static void Create(GameObject TargetGameObject, Vector3 SpotPosition, Quaternion SpotRotation, Texture2D Decal, bool TwoSides, float Size, Color DecalColor)
    {
      UVPaint.Detect();
      UVPaint.CommonSet();
      UVPaint.Dec.gameObject.SetActive(true);
      UVPaint.Dec.position = SpotPosition;
      UVPaint.Dec.rotation = SpotRotation;
      UVPaint.Dec.Translate(-UVPaint.Dec.forward * 0.3f, Space.World);
      float num1 = 0.3f * Size;
      UVPaint.projector.orthographicSize = num1;
      UVPaint.projector.material = UVPaint.GetMaterial(TwoSides);
      UVPaint.projector.material.color = DecalColor;
      UVPaint.newcam.orthographicSize = UVPaint.projector.orthographicSize;
      float num2 = num1 * 2f;
      UVPaint.QuadTransform.gameObject.SetActive(true);
      UVPaint.QuadTransform.parent = UVPaint.Dec;
      UVPaint.QuadTransform.localScale = new Vector3(num2, num2, 1f);
      UVPaint.QuadTransform.localPosition = new Vector3(0.0f, 0.0f, 1f);
      UVPaint.QuadTransform.localRotation = new Quaternion();
      Plane[] frustumPlanes = GeometryUtility.CalculateFrustumPlanes(UVPaint.newcam);
      int num3 = 32;
      UVPaint.projector.gameObject.layer = 31;
      Renderer[] componentsInChildren = TargetGameObject.GetComponentsInChildren<Renderer>();
      for (int index1 = 0; index1 < componentsInChildren.Length; ++index1)
      {
        if ((UnityEngine.Object) componentsInChildren[index1].GetComponent<IgnoreUVPaint>() == (UnityEngine.Object) null && GeometryUtility.TestPlanesAABB(frustumPlanes, componentsInChildren[index1].bounds))
        {
          int layer = componentsInChildren[index1].gameObject.layer;
          --num3;
          componentsInChildren[index1].gameObject.layer = num3;
          UVPaint.projector.ignoreLayers = ~(1 << num3);
          UVPaint.newcam.cullingMask = int.MinValue | 1 << num3;
          bool flag = false;
          RestoreContainer restoreContainer;
          if ((UnityEngine.Object) (restoreContainer = componentsInChildren[index1].GetComponent<RestoreContainer>()) == (UnityEngine.Object) null)
          {
            restoreContainer = componentsInChildren[index1].gameObject.AddComponent<RestoreContainer>();
            flag = true;
          }
          if (componentsInChildren[index1].materials.Length == 1)
          {
            Shader shader = componentsInChildren[index1].material.shader;
            componentsInChildren[index1].material.shader = UVPaint.EmptyShader;
            if (!(bool) ((UnityEngine.Object) componentsInChildren[index1].material.mainTexture))
              componentsInChildren[index1].material.mainTexture = (Texture) new Texture2D(512, 512);
            if (flag)
            {
              restoreContainer.Textures = new Texture[1];
              restoreContainer.Textures[0] = componentsInChildren[index1].material.mainTexture;
            }
            RenderTexture renderTexture = new RenderTexture(componentsInChildren[index1].material.mainTexture.width, componentsInChildren[index1].material.mainTexture.height, 24, RenderTextureFormat.Default);
            renderTexture.name = "TotalRen";
            renderTexture.wrapMode = TextureWrapMode.Repeat;
            UVPaint.QuadRenderer.material.mainTexture = componentsInChildren[index1].material.mainTexture;
            UVPaint.projector.material.SetTexture("_Dec", (Texture) Decal);
            UVPaint.newcam.targetTexture = renderTexture;
            UVPaint.newcam.Render();
            if (componentsInChildren[index1].material.mainTexture.name.Equals("TotalRen") || componentsInChildren[index1].material.mainTexture.name.Equals("TotalFor"))
              UnityEngine.Object.Destroy((UnityEngine.Object) componentsInChildren[index1].material.mainTexture);
            componentsInChildren[index1].material.mainTexture = (Texture) renderTexture;
            componentsInChildren[index1].material.shader = shader;
          }
          else
          {
            if (flag)
              restoreContainer.Textures = new Texture[componentsInChildren[index1].materials.Length];
            List<Shader> shaderList = new List<Shader>();
            for (int index2 = 0; index2 < componentsInChildren[index1].materials.Length; ++index2)
              shaderList.Add(componentsInChildren[index1].materials[index2].shader);
            for (int index2 = 0; index2 < componentsInChildren[index1].materials.Length; ++index2)
            {
              Shader shader = componentsInChildren[index1].materials[index2].shader;
              componentsInChildren[index1].materials[index2].shader = UVPaint.EmptyShader;
              for (int index3 = 0; index3 < componentsInChildren[index1].materials.Length; ++index3)
              {
                if ((UnityEngine.Object) componentsInChildren[index1].materials[index3] != (UnityEngine.Object) componentsInChildren[index1].materials[index2])
                  componentsInChildren[index1].materials[index3].shader = UVPaint.IgnoreProjector;
              }
              if (!(bool) ((UnityEngine.Object) componentsInChildren[index1].materials[index2].mainTexture))
                componentsInChildren[index1].materials[index2].mainTexture = (Texture) new Texture2D(512, 512);
              if (flag)
                restoreContainer.Textures[index2] = componentsInChildren[index1].materials[index2].mainTexture;
              RenderTexture renderTexture = new RenderTexture(componentsInChildren[index1].materials[index2].mainTexture.width, componentsInChildren[index1].materials[index2].mainTexture.height, 24, RenderTextureFormat.Default);
              renderTexture.name = "TotalRen";
              renderTexture.wrapMode = TextureWrapMode.Repeat;
              UVPaint.QuadRenderer.material.mainTexture = componentsInChildren[index1].materials[index2].mainTexture;
              UVPaint.projector.material.SetTexture("_Dec", (Texture) Decal);
              UVPaint.newcam.targetTexture = renderTexture;
              UVPaint.newcam.Render();
              if (componentsInChildren[index1].materials[index2].mainTexture.name.Equals("TotalRen") || componentsInChildren[index1].materials[index2].mainTexture.name.Equals("TotalFor"))
                UnityEngine.Object.Destroy((UnityEngine.Object) componentsInChildren[index1].materials[index2].mainTexture);
              componentsInChildren[index1].materials[index2].mainTexture = (Texture) renderTexture;
              componentsInChildren[index1].materials[index2].shader = shader;
              for (int index3 = 0; index3 < componentsInChildren[index1].materials.Length; ++index3)
                componentsInChildren[index1].materials[index3].shader = shaderList[index3];
            }
          }
          UVPaint.newcam.enabled = false;
          componentsInChildren[index1].gameObject.layer = layer;
        }
      }
      UVPaint.QuadRenderer.material.mainTexture = (Texture) null;
      UVPaint.projector.material = (Material) null;
      UVPaint.newcam.targetTexture = (RenderTexture) null;
      UVPaint.Dec.gameObject.SetActive(false);
    }

    [Obsolete("This Constructor has been deprecated. Use UVPaint.Restore (GameObject TargetGameObject,Vector3 SpotPosition,Quaternion SpotRotation,Texture2D Decal, UVPaint Options[] ", false)]
    public static void Restore(GameObject TargetGameObject, Vector3 SpotPosition, Quaternion SpotRotation, Texture2D Decal, float Size, float Normalized_Alpha)
    {
      UVPaint.Detect();
      UVPaint.CommonSet();
      UVPaint.Dec.gameObject.SetActive(true);
      UVPaint.Dec.position = SpotPosition;
      UVPaint.Dec.rotation = SpotRotation;
      UVPaint.Dec.Translate(-UVPaint.Dec.forward * 0.3f, Space.World);
      float num1 = 0.3f * Size;
      UVPaint.projector.orthographicSize = num1;
      float num2 = num1 * 2f;
      UVPaint.QuadTransform.gameObject.SetActive(true);
      UVPaint.QuadTransform.parent = UVPaint.Dec;
      UVPaint.QuadTransform.localScale = new Vector3(num2, num2, 1f);
      UVPaint.QuadTransform.localPosition = new Vector3(0.0f, 0.0f, 1f);
      UVPaint.QuadTransform.localRotation = new Quaternion();
      UVPaint.projector.material = UVPaint.GetMaterialRestore();
      UVPaint.projector.material.color = new Color(1f, 1f, 1f, Normalized_Alpha);
      UVPaint.newcam.orthographicSize = UVPaint.projector.orthographicSize;
      Plane[] frustumPlanes = GeometryUtility.CalculateFrustumPlanes(UVPaint.newcam);
      int num3 = 32;
      UVPaint.projector.gameObject.layer = 31;
      Renderer[] componentsInChildren = TargetGameObject.GetComponentsInChildren<Renderer>();
      for (int index1 = 0; index1 < componentsInChildren.Length; ++index1)
      {
        if ((UnityEngine.Object) componentsInChildren[index1].GetComponent<IgnoreUVPaint>() == (UnityEngine.Object) null && GeometryUtility.TestPlanesAABB(frustumPlanes, componentsInChildren[index1].bounds))
        {
          RestoreContainer component = componentsInChildren[index1].GetComponent<RestoreContainer>();
          int layer = componentsInChildren[index1].gameObject.layer;
          --num3;
          componentsInChildren[index1].gameObject.layer = num3;
          UVPaint.projector.ignoreLayers = ~(1 << num3);
          UVPaint.newcam.cullingMask = int.MinValue | 1 << num3;
          if ((UnityEngine.Object) component != (UnityEngine.Object) null)
          {
            if (componentsInChildren[index1].materials.Length == 1)
            {
              Shader shader = componentsInChildren[index1].material.shader;
              componentsInChildren[index1].material.shader = UVPaint.EmptyShader;
              RenderTexture renderTexture = new RenderTexture(componentsInChildren[index1].material.mainTexture.width, componentsInChildren[index1].material.mainTexture.height, 24, RenderTextureFormat.Default);
              renderTexture.name = "TotalRen";
              renderTexture.wrapMode = TextureWrapMode.Repeat;
              UVPaint.QuadRenderer.material.mainTexture = componentsInChildren[index1].material.mainTexture;
              UVPaint.projector.material.SetTexture("_Dec", (Texture) Decal);
              UVPaint.projector.material.SetTexture("_OrigTex", component.Textures[0]);
              UVPaint.newcam.targetTexture = renderTexture;
              UVPaint.newcam.Render();
              if (componentsInChildren[index1].material.mainTexture.name.Equals("TotalRen") || componentsInChildren[index1].material.mainTexture.name.Equals("TotalFor"))
                UnityEngine.Object.Destroy((UnityEngine.Object) componentsInChildren[index1].material.mainTexture);
              componentsInChildren[index1].material.mainTexture = (Texture) renderTexture;
              componentsInChildren[index1].material.shader = shader;
            }
            else
            {
              List<Shader> shaderList = new List<Shader>();
              for (int index2 = 0; index2 < componentsInChildren[index1].materials.Length; ++index2)
                shaderList.Add(componentsInChildren[index1].materials[index2].shader);
              for (int index2 = 0; index2 < componentsInChildren[index1].materials.Length; ++index2)
              {
                Shader shader = componentsInChildren[index1].materials[index2].shader;
                componentsInChildren[index1].materials[index2].shader = UVPaint.EmptyShader;
                for (int index3 = 0; index3 < componentsInChildren[index1].materials.Length; ++index3)
                {
                  if ((UnityEngine.Object) componentsInChildren[index1].materials[index3] != (UnityEngine.Object) componentsInChildren[index1].materials[index2])
                    componentsInChildren[index1].materials[index3].shader = UVPaint.IgnoreProjector;
                }
                RenderTexture renderTexture = new RenderTexture(componentsInChildren[index1].materials[index2].mainTexture.width, componentsInChildren[index1].materials[index2].mainTexture.height, 24, RenderTextureFormat.Default);
                renderTexture.name = "TotalRen";
                renderTexture.wrapMode = TextureWrapMode.Repeat;
                UVPaint.QuadRenderer.material.mainTexture = componentsInChildren[index1].materials[index2].mainTexture;
                UVPaint.projector.material.SetTexture("_Dec", (Texture) Decal);
                UVPaint.projector.material.SetTexture("_OrigTex", component.Textures[index2]);
                UVPaint.newcam.targetTexture = renderTexture;
                UVPaint.newcam.Render();
                if (componentsInChildren[index1].materials[index2].mainTexture.name.Equals("TotalRen") || componentsInChildren[index1].materials[index2].mainTexture.name.Equals("TotalFor"))
                  UnityEngine.Object.Destroy((UnityEngine.Object) componentsInChildren[index1].materials[index2].mainTexture);
                componentsInChildren[index1].materials[index2].mainTexture = (Texture) renderTexture;
                componentsInChildren[index1].materials[index2].shader = shader;
                for (int index3 = 0; index3 < componentsInChildren[index1].materials.Length; ++index3)
                  componentsInChildren[index1].materials[index3].shader = shaderList[index3];
              }
            }
          }
          UVPaint.newcam.enabled = false;
          componentsInChildren[index1].gameObject.layer = layer;
        }
      }
      UVPaint.QuadRenderer.material.mainTexture = (Texture) null;
      UVPaint.projector.material = (Material) null;
      UVPaint.newcam.targetTexture = (RenderTexture) null;
      UVPaint.Dec.gameObject.SetActive(false);
    }

    public static void Restore(GameObject TargetGameObject, Vector3 SpotPosition, Quaternion SpotRotation, Texture2D Decal, params UVPaint_Options[] Options)
    {
      UVPaint.Detect();
      UVPaint.CommonSet();
      UVPaint.Dec.gameObject.SetActive(true);
      UVPaint.Dec.position = SpotPosition;
      UVPaint.Dec.rotation = SpotRotation;
      UVPaint.Dec.Translate(-UVPaint.Dec.forward * 0.3f, Space.World);
      float num1 = 0.3f * UVPaint.Decal_Size;
      UVPaint.projector.orthographicSize = num1;
      float num2 = num1 * 2f;
      UVPaint.QuadTransform.gameObject.SetActive(true);
      UVPaint.QuadTransform.parent = UVPaint.Dec;
      UVPaint.QuadTransform.localScale = new Vector3(num2, num2, 1f);
      UVPaint.QuadTransform.localPosition = new Vector3(0.0f, 0.0f, 1f);
      UVPaint.QuadTransform.localRotation = new Quaternion();
      UVPaint.projector.material = UVPaint.GetMaterialRestore();
      if (UVPaint.projector.material.HasProperty("_DeepAngle"))
        UVPaint.projector.material.SetFloat("_DeepAngle", UVPaint.Normalized_Deep_Alpha);
      UVPaint.projector.material.SetVector("_UVPosition", UVPaint.UVPosition);
      UVPaint.projector.material.color = new Color(1f, 1f, 1f, UVPaint.Decal_Color.a * UVPaint.Normalized_Alpha);
      UVPaint.newcam.orthographicSize = UVPaint.projector.orthographicSize;
      Plane[] frustumPlanes = GeometryUtility.CalculateFrustumPlanes(UVPaint.newcam);
      int num3 = 32;
      UVPaint.projector.gameObject.layer = 31;
      Renderer[] componentsInChildren = TargetGameObject.GetComponentsInChildren<Renderer>();
      if (Time.frameCount != UVPaint.FrameID)
      {
        UVPaint.newcam.cullingMask = -1;
        UVPaint.newcam.targetTexture = UVPaint.depth_Texture;
        UVPaint.newcam.Render();
        Shader.SetGlobalMatrix("_ShadowProjectionMatrix", UVPaint.texMatrix * UVPaint.newcam.projectionMatrix * UVPaint.newcam.worldToCameraMatrix);
        Shader.SetGlobalTexture("_ShadowMapTex", (Texture) UVPaint.depth_Texture);
        UVPaint.FrameID = Time.frameCount;
      }
      for (int index1 = 0; index1 < componentsInChildren.Length; ++index1)
      {
        if ((UnityEngine.Object) componentsInChildren[index1].GetComponent<IgnoreUVPaint>() == (UnityEngine.Object) null && GeometryUtility.TestPlanesAABB(frustumPlanes, componentsInChildren[index1].bounds))
        {
          RestoreContainer component = componentsInChildren[index1].GetComponent<RestoreContainer>();
          int layer = componentsInChildren[index1].gameObject.layer;
          --num3;
          componentsInChildren[index1].gameObject.layer = num3;
          UVPaint.projector.ignoreLayers = ~(1 << num3);
          UVPaint.newcam.cullingMask = int.MinValue | 1 << num3;
          Material[] materialArray = !UVPaint.Edit_As_SharedMaterial ? componentsInChildren[index1].materials : componentsInChildren[index1].sharedMaterials;
          if ((UnityEngine.Object) component != (UnityEngine.Object) null)
          {
            if (materialArray.Length == 1)
            {
              if (component.Texture_by_Property[0].ContainsKey(UVPaint.Shader_Property_Name) && (UnityEngine.Object) component.Texture_by_Property[0][UVPaint.Shader_Property_Name] != (UnityEngine.Object) null)
              {
                Shader shader = materialArray[0].shader;
                materialArray[0].shader = UVPaint.EmptyShader;
                Texture texture = materialArray[0].GetTexture(UVPaint.Shader_Property_Name);
                RenderTexture renderTexture = new RenderTexture(texture.width, texture.height, 24, RenderTextureFormat.Default);
                renderTexture.name = "TotalRen";
                renderTexture.wrapMode = TextureWrapMode.Repeat;
                UVPaint.QuadRenderer.material.mainTexture = texture;
                UVPaint.projector.material.SetTexture("_Dec", (Texture) Decal);
                UVPaint.projector.material.SetTexture("_OrigTex", component.Texture_by_Property[0][UVPaint.Shader_Property_Name]);
                UVPaint.projector.material.SetTexture("_MainTex", texture);
                UVPaint.newcam.targetTexture = renderTexture;
                UVPaint.newcam.Render();
                if (texture.name.Equals("TotalRen") || texture.name.Equals("TotalFor"))
                  UnityEngine.Object.Destroy((UnityEngine.Object) texture);
                materialArray[0].SetTexture(UVPaint.Shader_Property_Name, (Texture) renderTexture);
                materialArray[0].shader = shader;
              }
            }
            else
            {
              List<Shader> shaderList = new List<Shader>();
              for (int index2 = 0; index2 < materialArray.Length; ++index2)
                shaderList.Add(materialArray[index2].shader);
              for (int index2 = 0; index2 < materialArray.Length; ++index2)
              {
                if (component.Texture_by_Property[index2].ContainsKey(UVPaint.Shader_Property_Name) && (UnityEngine.Object) component.Texture_by_Property[index2][UVPaint.Shader_Property_Name] != (UnityEngine.Object) null)
                {
                  Shader shader = materialArray[index2].shader;
                  materialArray[index2].shader = UVPaint.EmptyShader;
                  Texture texture = materialArray[index2].GetTexture(UVPaint.Shader_Property_Name);
                  for (int index3 = 0; index3 < materialArray.Length; ++index3)
                  {
                    if ((UnityEngine.Object) materialArray[index3] != (UnityEngine.Object) materialArray[index2])
                      materialArray[index3].shader = UVPaint.IgnoreProjector;
                  }
                  RenderTexture renderTexture = new RenderTexture(texture.width, texture.height, 24, RenderTextureFormat.Default);
                  renderTexture.name = "TotalRen";
                  renderTexture.wrapMode = TextureWrapMode.Repeat;
                  UVPaint.QuadRenderer.material.mainTexture = texture;
                  UVPaint.projector.material.SetTexture("_Dec", (Texture) Decal);
                  UVPaint.projector.material.SetTexture("_OrigTex", component.Texture_by_Property[index2][UVPaint.Shader_Property_Name]);
                  UVPaint.projector.material.SetTexture("_MainTex", texture);
                  UVPaint.newcam.targetTexture = renderTexture;
                  UVPaint.newcam.Render();
                  if (texture.name.Equals("TotalRen") || texture.name.Equals("TotalFor"))
                    UnityEngine.Object.Destroy((UnityEngine.Object) texture);
                  materialArray[index2].SetTexture(UVPaint.Shader_Property_Name, (Texture) renderTexture);
                  materialArray[index2].shader = shader;
                }
                for (int index3 = 0; index3 < materialArray.Length; ++index3)
                  materialArray[index3].shader = shaderList[index3];
              }
            }
          }
          UVPaint.newcam.enabled = false;
          componentsInChildren[index1].gameObject.layer = layer;
        }
      }
      UVPaint.QuadRenderer.material.mainTexture = (Texture) null;
      UVPaint.projector.material = (Material) null;
      UVPaint.newcam.targetTexture = (RenderTexture) null;
      UVPaint.Dec.gameObject.SetActive(false);
      UVPaint.Reset_All_Options();
    }

    public static void SaveStateForRestore(GameObject TargetGameObject, params UVPaint_Options[] Options)
    {
      RestoreContainer[] componentsInChildren = TargetGameObject.GetComponentsInChildren<RestoreContainer>();
      for (int index1 = 0; index1 < componentsInChildren.Length; ++index1)
      {
        Renderer component = componentsInChildren[index1].GetComponent<Renderer>();
        Material[] materialArray = !UVPaint.Edit_As_SharedMaterial ? component.materials : component.sharedMaterials;
        for (int index2 = 0; index2 < materialArray.Length; ++index2)
        {
          if (componentsInChildren[index1].Texture_by_Property[index2].ContainsKey(UVPaint.Shader_Property_Name) && (UnityEngine.Object) componentsInChildren[index1].Texture_by_Property[index2][UVPaint.Shader_Property_Name] != (UnityEngine.Object) null)
          {
            Texture texture = materialArray[index2].GetTexture(UVPaint.Shader_Property_Name);
            if (texture.name.Equals("TotalRen"))
            {
              RenderTexture.active = texture as RenderTexture;
              Texture2D texture2D = new Texture2D(texture.width, texture.height);
              texture2D.ReadPixels(new Rect(0.0f, 0.0f, (float) texture.width, (float) texture.height), 0, 0);
              texture2D.Apply();
              texture2D.name = "TotalRest";
              if (componentsInChildren[index1].Texture_by_Property[index2][UVPaint.Shader_Property_Name].name.Equals("TotalRest"))
                UnityEngine.Object.Destroy((UnityEngine.Object) componentsInChildren[index1].Texture_by_Property[index2][UVPaint.Shader_Property_Name]);
              componentsInChildren[index1].Texture_by_Property[index2][UVPaint.Shader_Property_Name] = (Texture) texture2D;
            }
            else if (texture.name.Equals("TotalFor"))
            {
              texture.name = "TotalRest";
              if (componentsInChildren[index1].Texture_by_Property[index2][UVPaint.Shader_Property_Name].name.Equals("TotalRest"))
                UnityEngine.Object.Destroy((UnityEngine.Object) componentsInChildren[index1].Texture_by_Property[index2][UVPaint.Shader_Property_Name]);
              componentsInChildren[index1].Texture_by_Property[index2][UVPaint.Shader_Property_Name] = texture;
            }
          }
        }
      }
      UVPaint.Reset_All_Options();
    }

    public static void FullRestore(GameObject TargetGameObject, params UVPaint_Options[] Options)
    {
      RestoreContainer[] componentsInChildren = TargetGameObject.GetComponentsInChildren<RestoreContainer>();
      for (int index1 = 0; index1 < componentsInChildren.Length; ++index1)
      {
        Renderer component = componentsInChildren[index1].GetComponent<Renderer>();
        Material[] materialArray = !UVPaint.Edit_As_SharedMaterial ? component.materials : component.sharedMaterials;
        for (int index2 = 0; index2 < materialArray.Length; ++index2)
        {
          if (componentsInChildren[index1].Texture_by_Property[index2].ContainsKey(UVPaint.Shader_Property_Name) && (UnityEngine.Object) componentsInChildren[index1].Texture_by_Property[index2][UVPaint.Shader_Property_Name] != (UnityEngine.Object) null)
          {
            Texture texture1 = materialArray[index2].GetTexture(UVPaint.Shader_Property_Name);
            if (!texture1.name.Equals("TotalRest"))
            {
              if (texture1.name.Equals("TotalFor") || texture1.name.Equals("TotalRen"))
                UnityEngine.Object.Destroy((UnityEngine.Object) texture1);
              Dictionary<string, Texture> dictionary = componentsInChildren[index1].Texture_by_Property[index2];
              Texture texture2 = componentsInChildren[index1].Texture_by_Property[index2][UVPaint.Shader_Property_Name];
              materialArray[index2].SetTexture(UVPaint.Shader_Property_Name, texture2);
            }
          }
        }
      }
      UVPaint.Reset_All_Options();
    }

    public static void Create(GameObject TargetGameObject, Vector3 SpotPosition, Quaternion SpotRotation, Texture2D Decal, params UVPaint_Options[] Options)
    {
      UVPaint.Create(TargetGameObject.GetComponentsInChildren<Renderer>(), SpotPosition, SpotRotation, Decal, Options);
    }

    public static void Create(Renderer[] Renderers, Vector3 SpotPosition, Quaternion SpotRotation, Texture2D Decal, params UVPaint_Options[] Options)
    {
      UVPaint.Detect();
      UVPaint.CommonSet();
      UVPaint.Dec.gameObject.SetActive(true);
      UVPaint.Dec.position = SpotPosition;
      UVPaint.Dec.rotation = SpotRotation;
      UVPaint.Dec.Translate(-UVPaint.Dec.forward * 0.3f, Space.World);
      UVPaint.Dec.Rotate(new Vector3(0.0f, 0.0f, UVPaint.Angle_in_Degrees));
      float num1 = 0.3f * UVPaint.Decal_Size;
      UVPaint.projector.orthographicSize = num1;
      UVPaint.projector.material = UVPaint.GetMaterial(UVPaint.is_TwoSided);
      if (UVPaint.projector.material.HasProperty("_DeepAngle"))
        UVPaint.projector.material.SetFloat("_DeepAngle", UVPaint.Normalized_Deep_Alpha);
      UVPaint.projector.material.SetVector("_UVPosition", UVPaint.UVPosition);
      UVPaint.Decal_Color.a *= UVPaint.Normalized_Alpha;
      UVPaint.projector.material.color = UVPaint.Decal_Color;
      UVPaint.newcam.orthographicSize = UVPaint.projector.orthographicSize;
      float num2 = num1 * 2f;
      UVPaint.QuadTransform.gameObject.SetActive(true);
      UVPaint.QuadTransform.parent = UVPaint.Dec;
      UVPaint.QuadTransform.localScale = new Vector3(num2, num2, 1f);
      UVPaint.QuadTransform.localPosition = new Vector3(0.0f, 0.0f, 1f);
      UVPaint.QuadTransform.localRotation = new Quaternion();
      Plane[] frustumPlanes = GeometryUtility.CalculateFrustumPlanes(UVPaint.newcam);
      int num3 = 32;
      UVPaint.projector.gameObject.layer = 31;
      if (!UVPaint.is_TwoSided && Time.frameCount != UVPaint.FrameID)
      {
        UVPaint.newcam.cullingMask = -1;
        UVPaint.newcam.targetTexture = UVPaint.depth_Texture;
        UVPaint.newcam.Render();
        Shader.SetGlobalMatrix("_ShadowProjectionMatrix", UVPaint.texMatrix * UVPaint.newcam.projectionMatrix * UVPaint.newcam.worldToCameraMatrix);
        Shader.SetGlobalTexture("_ShadowMapTex", (Texture) UVPaint.depth_Texture);
        UVPaint.FrameID = Time.frameCount;
      }
      for (int index1 = 0; index1 < Renderers.Length; ++index1)
      {
        if ((UnityEngine.Object) Renderers[index1].GetComponent<IgnoreUVPaint>() == (UnityEngine.Object) null && GeometryUtility.TestPlanesAABB(frustumPlanes, Renderers[index1].bounds))
        {
          int layer = Renderers[index1].gameObject.layer;
          --num3;
          Renderers[index1].gameObject.layer = num3;
          UVPaint.projector.ignoreLayers = ~(1 << num3);
          UVPaint.newcam.cullingMask = int.MinValue | 1 << num3;
          Material[] materialArray = !UVPaint.Edit_As_SharedMaterial ? Renderers[index1].materials : Renderers[index1].sharedMaterials;
          bool flag = false;
          RestoreContainer restoreContainer;
          if ((UnityEngine.Object) (restoreContainer = Renderers[index1].GetComponent<RestoreContainer>()) == (UnityEngine.Object) null)
          {
            restoreContainer = Renderers[index1].gameObject.AddComponent<RestoreContainer>();
            flag = true;
          }
          if (materialArray.Length == 1)
          {
            if (flag)
            {
              restoreContainer.Textures = new Texture[1];
              restoreContainer.Texture_by_Property.Add(new Dictionary<string, Texture>()
              {
                {
                  UVPaint.Shader_Property_Name,
                  (Texture) null
                }
              });
            }
            else if (!restoreContainer.Texture_by_Property[0].ContainsKey(UVPaint.Shader_Property_Name))
              restoreContainer.Texture_by_Property[0].Add(UVPaint.Shader_Property_Name, (Texture) null);
            if (materialArray[0].HasProperty(UVPaint.Shader_Property_Name))
            {
              Shader shader = materialArray[0].shader;
              Texture texture = materialArray[0].GetTexture(UVPaint.Shader_Property_Name);
              materialArray[0].shader = UVPaint.EmptyShader;
              if (!(bool) ((UnityEngine.Object) texture))
              {
                texture = (Texture) new Texture2D(512, 512);
                materialArray[0].SetTexture(UVPaint.Shader_Property_Name, texture);
              }
              if (restoreContainer.Texture_by_Property[0].ContainsKey(UVPaint.Shader_Property_Name) && (UnityEngine.Object) restoreContainer.Texture_by_Property[0][UVPaint.Shader_Property_Name] == (UnityEngine.Object) null)
                restoreContainer.Texture_by_Property[0][UVPaint.Shader_Property_Name] = texture;
              RenderTexture renderTexture = new RenderTexture(texture.width, texture.height, 24, RenderTextureFormat.Default);
              renderTexture.name = "TotalRen";
              renderTexture.wrapMode = TextureWrapMode.Repeat;
              UVPaint.QuadRenderer.material.mainTexture = texture;
              UVPaint.projector.material.SetTexture("_Dec", (Texture) Decal);
              UVPaint.newcam.targetTexture = renderTexture;
              UVPaint.newcam.Render();
              if (texture.name.Equals("TotalRen") || texture.name.Equals("TotalFor"))
                UnityEngine.Object.Destroy((UnityEngine.Object) texture);
              materialArray[0].SetTexture(UVPaint.Shader_Property_Name, (Texture) renderTexture);
              materialArray[0].shader = shader;
              if (!UVPaint.Shader_Propeties.Contains(UVPaint.Shader_Property_Name))
                UVPaint.Shader_Propeties.Add(UVPaint.Shader_Property_Name);
            }
          }
          else
          {
            if (flag)
            {
              restoreContainer.Textures = new Texture[materialArray.Length];
              for (int index2 = 0; index2 < materialArray.Length; ++index2)
                restoreContainer.Texture_by_Property.Add(new Dictionary<string, Texture>()
                {
                  {
                    UVPaint.Shader_Property_Name,
                    (Texture) null
                  }
                });
            }
            else
            {
              for (int index2 = 0; index2 < materialArray.Length; ++index2)
              {
                if (!restoreContainer.Texture_by_Property[index2].ContainsKey(UVPaint.Shader_Property_Name))
                  restoreContainer.Texture_by_Property[index2].Add(UVPaint.Shader_Property_Name, (Texture) null);
              }
            }
            List<Shader> shaderList = new List<Shader>();
            for (int index2 = 0; index2 < materialArray.Length; ++index2)
              shaderList.Add(materialArray[index2].shader);
            for (int index2 = 0; index2 < materialArray.Length; ++index2)
            {
              if (materialArray[index2].HasProperty(UVPaint.Shader_Property_Name))
              {
                Texture texture = materialArray[index2].GetTexture(UVPaint.Shader_Property_Name);
                Shader shader = materialArray[index2].shader;
                materialArray[index2].shader = UVPaint.EmptyShader;
                for (int index3 = 0; index3 < materialArray.Length; ++index3)
                {
                  if ((UnityEngine.Object) materialArray[index3] != (UnityEngine.Object) materialArray[index2])
                    materialArray[index3].shader = UVPaint.IgnoreProjector;
                }
                if (!(bool) ((UnityEngine.Object) texture))
                {
                  texture = (Texture) new Texture2D(512, 512);
                  materialArray[index2].SetTexture(UVPaint.Shader_Property_Name, texture);
                }
                if (restoreContainer.Texture_by_Property[index2].ContainsKey(UVPaint.Shader_Property_Name) && (UnityEngine.Object) restoreContainer.Texture_by_Property[index2][UVPaint.Shader_Property_Name] == (UnityEngine.Object) null)
                  restoreContainer.Texture_by_Property[index2][UVPaint.Shader_Property_Name] = texture;
                RenderTexture renderTexture = new RenderTexture(texture.width, texture.height, 24, RenderTextureFormat.Default);
                renderTexture.name = "TotalRen";
                renderTexture.wrapMode = TextureWrapMode.Repeat;
                UVPaint.QuadRenderer.material.mainTexture = texture;
                UVPaint.projector.material.SetTexture("_Dec", (Texture) Decal);
                UVPaint.newcam.targetTexture = renderTexture;
                UVPaint.newcam.Render();
                if (texture.name.Equals("TotalRen") || texture.name.Equals("TotalFor"))
                  UnityEngine.Object.Destroy((UnityEngine.Object) texture);
                materialArray[index2].SetTexture(UVPaint.Shader_Property_Name, (Texture) renderTexture);
                materialArray[index2].shader = shader;
                for (int index3 = 0; index3 < materialArray.Length; ++index3)
                  materialArray[index3].shader = shaderList[index3];
                if (!UVPaint.Shader_Propeties.Contains(UVPaint.Shader_Property_Name))
                  UVPaint.Shader_Propeties.Add(UVPaint.Shader_Property_Name);
              }
            }
          }
          UVPaint.newcam.enabled = false;
          Renderers[index1].gameObject.layer = layer;
        }
        UVPaint.projector.material.SetVector("_UVPosition", UVPaint.UVPosition);
      }
      UVPaint.QuadRenderer.material.mainTexture = (Texture) null;
      UVPaint.projector.material = (Material) null;
      UVPaint.newcam.targetTexture = (RenderTexture) null;
      UVPaint.Dec.gameObject.SetActive(false);
      UVPaint.Reset_All_Options();
    }

    private static void Reset_All_Options()
    {
      UVPaint.Decal_Size = 1f;
      UVPaint.is_TwoSided = false;
      UVPaint.Angle_in_Degrees = 0.0f;
      UVPaint.Decal_Color = Color.white;
      UVPaint.Normalized_Alpha = 1f;
      UVPaint.Shader_Property_Name = "_MainTex";
      UVPaint.Edit_As_SharedMaterial = false;
      UVPaint.Normalized_Deep_Alpha = 0.5f;
      UVPaint.UVPosition = new Vector4(0.0f, 0.0f, 1f, 1f);
    }

    public static UVPaint_Options SetUVPos(Vector4 Value)
    {
      UVPaint.UVPosition = Value;
      return UVPaint.option;
    }

    public static UVPaint_Options DecalSize(float Value)
    {
      UVPaint.Decal_Size = Value;
      return UVPaint.option;
    }

    public static UVPaint_Options isTwoSided(bool Value)
    {
      UVPaint.is_TwoSided = Value;
      return UVPaint.option;
    }

    public static UVPaint_Options AngleInDegrees(float Value)
    {
      UVPaint.Angle_in_Degrees = Value;
      return UVPaint.option;
    }

    public static UVPaint_Options ShaderPropertyName(string Value)
    {
      UVPaint.Shader_Property_Name = Value;
      return UVPaint.option;
    }

    public static UVPaint_Options EditAsSharedMaterial(bool Value)
    {
      UVPaint.Edit_As_SharedMaterial = Value;
      return UVPaint.option;
    }

    public static UVPaint_Options Normalized_DeepAlpha(float Value)
    {
      UVPaint.Normalized_Deep_Alpha = Value;
      return UVPaint.option;
    }

    public static UVPaint_Options DecalColor(Color Value)
    {
      UVPaint.ColorStarted = true;
      if (UVPaint.AlphaStarted)
        Value.a *= UVPaint.Normalized_Alpha;
      UVPaint.Decal_Color = Value;
      return UVPaint.option;
    }

    public static UVPaint_Options NormalizedAlpha(float Value)
    {
      UVPaint.AlphaStarted = true;
      if (UVPaint.ColorStarted)
        UVPaint.Decal_Color.a *= Value;
      UVPaint.Normalized_Alpha = Value;
      return UVPaint.option;
    }
  }
}