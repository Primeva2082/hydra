using UnityEngine;

namespace Hydra;

public class MountedPose : MonoBehaviour
{
	[SerializeField]
	private Transform pose;

	[SerializeField]
	private Transform[] unfold;

	[SerializeField]
	private float unfoldTime = 0.5f;

	[SerializeField]
	private float unfoldDelay;

	private MountedUnit mountedUnit;

	private Quaternion[] folded;

	private float elapsed;

	private float progress;

	private void Start()
	{
		mountedUnit = ((Component)this).GetComponent<MountedUnit>();
		folded = (Quaternion[])(object)new Quaternion[unfold.Length];
		for (int i = 0; i < unfold.Length; i++)
		{
			folded[i] = unfold[i].localRotation;
		}
		foreach (Transform item in ((Component)this).transform)
		{
			Transform val = item;
			if ((Object)(object)val != (Object)(object)pose)
			{
				Object.Destroy((Object)(object)((Component)val).gameObject);
			}
		}
	}

	private void Update()
	{
		if ((Object)(object)mountedUnit == (Object)null)
		{
			return;
		}
		if (mountedUnit.fired)
		{
			elapsed += Time.deltaTime;
			if (elapsed < unfoldDelay || progress >= 1f)
			{
				return;
			}
			progress = Mathf.Min(progress + Time.deltaTime / unfoldTime, 1f);
		}
		else
		{
			if (elapsed <= 0f && progress <= 0f)
			{
				return;
			}
			elapsed = 0f;
			progress = 0f;
		}
		for (int i = 0; i < unfold.Length; i++)
		{
			unfold[i].localRotation = Quaternion.Slerp(folded[i], Quaternion.identity, progress);
		}
	}
}
