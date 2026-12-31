using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ITKamianets.Engine.VRoom.EditorTools
{
	/// <summary>Makes the three materials every room is painted with. They are saved in the package; run this again only after a change here.</summary>
	public static class BaseMaterials
	{
		const string Folder = "Packages/com.itkamianets.3d-unity-vroom/Runtime/Resources/VRoom/";

		[MenuItem("Tools/3D ITKP/VRoom/Make base materials")]
		public static void Make()
		{
			Save("Solid", material => { });
			Save("Cutout", material =>
			{
				material.SetFloat("_AlphaClip", 1f);
				material.SetFloat("_Cutoff", 0.5f);
				material.EnableKeyword("_ALPHATEST_ON");
				material.SetOverrideTag("RenderType", "TransparentCutout");
				material.renderQueue = (int)RenderQueue.AlphaTest;
			});
			Save("Glass", material =>
			{
				material.SetFloat("_Surface", 1f);
				material.SetFloat("_Blend", 0f);
				material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
				material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
				material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
				material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
				material.SetFloat("_ZWrite", 0f);
				material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
				material.SetOverrideTag("RenderType", "Transparent");
				material.SetShaderPassEnabled("DepthOnly", false);
				material.renderQueue = (int)RenderQueue.Transparent;
			});
			AssetDatabase.SaveAssets();
		}

		static void Save(string name, System.Action<Material> set)
		{
			var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
			set(material);
			AssetDatabase.DeleteAsset(Folder + name + ".mat");
			AssetDatabase.CreateAsset(material, Folder + name + ".mat");
		}
	}
}
