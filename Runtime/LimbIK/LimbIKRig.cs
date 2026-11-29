using UnityEngine;

namespace OzhogiTools
{
	[DefaultExecutionOrder(100)]
	public class LimbIKRig : MonoBehaviour
	{
		[Tooltip("Limb chains solved after animation evaluation.")]
		[SerializeField] private LimbIKChain[] chains;

		private void Awake()
		{
			if (chains == null)
			{
				return;
			}

			for (int index = 0; index < chains.Length; index++)
			{
				chains[index].CaptureLengths();
			}
		}

		private void LateUpdate()
		{
			if (chains == null)
			{
				return;
			}

			for (int index = 0; index < chains.Length; index++)
			{
				chains[index].Solve();
			}
		}

		private void OnDrawGizmosSelected()
		{
			if (chains == null)
			{
				return;
			}

			for (int index = 0; index < chains.Length; index++)
			{
				LimbIKChain chain = chains[index];
				if (!chain.IsValid)
				{
					continue;
				}

				Gizmos.color = Color.green;
				Gizmos.DrawLine(chain.upperBone.position, chain.lowerBone.position);
				Gizmos.DrawLine(chain.lowerBone.position, chain.endBone.position);

				Vector3 resolvedTarget = chain.HasResolvedPose ? chain.ResolvedTargetPosition : chain.ikTarget.position;
				Quaternion resolvedRotation = chain.HasResolvedPose ? chain.ResolvedTargetRotation : chain.ikTarget.rotation;
				Vector3 expectedJoint = chain.HasResolvedPose ? chain.ResolvedJointPosition : chain.lowerBone.position;

				if (chain.HasContactProbe)
				{
					Gizmos.color = Color.gray;
					Gizmos.DrawLine(chain.ContactProbeOrigin, resolvedTarget);
				}

				Gizmos.color = new Color(0.3f, 0.6f, 1f);
				Gizmos.DrawWireSphere(expectedJoint, 0.035f);
				Gizmos.DrawLine(chain.upperBone.position, expectedJoint);
				Gizmos.DrawLine(expectedJoint, resolvedTarget);

				DrawExpectedTransform(resolvedTarget, resolvedRotation, chain.IsContacting ? Color.magenta : Color.yellow);

				if (chain.goal != null)
				{
					Gizmos.color = new Color(0.2f, 1f, 0.8f);
					Gizmos.DrawWireSphere(chain.goal.position, 0.04f);
					Gizmos.DrawLine(chain.upperBone.position, chain.goal.position);
				}
			}
		}

		private static void DrawExpectedTransform(Vector3 position, Quaternion rotation, Color color)
		{
			Matrix4x4 previousMatrix = Gizmos.matrix;
			Color previousColor = Gizmos.color;

			Gizmos.matrix = Matrix4x4.TRS(position, rotation, Vector3.one);
			Gizmos.color = color;
			Gizmos.DrawWireCube(Vector3.zero, Vector3.one * 0.1f);

			Gizmos.color = Color.red;
			Gizmos.DrawLine(Vector3.zero, Vector3.right * 0.16f);
			Gizmos.color = Color.green;
			Gizmos.DrawLine(Vector3.zero, Vector3.up * 0.16f);
			Gizmos.color = Color.blue;
			Gizmos.DrawLine(Vector3.zero, Vector3.forward * 0.16f);

			Gizmos.matrix = previousMatrix;
			Gizmos.color = previousColor;
		}
	}
}