using System.Collections.Generic;
using UnityEngine;

namespace Hydra;

public class AircraftLaunchBooster : MonoBehaviour
{
	[SerializeField]
	private Aircraft aircraft;

	[SerializeField]
	private float thrust;

	[SerializeField]
	private float burnTime;

	[SerializeField]
	private float delayTimer;

	[SerializeField]
	private float delayTimerForHangarUnit;

	[SerializeField]
	private float boosterMass = 100f;

	[SerializeField]
	private float boosterDrag = 0.1f;

	[SerializeField]
	private float gyroForceMultiplier = 1f;

	[SerializeField]
	private float damping = 0.1f;

	[SerializeField]
	private float targetPitchAngle;

	[SerializeField]
	private float despawnDelay;

	[SerializeField]
	private ParticleSystem[] particleSystems;

	[SerializeField]
	private AudioSource[] audioSources;

	[SerializeField]
	private Light[] lights;

	[SerializeField]
	private GameObject impactPrefab;

	[SerializeField]
	private List<Renderer> objectsToShowAfterLaunch;

	[SerializeField]
	private List<string> delayHangarUnitJson;

	[SerializeField]
	private List<string> objectsToShowAfterLaunchCompatibleHangarUnitJson;

	[SerializeField]
	private float afterFireDelay;

	[SerializeField]
	private float separationTime = 0.6f;

	[SerializeField]
	private float separationSpeed = 2f;

	[SerializeField]
	private float separationAccel = 14f;

	[SerializeField]
	private float separationAftAccel = 6f;

	[SerializeField]
	private List<string> skipHangarUnitJson;

	[SerializeField]
	private Transform[] foldPivots;

	[SerializeField]
	private float foldAngle = 135f;

	[SerializeField]
	private float unfoldTime = 0.6f;

	private readonly List<FoldedPart> foldedParts = new List<FoldedPart>();

	private float unfoldProgress = -1f;

	private struct FoldedPart
	{
		public Transform source;

		public Renderer sourceRenderer;

		public Transform clone;

		public Renderer cloneRenderer;

		public Transform pivot;

		public float sign;
	}

	private static readonly Dictionary<Aircraft, int> attachedSleds = new Dictionary<Aircraft, int>();

	private static readonly Dictionary<Aircraft, string> spawnHangarKeys = new Dictionary<Aircraft, string>();

	private bool registered;

	private float separationTimer = -1f;

	private Vector3 separationLocalPos;

	private Quaternion separationLocalRot;

	private Rigidbody boosterRB;

	private bool activated;

	private bool separated;

	private bool hasImpacted;

	private bool isFiring;

	private bool hasDetached;

	private bool hasExecutedAfterFire;

	private float currentBurnTime;

	private float initialYawAngle;

	private float aircraftMass;

	private float afterFireTimer;

	private void Start()
	{
		if ((Object)(object)aircraft == (Object)null || (Object)(object)aircraft.definition == (Object)null)
		{
			return;
		}
		aircraftMass = ((UnitDefinition)aircraft.definition).mass;
		if (TryGetSpawnHangarKey(aircraft, out var key))
		{
			aircraft.NetworkspawningHangar = null;
			if (skipHangarUnitJson != null && skipHangarUnitJson.Contains(key))
			{
				Object.Destroy((Object)(object)((Component)this).gameObject);
				return;
			}
			if (delayHangarUnitJson != null && delayHangarUnitJson.Contains(key))
			{
				delayTimer = delayTimerForHangarUnit;
			}
			if (objectsToShowAfterLaunchCompatibleHangarUnitJson != null && !objectsToShowAfterLaunchCompatibleHangarUnitJson.Contains(key))
			{
				objectsToShowAfterLaunch = new List<Renderer>();
			}
		}
		initialYawAngle = ((Component)this).transform.eulerAngles.y;
		bool spawnedInPosition = aircraft.spawnedInPosition;
		bool flag = ((Unit)aircraft).radarAlt < ((UnitDefinition)aircraft.definition).spawnOffset.y + 10f;
		if (spawnedInPosition && (int)GameManager.gameState != 4 && flag)
		{
			activated = true;
			Register(add: true);
			currentBurnTime = burnTime;
			Renderer[] componentsInChildren = ((Component)this).GetComponentsInChildren<Renderer>(true);
			foreach (Renderer val in componentsInChildren)
			{
				if (val is MeshRenderer)
				{
					val.enabled = true;
				}
			}
			afterFireTimer = afterFireDelay;
			if (objectsToShowAfterLaunch != null)
			{
				foreach (Renderer item in objectsToShowAfterLaunch)
				{
					if ((Object)(object)item != (Object)null)
					{
						item.enabled = false;
					}
				}
				CreateFoldedParts();
			}
			if (delayTimer <= 0f)
			{
				StartFiring();
			}
		}
		else
		{
			Object.Destroy((Object)(object)((Component)this).gameObject);
		}
	}

