using System.Collections.Generic;
using Mirage;
using UnityEngine;

namespace Hydra;

public class AircraftLaunchBooster : MonoBehaviour
{
	private struct FoldedPart
	{
		public Transform source;

		public Renderer sourceRenderer;

		public Transform clone;

		public Renderer cloneRenderer;

		public Transform pivot;

		public float sign;
	}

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

	private Hangar spawnHangar;

	private float doorWaitTimer;

	private bool waitForDoors;

	private static readonly Dictionary<Aircraft, Hangar> spawnHangars = new Dictionary<Aircraft, Hangar>();

	private static readonly List<Aircraft> pruneList = new List<Aircraft>();

	private void Start()
	{
		if ((Object)aircraft == (Object)null || (Object)aircraft.definition == (Object)null)
		{
			return;
		}
		aircraftMass = ((UnitDefinition)aircraft.definition).mass;
		if (TryGetSpawnHangarKey(aircraft, out var key))
		{
			spawnHangars.TryGetValue(aircraft, out spawnHangar);
			if (((NetworkBehaviour)aircraft).IsServer)
			{
				aircraft.NetworkspawningHangar = null;
			}
			if (skipHangarUnitJson != null && skipHangarUnitJson.Contains(key))
			{
				Object.Destroy((Object)((Component)this).gameObject);
				return;
			}
			if (delayHangarUnitJson != null && delayHangarUnitJson.Contains(key))
			{
				delayTimer = delayTimerForHangarUnit;
				waitForDoors = true;
			}
			if (objectsToShowAfterLaunchCompatibleHangarUnitJson != null && !objectsToShowAfterLaunchCompatibleHangarUnitJson.Contains(key))
			{
				objectsToShowAfterLaunch = new List<Renderer>();
			}
		}
		initialYawAngle = ((Component)this).transform.eulerAngles.y;
		if (IsLaunchSpawn(aircraft))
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
					if ((Object)item != (Object)null)
					{
						item.enabled = false;
					}
				}
				CreateFoldedParts();
			}
			if (delayTimer <= 0f && DoorsOpen())
			{
				StartFiring();
			}
		}
		else
		{
			Object.Destroy((Object)((Component)this).gameObject);
		}
	}

	private void Update()
	{
		if (activated && !isFiring)
		{
			delayTimer -= Time.deltaTime;
			if (delayTimer <= 0f)
			{
				doorWaitTimer += Time.deltaTime;
				if (DoorsOpen() || doorWaitTimer > 15f)
				{
					StartFiring();
				}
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

	private bool DoorsOpen()
	{
		if (!waitForDoors || (Object)spawnHangar == (Object)null || spawnHangar.doors == null || spawnHangar.doors.Length == 0)
		{
			return true;
		}
		return spawnHangar.NetworkdoorState.openAmount >= 0.95f;
	}

	private void StartFiring()
	{
		isFiring = true;
		ParticleSystem[] array = particleSystems;
		foreach (ParticleSystem val in array)
		{
			if ((Object)(object)val != (Object)null)
			{
				val.Play();
			}
		}
		AudioSource[] array2 = audioSources;
		foreach (AudioSource val2 in array2)
		{
			if ((Object)(object)val2 != (Object)null)
			{
				val2.Play();
			}
		}
		Light[] array3 = lights;
		foreach (Light val3 in array3)
		{
			if ((Object)(object)val3 != (Object)null)
			{
				((Behaviour)val3).enabled = true;
			}
		}
		afterFireTimer = afterFireDelay;
		hasExecutedAfterFire = false;
	}

	public static bool TryGetSpawnHangarKey(Aircraft aircraft, out string key)
	{
		key = null;
		if ((Object)aircraft == (Object)null)
		{
			return false;
		}
		Hangar hangar = aircraft.NetworkspawningHangar;
		if ((Object)hangar != (Object)null)
		{
			if (!spawnHangars.TryGetValue(aircraft, out var value) || (Object)value != (Object)hangar)
			{
				Prune();
				spawnHangarKeys[aircraft] = hangar.attachedUnit?.definition?.jsonKey;
				spawnHangars[aircraft] = hangar;
			}
		}
		return spawnHangarKeys.TryGetValue(aircraft, out key);
	}

	private static void Prune()
	{
		pruneList.Clear();
		foreach (Aircraft key in spawnHangarKeys.Keys)
		{
			if ((Object)key == (Object)null)
			{
				pruneList.Add(key);
			}
		}
		foreach (Aircraft item in pruneList)
		{
			spawnHangarKeys.Remove(item);
			spawnHangars.Remove(item);
		}
		pruneList.Clear();
	}

	public static void RememberSpawnHangar(Aircraft aircraft)
	{
		TryGetSpawnHangarKey(aircraft, out var _);
	}

	public static bool IsLaunchSpawn(Aircraft aircraft)
	{
		if ((int)GameManager.gameState == 4 || !((Unit)aircraft).networked)
		{
			return false;
		}
		TryGetSpawnHangarKey(aircraft, out var _);
		return spawnHangars.ContainsKey(aircraft);
	}

	public static bool IsSledAttached(Aircraft aircraft)
	{
		if ((Object)aircraft != (Object)null && attachedSleds.TryGetValue(aircraft, out var value))
		{
			return value > 0;
		}
		return false;
	}

	private void Register(bool add)
	{
		if (!((Object)aircraft == (Object)null) && registered != add)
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
			if (hasDetached || (Object)aircraft == (Object)null || !isFiring || (Object)((Unit)aircraft).rb == (Object)null)
			{
				return;
			}
			if (((Unit)aircraft).LocalSim)
			{
				Vector3 forward = ((Component)this).transform.forward;
				Vector3 position = ((Component)this).transform.position;
				((Unit)aircraft).rb.AddForceAtPosition(thrust * forward, position);
				ApplyGyroForce(((Unit)aircraft).rb);
			}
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
		float num = 0f;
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
			MeshFilter val = null;
			if (!(item is MeshRenderer) || !((Component)item).TryGetComponent<MeshFilter>(out val) || (Object)val.sharedMesh == (Object)null)
			{
				continue;
			}
			Transform transform2 = ((Component)item).transform;
			Bounds bounds = val.sharedMesh.bounds;
			float x = transform.InverseTransformPoint(transform2.TransformPoint(bounds.center)).x;
			Transform val2 = null;
			float num = float.MaxValue;
			Transform[] array = foldPivots;
			foreach (Transform val3 in array)
			{
				if (!((Object)val3 == (Object)null))
				{
					float x2 = transform.InverseTransformPoint(val3.position).x;
					if (Mathf.Sign(x2) == Mathf.Sign(x) && Mathf.Abs(x2 - x) < num)
					{
						num = Mathf.Abs(x2 - x);
						val2 = val3;
					}
				}
			}
			if (!((Object)val2 == (Object)null))
			{
				GameObject val4 = new GameObject(((Object)item).name + "_folded");
				val4.layer = ((Component)item).gameObject.layer;
				val4.transform.SetParent(transform, false);
				val4.AddComponent<MeshFilter>().sharedMesh = val.sharedMesh;
				MeshRenderer val5 = val4.AddComponent<MeshRenderer>();
				((Renderer)val5).shadowCastingMode = item.shadowCastingMode;
				((Renderer)val5).sharedMaterials = item.sharedMaterials;
				foldedParts.Add(new FoldedPart
				{
					source = transform2,
					sourceRenderer = item,
					clone = val4.transform,
					cloneRenderer = (Renderer)val5,
					pivot = val2,
					sign = Mathf.Sign(transform.InverseTransformPoint(val2.position).x)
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
		if (!(unfoldProgress < 0f))
		{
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
	}

	private void PoseFoldedParts()
	{
		if ((Object)aircraft == (Object)null)
		{
			return;
		}
		Vector3 forward = ((Component)aircraft).transform.forward;
		float num = foldAngle * (1f - Mathf.SmoothStep(0f, 1f, unfoldProgress));
		foreach (FoldedPart foldedPart in foldedParts)
		{
			if (!((Object)foldedPart.clone == (Object)null) && !((Object)foldedPart.source == (Object)null) && !((Object)foldedPart.pivot == (Object)null))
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
			if ((Object)(object)item != (Object)null)
			{
				item.enabled = true;
			}
		}
		foreach (FoldedPart foldedPart in foldedParts)
		{
			if ((Object)foldedPart.clone != (Object)null)
			{
				Object.Destroy((Object)((Component)foldedPart.clone).gameObject);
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
			if ((Object)(object)item != (Object)null)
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
			if (!((Object)val == (Object)null))
			{
				val.Stop();
				ParticleSystem.EmissionModule emission = val.emission;
				emission.enabled = false;
			}
		}
		AudioSource[] array2 = audioSources;
		foreach (AudioSource val2 in array2)
		{
			if (!((Object)val2 == (Object)null))
			{
				val2.Stop();
				Object.Destroy((Object)val2);
			}
		}
		Light[] array3 = lights;
		foreach (Light val3 in array3)
		{
			if ((Object)val3 != (Object)null)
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
		if ((Object)aircraft != (Object)null)
		{
			num = (((Object)((Unit)aircraft).rb != (Object)null) ? 1 : 0);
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
		Object.Destroy((Object)((Component)this).gameObject, despawnDelay);
	}

	private void IgnoreAircraftCollisions()
	{
		Collider[] componentsInChildren = ((Component)this).GetComponentsInChildren<Collider>(true);
		List<Collider> list = new List<Collider>(((Component)aircraft).GetComponentsInChildren<Collider>(true));
		foreach (UnitPart item in ((Unit)aircraft).partLookup)
		{
			if ((Object)item != (Object)null)
			{
				list.AddRange(((Component)item).GetComponentsInChildren<Collider>(true));
			}
		}
		Collider[] array = componentsInChildren;
		foreach (Collider val in array)
		{
			foreach (Collider item2 in list)
			{
				if ((Object)val != (Object)null && (Object)item2 != (Object)null && !((Component)item2).transform.IsChildOf(((Component)this).transform))
				{
					Physics.IgnoreCollision(val, item2, true);
				}
			}
		}
	}

	private void Separate()
	{
		if ((Object)aircraft == (Object)null || (Object)((Unit)aircraft).rb == (Object)null)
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
		else if ((Object)aircraft != (Object)null && (Object)((Unit)aircraft).rb != (Object)null)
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
			Object.Destroy((Object)((Component)this).gameObject);
		}
	}

	private void PlayImpactEffect()
	{
		if (!((Object)impactPrefab == (Object)null))
		{
			GameObject obj = Object.Instantiate<GameObject>(impactPrefab);
			obj.transform.position = ((Component)this).transform.position;
			obj.transform.rotation = ((Component)this).transform.rotation;
			Object.Destroy((Object)obj, 5f);
		}
	}

	private void OnDestroy()
	{
		Register(add: false);
		if (foldedParts.Count > 0)
		{
			FinishUnfold();
		}
		if (!hasDetached && (Object)aircraft != (Object)null)
		{
			isFiring = false;
		}
	}
}
