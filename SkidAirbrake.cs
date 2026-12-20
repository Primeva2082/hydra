using System;
using System.Collections.Generic;
using Mirage;
using NuclearOption.PhysicalHUD;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Hydra;

public class SkidAirbrake : MonoBehaviour
{
	[SerializeField]
	private Aircraft aircraft;

	[SerializeField]
	private UnitPart part;

	[SerializeField]
	private LandingGear gear;

	[SerializeField]
	private Transform hinge;

	[SerializeField]
	private Transform stem;

	[SerializeField]
	private Transform panel;

	[SerializeField]
	private Transform[] followers;

	[SerializeField]
	private float maxAngle = -40.85f;

	[SerializeField]
	private float openSpeed = 1f;

	[SerializeField]
	private float dragAmount = 0.3f;

	[SerializeField]
	private float minRadarAlt = 100f;

	[SerializeField]
	private AudioSource airbrakeSound;

	[SerializeField]
	[Range(0f, 2f)]
	private float volumeMultiplier = 0.5f;

	[SerializeField]
	private float maxVolumeSpeed = 340f;

	[SerializeField]
	private float pitchMin = 0.5f;

	[SerializeField]
	private float pitchMax = 2f;

	[NonSerialized]
	private ControlInputs controlInputs;

	[NonSerialized]
	private Vector3 stemAngles;

	[NonSerialized]
	private Vector3 panelOffset;

	[NonSerialized]
	private Quaternion panelRotation;

	[NonSerialized]
	private bool posed;

	[NonSerialized]
	private float openAmount;

	[NonSerialized]
	private float hingeAmount;

	[NonSerialized]
	private Vector3[] followerPositions;

	[NonSerialized]
	private Quaternion[] followerRotations;

	[NonSerialized]
	private Vector3[] followerPivots;

	[NonSerialized]
	private Vector3[] followerAxes;

	[NonSerialized]
	private Component[] gauges;

	[NonSerialized]
	private float nextGaugeSearch;

	private void Start()
	{
		controlInputs = aircraft.GetInputs();
		stemAngles = stem.localEulerAngles;
		Quaternion val = Quaternion.Inverse(stem.localRotation);
		panelOffset = val * (panel.localPosition - stem.localPosition);
		panelRotation = val * panel.localRotation;
		int num = ((followers != null) ? followers.Length : 0);
		followerPositions = (Vector3[])(object)new Vector3[num];
		followerRotations = (Quaternion[])(object)new Quaternion[num];
		followerPivots = (Vector3[])(object)new Vector3[num];
		followerAxes = (Vector3[])(object)new Vector3[num];
		for (int i = 0; i < num; i++)
		{
			followerPositions[i] = followers[i].localPosition;
			followerRotations[i] = followers[i].localRotation;
		}
		if ((Object)(object)airbrakeSound != (Object)null)
		{
			((Behaviour)airbrakeSound).enabled = false;
		}
	}

	private void Update()
	{
		bool flag = (int)aircraft.gearState == 1;
		bool flag2 = flag && ((Unit)aircraft).radarAlt > minRadarAlt;
		UpdateGauges(flag2);
		float num = ((flag2 && controlInputs.throttle == 0f) ? 1f : 0f);
		openAmount = Mathf.MoveTowards(openAmount, num, openSpeed * Time.deltaTime);
		hingeAmount = (flag ? Mathf.MoveTowards(hingeAmount, openAmount, openSpeed * Time.deltaTime) : 0f);
		if (openAmount > 0f || hingeAmount > 0f || posed)
		{
			Pose(flag);
		}
		if ((Object)(object)airbrakeSound == (Object)null)
		{
			return;
		}
		if (openAmount > 0f)
		{
			float num2 = Mathf.Clamp01((((Unit)aircraft).speed - 5f) / maxVolumeSpeed);
			airbrakeSound.volume = Mathf.Sqrt(openAmount * num2) * volumeMultiplier;
			airbrakeSound.pitch = Mathf.Lerp(pitchMin, pitchMax, num2);
			((Behaviour)airbrakeSound).enabled = true;
			if (!airbrakeSound.isPlaying)
			{
				airbrakeSound.Play();
			}
		}
		else if (((Behaviour)airbrakeSound).enabled)
		{
			airbrakeSound.Stop();
			((Behaviour)airbrakeSound).enabled = false;
		}
	}