	private void Update()
	{
		if (activated && !isFiring)
		{
			delayTimer -= Time.deltaTime;
			if (delayTimer <= 0f)
			{
				StartFiring();
			}
		}
		if (isFiring && !hasExecutedAfterFire)
		{
			afterFireTimer -= Time.deltaTime;
			if (afterFireTimer <= 0f)
			{
				AfterFire();
				hasExecutedAfterFire = true;
			}
		}
	}

	private void StartFiring()
	{
		isFiring = true;
		ParticleSystem[] array = particleSystems;
		foreach (ParticleSystem obj in array)
		{
			if (obj != null)
			{
				obj.Play();
			}
		}
		AudioSource[] array2 = audioSources;
		foreach (AudioSource obj2 in array2)
		{
			if (obj2 != null)
			{
				obj2.Play();
			}
		}
		Light[] array3 = lights;
		foreach (Light val in array3)
		{
			if (val != null)
			{
				((Behaviour)val).enabled = true;
			}
		}
		afterFireTimer = afterFireDelay;
		hasExecutedAfterFire = false;
	}

	public static bool TryGetSpawnHangarKey(Aircraft aircraft, out string key)
	{
		key = null;
		if ((Object)(object)aircraft == (Object)null)
		{
			return false;
		}
		if ((Object)(object)aircraft.NetworkspawningHangar != (Object)null)
		{
			List<Aircraft> list = new List<Aircraft>();
			foreach (Aircraft key2 in spawnHangarKeys.Keys)
			{
				if ((Object)(object)key2 == (Object)null)
				{
					list.Add(key2);
				}
			}
			foreach (Aircraft item in list)
			{
				spawnHangarKeys.Remove(item);
			}
			key = aircraft.NetworkspawningHangar.attachedUnit?.definition?.jsonKey;
			spawnHangarKeys[aircraft] = key;
			return true;
		}
		return spawnHangarKeys.TryGetValue(aircraft, out key);
	}

	public static bool IsSledAttached(Aircraft aircraft)
	{
		if ((Object)(object)aircraft != (Object)null && attachedSleds.TryGetValue(aircraft, out var value))
		{
			return value > 0;
		}
		return false;
	}

	private void Register(bool add)
	{
		if (!((Object)(object)aircraft == (Object)null) && registered != add)
		{
			registered = add;
			attachedSleds.TryGetValue(aircraft, out var value);
			value += (add ? 1 : (-1));
			if (value > 0)
			{
				attachedSleds[aircraft] = value;
			}
			else
			{
				attachedSleds.Remove(aircraft);
			}
		}
	}

	private Vector3 SeparationOffset(float t, out Vector3 rate)
	{
		Transform transform = ((Component)aircraft).transform;
		float num = separationSpeed * t + 0.5f * separationAccel * t * t;
		float num2 = 0.5f * separationAftAccel * t * t;
		rate = -transform.up * (separationSpeed + separationAccel * t) - transform.forward * (separationAftAccel * t);
		return -transform.up * num - transform.forward * num2;
	}

