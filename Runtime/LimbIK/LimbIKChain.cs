using UnityEngine;

namespace OzhogiTools
{
	[System.Serializable]
	public sealed class LimbIKChain
	{
		[Header("Limb")]
		[Tooltip("First bone in the chain: thigh or upper arm.")]
		public Transform upperBone;

		[Tooltip("Middle bone in the chain: shin or forearm.")]
		public Transform lowerBone;

		[Tooltip("End bone in the chain: foot or hand.")]
		public Transform endBone;

		[Header("Effector")]
		[Tooltip("IK Target: the end bone copies its position and rotation exactly.")]
		public Transform ikTarget;

		[Tooltip("Goal: target for the knee or elbow; defines the bend plane. If empty, the current animation bend is used.")]
		public Transform goal;

		[Header("Contact")]
		[Tooltip("Layers tested by the contact ray along the limb. Leave empty to disable contact.")]
		public LayerMask contactLayers;

		[Tooltip("Distance kept between the effector and the hit surface.")]
		public float effectorOffset = 0.05f;

		private const float Epsilon = 0.000001f;
		private const float ProbeMargin = 0.25f;
		private const float ContactBand = 0.12f;
		private const float BlendTime = 0.03f;
		private const float PositionSmoothTime = 0.04f;

		private float upperLength;
		private float lowerLength;
		private Vector3 endLocalOffset;

		private bool hasResolvedPose;
		private Vector3 resolvedTargetPosition;
		private Quaternion resolvedTargetRotation;
		private Vector3 resolvedJointPosition;

		private bool hasContactProbe;
		private Vector3 contactProbeOrigin;
		private bool isContacting;
		private float contactWeight;
		private Vector3 correctedTargetPosition;

		public bool IsValid => upperBone != null && lowerBone != null && endBone != null && ikTarget != null;
		public bool HasResolvedPose => hasResolvedPose;
		public bool IsContacting => isContacting;
		public bool HasContactProbe => hasContactProbe;
		public Vector3 ResolvedTargetPosition => resolvedTargetPosition;
		public Quaternion ResolvedTargetRotation => resolvedTargetRotation;
		public Vector3 ResolvedJointPosition => resolvedJointPosition;
		public Vector3 ContactProbeOrigin => contactProbeOrigin;

		public void CaptureLengths()
		{
			if (!IsValid)
			{
				return;
			}

			upperLength = Vector3.Distance(upperBone.position, lowerBone.position);
			lowerLength = Vector3.Distance(lowerBone.position, endBone.position);
			endLocalOffset = endBone.localPosition;

			resolvedTargetPosition = ikTarget.position;
			resolvedTargetRotation = ikTarget.rotation;
			resolvedJointPosition = lowerBone.position;
			contactProbeOrigin = ikTarget.position;
			hasContactProbe = false;
			hasResolvedPose = true;
			isContacting = false;
			contactWeight = 0f;
			correctedTargetPosition = ikTarget.position;
		}

		public void Solve()
		{
			if (!IsValid)
			{
				return;
			}

			if (!hasResolvedPose)
			{
				CaptureLengths();
			}

			if (!hasResolvedPose)
			{
				return;
			}

			Vector3 baseTargetPosition = ikTarget.position;
			Quaternion baseTargetRotation = ikTarget.rotation;
			ResolveContact(baseTargetPosition, baseTargetRotation, out Vector3 targetPosition, out Quaternion targetRotation);

			Vector3 goalPosition = goal != null ? goal.position : lowerBone.position;
			if (!AnalyticalLimbIK.TrySolve(upperBone.position, targetPosition, goalPosition, upperLength, lowerLength,
				    out Vector3 jointPosition, out Vector3 endPosition))
			{
				return;
			}

			resolvedJointPosition = jointPosition;

			Vector3 upperDirection = lowerBone.position - upperBone.position;
			Vector3 targetUpperDirection = jointPosition - upperBone.position;
			if (upperDirection.sqrMagnitude < Epsilon || targetUpperDirection.sqrMagnitude < Epsilon)
			{
				return;
			}

			upperBone.rotation = Quaternion.FromToRotation(upperDirection.normalized, targetUpperDirection.normalized) * upperBone.rotation;

			Vector3 lowerDirection = lowerBone.TransformDirection(endLocalOffset);
			Vector3 targetLowerDirection = endPosition - lowerBone.position;
			if (lowerDirection.sqrMagnitude < Epsilon || targetLowerDirection.sqrMagnitude < Epsilon)
			{
				return;
			}

			lowerBone.rotation = Quaternion.FromToRotation(lowerDirection.normalized, targetLowerDirection.normalized) * lowerBone.rotation;

			endBone.SetPositionAndRotation(targetPosition, targetRotation);

			resolvedTargetPosition = targetPosition;
			resolvedTargetRotation = targetRotation;
		}

		private void ResolveContact(Vector3 basePosition, Quaternion baseRotation, out Vector3 targetPosition, out Quaternion targetRotation)
		{
			targetPosition = basePosition;
			targetRotation = baseRotation;

			Vector3 toTarget = basePosition - upperBone.position;
			float distance = toTarget.magnitude;
			if (contactLayers.value != 0 && distance >= Epsilon)
			{
				Vector3 direction = toTarget / distance;
				float offset = Mathf.Max(0f, effectorOffset);
				Vector3 probeOrigin = basePosition - direction * ProbeMargin;
				contactProbeOrigin = probeOrigin;
				hasContactProbe = true;

				float castDistance = ProbeMargin + offset + ContactBand;
				if (Physics.Raycast(probeOrigin, direction, out RaycastHit hit,
					castDistance, contactLayers, QueryTriggerInteraction.Ignore))
				{
					Vector3 surfaceNormal = hit.normal;
					float signedDistance = Vector3.Dot(basePosition - hit.point, surfaceNormal);
					float approach = offset - signedDistance;
					if (approach > 0f)
					{
						float strength = ContactBand <= 0f ? 1f : Mathf.Clamp01(approach / ContactBand);
						Vector3 desiredCorrected = basePosition + surfaceNormal * approach;
						float positionSmooth = Mathf.Clamp01(Time.deltaTime / PositionSmoothTime);
						correctedTargetPosition = Vector3.Lerp(correctedTargetPosition, desiredCorrected, positionSmooth);
						UpdateContactWeight(strength);
					}
					else
					{
						UpdateContactWeight(0f);
					}
				}
				else
				{
					UpdateContactWeight(0f);
				}
			}
			else
			{
				hasContactProbe = false;
				contactProbeOrigin = basePosition;
				UpdateContactWeight(0f);
			}

			targetPosition = Vector3.Lerp(basePosition, correctedTargetPosition, contactWeight);
		}

		private void UpdateContactWeight(float targetWeight)
		{
			float deltaTime = Mathf.Max(Time.deltaTime, Epsilon);
			float blendStep = BlendTime <= 0f ? 1f : deltaTime / BlendTime;
			contactWeight = Mathf.MoveTowards(contactWeight, targetWeight, blendStep);
			isContacting = contactWeight > 0.001f;
		}
	}
}