	private void Pose(bool moveHinge)
	{
		if (!posed)
		{
			for (int i = 0; i < followerPositions.Length; i++)
			{
				Transform parent = followers[i].parent;
				followerPivots[i] = parent.InverseTransformPoint(stem.position);
				followerAxes[i] = parent.InverseTransformDirection(stem.parent.right);
			}
		}
		if (moveHinge)
		{
			Vector3 hingeBaseAngles = gear.hingeBaseAngles;
			Vector3 val = hingeBaseAngles + new Vector3(gear.foldDegrees, 0f, 0f);
			hinge.localEulerAngles = new Vector3(Mathf.LerpAngle(val.x, hingeBaseAngles.x, hingeAmount), Mathf.LerpAngle(val.y, hingeBaseAngles.y, hingeAmount), Mathf.LerpAngle(val.z, hingeBaseAngles.z, hingeAmount));
		}
		float num = Mathf.LerpAngle(stemAngles.x, maxAngle, openAmount);
		Quaternion val2 = Quaternion.Euler(num, stemAngles.y, stemAngles.z);
		stem.localRotation = val2;
		panel.localPosition = stem.localPosition + val2 * panelOffset;
		panel.localRotation = val2 * panelRotation;
		float num2 = Mathf.DeltaAngle(stemAngles.x, num);
		for (int j = 0; j < followerPositions.Length; j++)
		{
			Quaternion val3 = Quaternion.AngleAxis(num2, followerAxes[j]);
			followers[j].localPosition = followerPivots[j] + val3 * (followerPositions[j] - followerPivots[j]);
			followers[j].localRotation = val3 * followerRotations[j];
		}
		posed = openAmount > 0f || hingeAmount > 0f;
	}

	private void UpdateGauges(bool available)
	{
		if (!((Object)(object)aircraft.Player == (Object)null) && ((NetworkBehaviour)aircraft.Player).IsLocalPlayer)
		{
			if (Time.unscaledTime >= nextGaugeSearch)
			{
				nextGaugeSearch = Time.unscaledTime + 1f;
				gauges = FindGauges();
			}
			SetGauges(available);
		}
	}

	private Component[] FindGauges()
	{
		List<Component> list = new List<Component>();
		ThrottleGauge[] array = Object.FindObjectsByType<ThrottleGauge>((FindObjectsSortMode)0);
		foreach (ThrottleGauge val in array)
		{
			if ((Object)(object)val.aircraft == (Object)(object)aircraft)
			{
				list.Add((Component)(object)val);
			}
		}
		PhysicalThrottleGauge[] array2 = Object.FindObjectsByType<PhysicalThrottleGauge>((FindObjectsSortMode)0);
		foreach (PhysicalThrottleGauge val2 in array2)
		{
			if ((Object)(object)((PhysicalHUDApp)val2).aircraft == (Object)(object)aircraft)
			{
				list.Add((Component)(object)val2);
			}
		}
		return list.ToArray();
	}

	private void SetGauges(bool available)
	{
		if (gauges == null)
		{
			return;
		}
		Component[] array = gauges;
		foreach (Component val in array)
		{
			ThrottleGauge val2 = (ThrottleGauge)(object)((val is ThrottleGauge) ? val : null);
			if (val2 != null && val2.airbrake != available)
			{
				val2.airbrake = available;
				ThrottleGauge.ThrottleRegion[] throttleRegions = val2.throttleRegions;
				foreach (ThrottleGauge.ThrottleRegion val3 in throttleRegions)
				{
					if (val3.start == 0f && val3.end == 0f)
					{
						val3.name = (available ? "AIRBRAKE" : "0%");
					}
				}
				val2.throttlePrev = -1f;
			}
			else
			{
				PhysicalThrottleGauge val4 = (PhysicalThrottleGauge)(object)((val is PhysicalThrottleGauge) ? val : null);
				if (val4 != null && val4.airbrake != available)
				{
					val4.airbrake = available;
					val4.textThrottlePrev = -1f;
					val4.lastTextMode = int.MinValue;
				}
			}
		}
	}

	private void FixedUpdate()
	{
		if (openAmount > 0f && !((Unit)aircraft).remoteSim)
		{
			Vector3 val = part.rb.linearVelocity - ((Unit)aircraft).GetWindVelocity();
			float num = dragAmount * ((Unit)aircraft).airDensity * val.sqrMagnitude;
			part.rb.AddForce(openAmount * num * -val.normalized);
		}
	}
}