	private void FixedUpdate()
	{
		if (separationTimer >= 0f)
		{
			Separate();
		}
		else
		{
			if (hasDetached || (Object)(object)aircraft == (Object)null || !isFiring || (Object)(object)((Unit)aircraft).rb == (Object)null)
			{
				return;
			}
			Vector3 forward = ((Component)this).transform.forward;
			Vector3 position = ((Component)this).transform.position;
			((Unit)aircraft).rb.AddForceAtPosition(thrust * forward, position);
			ApplyGyroForce(((Unit)aircraft).rb);
			if (currentBurnTime > 0f)
			{
				currentBurnTime -= Time.fixedDeltaTime;
				if (currentBurnTime <= 0f)
				{
					Burnout();
				}
			}
		}
	}

	private void ApplyGyroForce(Rigidbody aircraftRb)
	{
		Quaternion val = Quaternion.Euler(targetPitchAngle, initialYawAngle, 0f);
		Quaternion rotation = ((Component)aircraft).transform.rotation;
		Quaternion val2 = val * Quaternion.Inverse(rotation);
		float num = default(float);
		Vector3 val3 = default(Vector3);
		val2.ToAngleAxis(out num, out val3);
		if (num > 180f)
		{
			num -= 360f;
		}
		float num2 = gyroForceMultiplier * aircraftMass;
		Vector3 val4 = val3.normalized * (num * num2);
		float num3 = num2 * 10f;
		val4 = Vector3.ClampMagnitude(val4, num3);
		aircraftRb.AddTorque(val4, (ForceMode)0);
		Vector3 val5 = -aircraftRb.angularVelocity * (num2 * damping);
		aircraftRb.AddTorque(val5, (ForceMode)0);
	}

	private void CreateFoldedParts()
	{
		if (foldPivots == null || foldPivots.Length == 0)
		{
			return;
		}
		Transform transform = ((Component)aircraft).transform;
		foreach (Renderer item in objectsToShowAfterLaunch)
		{
			MeshFilter meshFilter = default(MeshFilter);
			if (!(item is MeshRenderer) || !((Component)item).TryGetComponent<MeshFilter>(out meshFilter) || (Object)(object)meshFilter.sharedMesh == (Object)null)
			{
				continue;
			}
			Transform transform2 = ((Component)item).transform;
			float x = transform.InverseTransformPoint(transform2.TransformPoint(meshFilter.sharedMesh.bounds.center)).x;
			Transform val = null;
			float num = float.MaxValue;
			Transform[] array = foldPivots;
			foreach (Transform val2 in array)
			{
				if (!((Object)(object)val2 == (Object)null))
				{
					float x2 = transform.InverseTransformPoint(val2.position).x;
					if (Mathf.Sign(x2) == Mathf.Sign(x) && Mathf.Abs(x2 - x) < num)
					{
						num = Mathf.Abs(x2 - x);
						val = val2;
					}
				}
			}
			if (!((Object)(object)val == (Object)null))
			{
				GameObject val3 = new GameObject(((Object)item).name + "_folded");
				val3.layer = ((Component)item).gameObject.layer;
				val3.transform.SetParent(transform, false);
				val3.AddComponent<MeshFilter>().sharedMesh = meshFilter.sharedMesh;
				MeshRenderer val4 = val3.AddComponent<MeshRenderer>();
				((Renderer)val4).shadowCastingMode = item.shadowCastingMode;
				((Renderer)val4).sharedMaterials = item.sharedMaterials;
				foldedParts.Add(new FoldedPart
				{
					source = transform2,
					sourceRenderer = item,
					clone = val3.transform,
					cloneRenderer = (Renderer)(object)val4,
					pivot = val,
					sign = Mathf.Sign(transform.InverseTransformPoint(val.position).x)
				});
			}
		}
		if (foldedParts.Count > 0)
		{
			unfoldProgress = 0f;
			PoseFoldedParts();
		}
	}

