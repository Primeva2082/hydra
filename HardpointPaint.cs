using System;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Hydra;

public class HardpointPaint : MonoBehaviour
{
	[SerializeField]
	private Renderer[] renderers;

	[SerializeField]
	private Rect liverySampleUV;

	[NonSerialized]
	private FieldInfo liveryField;

	[NonSerialized]
	private Aircraft aircraft;

	[NonSerialized]
	private LiveryData appliedLivery;

	[NonSerialized]
	private Material[] materials;

	[NonSerialized]
	private float nextCheck;

	private void Start()
	{
		aircraft = ((Component)this).GetComponentInParent<Aircraft>();
		liveryField = typeof(WeaponManager).GetField("liveryData", BindingFlags.Instance | BindingFlags.NonPublic);
	}

	private void Update()
	{
		if (Time.unscaledTime < nextCheck)
		{
			return;
		}
		nextCheck = Time.unscaledTime + 0.5f;
		if ((Object)(object)aircraft == (Object)null || (Object)(object)aircraft.weaponManager == (Object)null || liveryField == null)
		{
			return;
		}
		object? value = liveryField.GetValue(aircraft.weaponManager);
		LiveryData val = (LiveryData)((value is LiveryData) ? value : null);
		if ((Object)(object)val == (Object)null || (Object)(object)val == (Object)(object)appliedLivery)
		{
			return;
		}
		appliedLivery = val;
		Color val2 = SampleLivery(val);
		if (materials == null)
		{
			materials = (Material[])(object)new Material[renderers.Length];
			for (int i = 0; i < renderers.Length; i++)
			{
				if ((Object)(object)renderers[i] != (Object)null)
				{
					materials[i] = renderers[i].material;
				}
			}
		}
		Material[] array = materials;
		foreach (Material val3 in array)
		{
			if ((Object)(object)val3 != (Object)null)
			{
				val3.SetColor("_Color", val2);
			}
		}
	}

	private void OnDestroy()
	{
		if (materials == null)
		{
			return;
		}
		Material[] array = materials;
		foreach (Material val in array)
		{
			if ((Object)(object)val != (Object)null)
			{
				Object.Destroy((Object)(object)val);
			}
		}
	}

	private Color SampleLivery(LiveryData livery)
	{
		Color result = ((livery.Colors != null && livery.Colors.Length != 0) ? (Color)livery.Colors[0].Color : Color.gray);
		if ((Object)(object)livery.Texture == (Object)null || liverySampleUV.width <= 0f || liverySampleUV.height <= 0f)
		{
			return result;
		}
		RenderTexture temporary = RenderTexture.GetTemporary(8, 8, 0, (RenderTextureFormat)0, (RenderTextureReadWrite)2);
		RenderTexture active = RenderTexture.active;
		Texture2D val = new Texture2D(8, 8, (TextureFormat)4, false);
		try
		{
			Graphics.Blit((Texture)(object)livery.Texture, temporary, liverySampleUV.size, liverySampleUV.position);
			RenderTexture.active = temporary;
			val.ReadPixels(new Rect(0f, 0f, 8f, 8f), 0, 0);
			val.Apply();
			Color val2 = Color.clear;
			Color[] pixels = val.GetPixels();
			Color[] array = pixels;
			foreach (Color val3 in array)
			{
				val2 += val3;
			}
			Color result2 = val2 / (float)pixels.Length;
			result2.a = 1f;
			return result2;
		}
		catch
		{
			return result;
		}
		finally
		{
			RenderTexture.active = active;
			RenderTexture.ReleaseTemporary(temporary);
			Object.Destroy((Object)(object)val);
		}
	}
}
