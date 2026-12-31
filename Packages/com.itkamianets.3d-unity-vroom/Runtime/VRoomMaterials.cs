using GLTFast;
using GLTFast.Logging;
using GLTFast.Materials;
using GLTFast.Schema;
using UnityEngine;
using Material = UnityEngine.Material;

namespace ITKamianets.Engine.VRoom
{
	/// <summary>
	/// The materials of a room. They are copies of three URP Lit materials in <c>Resources/VRoom</c>, so a build has every shader
	/// variant that is needed and glTFast's own shaders are not.
	/// </summary>
	public sealed class VRoomMaterials : IMaterialGenerator
	{
		static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
		static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
		static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
		static readonly int Metallic = Shader.PropertyToID("_Metallic");
		static readonly int Cutoff = Shader.PropertyToID("_Cutoff");
		static readonly int Cull = Shader.PropertyToID("_Cull");

		static Material Copy(string name, string title) => new Material(Resources.Load<Material>("VRoom/" + name)) { name = title };

		public static Material Paint(Color colour, float smoothness = 0.15f)
		{
			var material = Copy(colour.a < 1f ? "Glass" : "Solid", "Paint");
			material.SetColor(BaseColor, colour);
			material.SetFloat(Smoothness, smoothness);
			return material;
		}

		/// <summary>A finish from the catalog. The mesh gives metres, the material makes pictures of them.</summary>
		public static Material Finish(string id, string otherwise)
		{
			var item = FinishCatalog.Find(id) ?? FinishCatalog.Find(otherwise);
			var material = Paint(item.plain ? item.a : Color.white, item.gloss * 0.6f);
			material.name = item.id;
			if (item.plain) return material;
			material.SetTexture(BaseMap, FinishCatalog.TextureOf(item));
			material.SetTextureScale(BaseMap, Vector2.one / Mathf.Max(0.05f, item.scale));
			return material;
		}

		public Material GetDefaultMaterial(bool pointsSupport = false) => Paint(Color.white);

		public Material GenerateMaterial(MaterialBase source, IGltfReadable gltf, bool pointsSupport = false)
		{
			var mode = source.GetAlphaMode();
			var material = Copy(mode == MaterialBase.AlphaMode.Blend ? "Glass" : mode == MaterialBase.AlphaMode.Mask ? "Cutout" : "Solid", source.name);
			if (mode == MaterialBase.AlphaMode.Mask) material.SetFloat(Cutoff, source.alphaCutoff);
			if (source.doubleSided) material.SetFloat(Cull, 0f);
			var look = source.PbrMetallicRoughness;
			if (look == null) return material;
			material.SetColor(BaseColor, look.BaseColor.gamma);
			var mapped = look.MetallicRoughnessTexture != null && look.MetallicRoughnessTexture.index >= 0;
			// The map of metal and roughness is left out, and nothing here is a mirror: a half is what most furniture has.
			material.SetFloat(Metallic, mapped ? 0f : Mathf.Min(0.35f, look.metallicFactor));
			material.SetFloat(Smoothness, mapped ? 0.3f : Mathf.Clamp01(1f - look.roughnessFactor) * 0.8f);
			var picture = look.BaseColorTexture;
			if (picture != null && picture.index >= 0 && gltf.GetTexture(picture.index) is Texture2D texture) material.SetTexture(BaseMap, texture);
			return material;
		}

		public void SetLogger(ICodeLogger logger) { }
	}
}