	private void LateUpdate()
	{
		if (unfoldProgress < 0f)
		{
			return;
		}
		if (hasExecutedAfterFire)
		{
			unfoldProgress = Mathf.Min(unfoldProgress + Time.deltaTime / Mathf.Max(unfoldTime, 0.01f), 1f);
		}
		if (unfoldProgress >= 1f)
		{
			FinishUnfold();
		}
		else
		{
			PoseFoldedParts();
		}
	}

	private void PoseFoldedParts()
	{
		if ((Object)(object)aircraft == (Object)null)
		{
			return;
		}
		Vector3 forward = ((Component)aircraft).transform.forward;
		float num = foldAngle * (1f - Mathf.SmoothStep(0f, 1f, unfoldProgress));
		foreach (FoldedPart foldedPart in foldedParts)
		{
			if (!((Object)(object)foldedPart.clone == (Object)null) && !((Object)(object)foldedPart.source == (Object)null) && !((Object)(object)foldedPart.pivot == (Object)null))
			{
				Quaternion val = Quaternion.AngleAxis(foldedPart.sign * num, forward);
				Vector3 position = foldedPart.pivot.position;
				foldedPart.clone.SetPositionAndRotation(position + val * (foldedPart.source.position - position), val * foldedPart.source.rotation);
				foldedPart.clone.localScale = foldedPart.source.lossyScale;
				foldedPart.cloneRenderer.sharedMaterials = foldedPart.sourceRenderer.sharedMaterials;
			}
		}
	}

	private void FinishUnfold()
	{
		unfoldProgress = -1f;
		foreach (Renderer item in objectsToShowAfterLaunch)
		{
			if (item != null)
			{
				item.enabled = true;
			}
		}
		foreach (FoldedPart foldedPart in foldedParts)
		{
			if ((Object)(object)foldedPart.clone != (Object)null)
			{
				Object.Destroy((Object)(object)((Component)foldedPart.clone).gameObject);
			}
		}
		foldedParts.Clear();
	}

	private void AfterFire()
	{
		if (objectsToShowAfterLaunch == null || foldedParts.Count > 0)
		{
			return;
		}
		foreach (Renderer item in objectsToShowAfterLaunch)
		{
			if (item != null)
			{
				item.enabled = true;
			}
		}
	}

	private void Burnout()
	{
		isFiring = false;
		separated = true;
		ParticleSystem[] array = particleSystems;
		foreach (ParticleSystem val in array)
		{
			if (!((Object)(object)val == (Object)null))
			{
				val.Stop();
				ParticleSystem.EmissionModule emission = val.emission;
				emission.enabled = false;
			}
		}
		AudioSource[] array2 = audioSources;
		foreach (AudioSource val2 in array2)
		{
			if (!((Object)(object)val2 == (Object)null))
			{
				val2.Stop();
				Object.Destroy((Object)(object)val2);
			}
		}
		Light[] array3 = lights;
		foreach (Light val3 in array3)
		{
			if ((Object)(object)val3 != (Object)null)
			{
				val3.intensity = 0f;
			}
		}
		DetachFromAircraft();
	}

	private void DetachFromAircraft()
	{
		if (hasDetached)
		{
			return;
		}
		hasDetached = true;
		Register(add: false);
		int num;
		if ((Object)(object)aircraft != (Object)null)
		{
			num = (((Object)(object)((Unit)aircraft).rb != (Object)null) ? 1 : 0);
			if (num != 0)
			{
				separationLocalPos = ((Component)aircraft).transform.InverseTransformPoint(((Component)this).transform.position);
				separationLocalRot = Quaternion.Inverse(((Component)aircraft).transform.rotation) * ((Component)this).transform.rotation;
				IgnoreAircraftCollisions();
			}
		}
		else
		{
			num = 0;
		}
		((Component)this).transform.SetParent((Transform)null);
		boosterRB = ((Component)this).gameObject.AddComponent<Rigidbody>();
		boosterRB.mass = boosterMass;
		boosterRB.linearDamping = boosterDrag;
		boosterRB.useGravity = true;
		boosterRB.interpolation = (RigidbodyInterpolation)1;
		if (num != 0)
		{
			boosterRB.isKinematic = true;
			separationTimer = 0f;
		}
		else
		{
			Release(Vector3.zero, Vector3.zero);
		}
		Object.Destroy((Object)(object)((Component)this).gameObject, despawnDelay);
	}

