using UnityEngine;

namespace Hydra;

public class HardpointVisibility : MonoBehaviour
{
	[SerializeField]
	private Transform hardpoint;

	[SerializeField]
	private Renderer[] renderers;

	private bool shown = true;

	private float nextCheck;

	private void Start()
	{
		Apply(Equipped());
	}

	private void Update()
	{
		if (!(Time.unscaledTime < nextCheck))
		{
			nextCheck = Time.unscaledTime + 0.25f;
			Apply(Equipped());
		}
	}

	private bool Equipped()
	{
		if ((Object)(object)hardpoint != (Object)null)
		{
			return (Object)(object)((Component)hardpoint).GetComponentInChildren<TailHook>(true) != (Object)null;
		}
		return false;
	}

	private void Apply(bool show)
	{
		if (show == shown)
		{
			return;
		}
		shown = show;
		Renderer[] array = renderers;
		foreach (Renderer val in array)
		{
			if ((Object)(object)val != (Object)null)
			{
				val.enabled = show;
			}
		}
	}
}
