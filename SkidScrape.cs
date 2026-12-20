using UnityEngine;

namespace Hydra;

public class SkidScrape : MonoBehaviour
{
	[SerializeField]
	private Aircraft aircraft;

	[SerializeField]
	private LandingGear[] skids;

	[SerializeField]
	private float minSpeed = 3f;

	private void LateUpdate()
	{
		LandingGear[] array = skids;
		foreach (LandingGear val in array)
		{
			if (!((Object)(object)val == (Object)null) && ((Behaviour)val).enabled)
			{
				val.tireNoiseSound.volume = 0f;
				val.tireSkidSound.volume = 0f;
				if (val.compressionDistance > 0f && val.groundSpeed > minSpeed)
				{
					Transform transform = val.unsprung.transform;
					aircraft.ThrowSparks(transform.position - transform.up * val.wheelRadius, Vector3.zero);
				}
			}
		}
	}
}