	private void IgnoreAircraftCollisions()
	{
		Collider[] componentsInChildren = ((Component)this).GetComponentsInChildren<Collider>(true);
		List<Collider> list = new List<Collider>(((Component)aircraft).GetComponentsInChildren<Collider>(true));
		foreach (UnitPart item in ((Unit)aircraft).partLookup)
		{
			if ((Object)(object)item != (Object)null)
			{
				list.AddRange(((Component)item).GetComponentsInChildren<Collider>(true));
			}
		}
		Collider[] array = componentsInChildren;
		foreach (Collider val in array)
		{
			foreach (Collider item2 in list)
			{
				if ((Object)(object)val != (Object)null && (Object)(object)item2 != (Object)null && !((Component)item2).transform.IsChildOf(((Component)this).transform))
				{
					Physics.IgnoreCollision(val, item2, true);
				}
			}
		}
	}

	private void Separate()
	{
		if ((Object)(object)aircraft == (Object)null || (Object)(object)((Unit)aircraft).rb == (Object)null)
		{
			separationTimer = -1f;
			Release(Vector3.zero, Vector3.zero);
			return;
		}
		separationTimer += Time.fixedDeltaTime;
		float t = Mathf.Min(separationTimer, separationTime);
		Vector3 rate;
		Vector3 val = SeparationOffset(t, out rate);
		Vector3 val2 = ((Unit)aircraft).rb.position + ((Unit)aircraft).rb.rotation * separationLocalPos;
		boosterRB.MovePosition(val2 + val);
		boosterRB.MoveRotation(((Unit)aircraft).rb.rotation * separationLocalRot);
		if (separationTimer >= separationTime)
		{
			separationTimer = -1f;
			Release(((Unit)aircraft).rb.GetPointVelocity(val2) + rate, ((Unit)aircraft).rb.angularVelocity);
		}
	}

	private void Release(Vector3 velocity, Vector3 angularVelocity)
	{
		boosterRB.isKinematic = false;
		boosterRB.collisionDetectionMode = (CollisionDetectionMode)2;
		if (velocity != Vector3.zero)
		{
			boosterRB.linearVelocity = velocity;
			boosterRB.angularVelocity = angularVelocity;
		}
		else if ((Object)(object)aircraft != (Object)null && (Object)(object)((Unit)aircraft).rb != (Object)null)
		{
			boosterRB.linearVelocity = ((Unit)aircraft).rb.linearVelocity;
		}
	}

	private void OnCollisionEnter(Collision collision)
	{
		if (separated && !hasImpacted)
		{
			hasImpacted = true;
			PlayImpactEffect();
			Object.Destroy((Object)(object)((Component)this).gameObject);
		}
	}

	private void PlayImpactEffect()
	{
		if (!((Object)(object)impactPrefab == (Object)null))
		{
			GameObject obj = Object.Instantiate<GameObject>(impactPrefab);
			obj.transform.position = ((Component)this).transform.position;
			obj.transform.rotation = ((Component)this).transform.rotation;
			Object.Destroy((Object)(object)obj, 5f);
		}
	}

	private void OnDestroy()
	{
		Register(add: false);
		if (foldedParts.Count > 0)
		{
			FinishUnfold();
		}
		if (!hasDetached && (Object)(object)aircraft != (Object)null)
		{
			isFiring = false;
		}
	}
}
