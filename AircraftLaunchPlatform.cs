using System.Collections.Generic;
using UnityEngine;

namespace Hydra;

public class AircraftLaunchPlatform : MonoBehaviour
{
	[SerializeField]
	private Aircraft aircraft;

	[SerializeField]
	private List<GameObject> objectsToDisable;

	[SerializeField]
	private List<GameObject> objectsToRotate;

	[SerializeField]
	private List<Vector3> targetLocalRotations;

	[SerializeField]
	private float rotationDuration = 5f;

	[SerializeField]
	private float destroyDelay = 15f;

	[SerializeField]
	private List<string> compatibleHangarUnitJson;

	private bool conditionsMet;

	private bool rotationComplete;

	private bool destroyStarted;

	private float destroyTimer;

	private float rotationTimer;

	private Vector3[] initialRotations;

	private MeshRenderer[] truckRenderers;

	[SerializeField]
	private float cameraClearance = 0.3f;

	private void Start()
	{
		if ((Object)aircraft == (Object)null || (Object)aircraft.definition == (Object)null)
		{
			return;
		}
		AircraftLaunchBooster.TryGetSpawnHangarKey(aircraft, out var key);
		if (compatibleHangarUnitJson.Contains(key) && AircraftLaunchBooster.IsLaunchSpawn(aircraft))
		{
			conditionsMet = true;
			truckRenderers = ((Component)this).GetComponentsInChildren<MeshRenderer>(true);
			MeshRenderer[] array = truckRenderers;
			for (int i = 0; i < array.Length; i++)
			{
				((Renderer)array[i]).enabled = true;
			}
			rotationComplete = false;
			destroyStarted = false;
			destroyTimer = 0f;
			rotationTimer = 0f;
			if (objectsToRotate != null)
			{
				initialRotations = (Vector3[])(object)new Vector3[objectsToRotate.Count];
				for (int j = 0; j < objectsToRotate.Count; j++)
				{
					if ((Object)objectsToRotate[j] != (Object)null)
					{
						initialRotations[j] = objectsToRotate[j].transform.localEulerAngles;
					}
				}
			}
			IgnoreBoosterCollisions();
			((Component)this).transform.SetParent((Transform)null);
		}
		else
		{
			conditionsMet = false;
			DestroyObjects();
			((Behaviour)this).enabled = false;
		}
	}

	private void IgnoreBoosterCollisions()
	{
		Collider[] componentsInChildren = ((Component)this).GetComponentsInChildren<Collider>(true);
		AircraftLaunchBooster[] componentsInChildren2 = ((Component)aircraft).GetComponentsInChildren<AircraftLaunchBooster>(true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			Collider[] componentsInChildren3 = ((Component)componentsInChildren2[i]).GetComponentsInChildren<Collider>(true);
			foreach (Collider val in componentsInChildren3)
			{
				Collider[] array = componentsInChildren;
				foreach (Collider val2 in array)
				{
					Physics.IgnoreCollision(val, val2, true);
				}
			}
		}
	}

	private void DestroyObjects()
	{
		if (objectsToDisable == null)
		{
			return;
		}
		foreach (GameObject item in new List<GameObject>(objectsToDisable))
		{
			if ((Object)item != (Object)null)
			{
				Object.Destroy((Object)item);
			}
		}
		objectsToDisable.Clear();
	}

	private void LateUpdate()
	{
		if (!conditionsMet || truckRenderers == null)
		{
			return;
		}
		CameraStateManager i = SceneSingleton<CameraStateManager>.i;
		Camera val = (((Object)i != (Object)null) ? i.mainCamera : Camera.main);
		if ((Object)val == (Object)null)
		{
			return;
		}
		Vector3 position = ((Component)val).transform.position;
		MeshRenderer[] array = truckRenderers;
		foreach (MeshRenderer val2 in array)
		{
			if (!((Object)val2 == (Object)null))
			{
				Bounds localBounds = ((Renderer)val2).localBounds;
				localBounds.Expand(cameraClearance * 2f);
				((Renderer)val2).forceRenderingOff = localBounds.Contains(((Component)val2).transform.InverseTransformPoint(position));
			}
		}
	}

	private void Update()
	{
		if (!conditionsMet)
		{
			return;
		}
		if (!rotationComplete)
		{
			if (objectsToRotate == null || targetLocalRotations == null || initialRotations == null)
			{
				return;
			}
			int num = Mathf.Min(objectsToRotate.Count, targetLocalRotations.Count);
			if (num == 0)
			{
				return;
			}
			rotationTimer += Time.deltaTime;
			float num2 = Mathf.Clamp01(rotationTimer / rotationDuration);
			float num3 = Mathf.SmoothStep(0f, 1f, num2);
			bool flag = true;
			Vector3 val = default(Vector3);
			for (int i = 0; i < num; i++)
			{
				GameObject val2 = objectsToRotate[i];
				if (!((Object)val2 == (Object)null))
				{
					Vector3 val3 = targetLocalRotations[i];
					Vector3 val4 = initialRotations[i];
					val = new Vector3(Mathf.LerpAngle(val4.x, val3.x, num3), Mathf.LerpAngle(val4.y, val3.y, num3), Mathf.LerpAngle(val4.z, val3.z, num3));
					val2.transform.localEulerAngles = val;
					if (!Mathf.Approximately(val.x, val3.x) || !Mathf.Approximately(val.y, val3.y) || !Mathf.Approximately(val.z, val3.z))
					{
						flag = false;
					}
				}
			}
			if (!flag && !(num2 >= 1f))
			{
				return;
			}
			rotationComplete = true;
			destroyStarted = true;
			destroyTimer = 0f;
			for (int j = 0; j < num; j++)
			{
				GameObject val5 = objectsToRotate[j];
				if ((Object)val5 != (Object)null && j < targetLocalRotations.Count)
				{
					val5.transform.localEulerAngles = targetLocalRotations[j];
				}
			}
		}
		else if (destroyStarted)
		{
			destroyTimer += Time.deltaTime;
			if (destroyTimer >= destroyDelay)
			{
				DestroyObjects();
				destroyStarted = false;
			}
		}
	}
}
