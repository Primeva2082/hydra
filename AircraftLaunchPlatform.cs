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
		if ((Object)(object)aircraft == (Object)null || (Object)(object)aircraft.definition == (Object)null)
		{
			return;
		}
		AircraftLaunchBooster.TryGetSpawnHangarKey(aircraft, out var key);
		if ((compatibleHangarUnitJson.Contains(key) & aircraft.spawnedInPosition) && (int)GameManager.gameState != 4 && ((Unit)aircraft).radarAlt < ((UnitDefinition)aircraft.definition).spawnOffset.y + 10f)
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
					if ((Object)(object)objectsToRotate[j] != (Object)null)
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
			if ((Object)(object)item != (Object)null)
			{
				Object.Destroy((Object)(object)item);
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
		Camera val = (((Object)(object)i != (Object)null) ? i.mainCamera : Camera.main);
		if ((Object)(object)val == (Object)null)
		{
			return;
		}
		Vector3 position = ((Component)val).transform.position;
		MeshRenderer[] array = truckRenderers;
		foreach (MeshRenderer val2 in array)
		{
			if (!((Object)(object)val2 == (Object)null))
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
			Vector3 val4 = default(Vector3);
			for (int i = 0; i < num; i++)
			{
				GameObject val = objectsToRotate[i];
				if (!((Object)(object)val == (Object)null))
				{
					Vector3 val2 = targetLocalRotations[i];
					Vector3 val3 = initialRotations[i];
					val4 = new Vector3(Mathf.LerpAngle(val3.x, val2.x, num3), Mathf.LerpAngle(val3.y, val2.y, num3), Mathf.LerpAngle(val3.z, val2.z, num3));
					val.transform.localEulerAngles = val4;
					if (!Mathf.Approximately(val4.x, val2.x) || !Mathf.Approximately(val4.y, val2.y) || !Mathf.Approximately(val4.z, val2.z))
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
				if ((Object)(object)val5 != (Object)null && j < targetLocalRotations.Count)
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
