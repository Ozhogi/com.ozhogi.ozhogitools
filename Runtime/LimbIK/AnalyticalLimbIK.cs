using UnityEngine;

namespace OzhogiTools
{
	public static class AnalyticalLimbIK
	{
		private const float Epsilon = 0.0001f;

		public static bool TrySolve(
			Vector3 rootPosition,
			Vector3 targetPosition,
			Vector3 goalPosition,
			float upperLength,
			float lowerLength,
			out Vector3 jointPosition,
			out Vector3 endPosition)
		{
			jointPosition = rootPosition;
			endPosition = rootPosition;

			Vector3 toTarget = targetPosition - rootPosition;
			float distance = toTarget.magnitude;
			if (distance < Epsilon || upperLength < Epsilon || lowerLength < Epsilon)
			{
				return false;
			}

			Vector3 direction = toTarget / distance;
			float minDistance = Mathf.Abs(upperLength - lowerLength) + Epsilon;
			float maxDistance = upperLength + lowerLength - Epsilon;
			float solvedDistance = Mathf.Clamp(distance, minDistance, maxDistance);
			Vector3 solvedTarget = rootPosition + direction * solvedDistance;

			float cosine = (upperLength * upperLength + solvedDistance * solvedDistance - lowerLength * lowerLength)
			               / (2f * upperLength * solvedDistance);
			float rootAngle = Mathf.Acos(Mathf.Clamp(cosine, -1f, 1f));

			Vector3 goalOffset = goalPosition - rootPosition;
			Vector3 bendDirection = goalOffset - Vector3.Project(goalOffset, direction);
			if (bendDirection.sqrMagnitude < Epsilon * Epsilon)
			{
				bendDirection = Vector3.Cross(direction, Vector3.up);
			}
			if (bendDirection.sqrMagnitude < Epsilon * Epsilon)
			{
				bendDirection = Vector3.Cross(direction, Vector3.forward);
			}
			if (bendDirection.sqrMagnitude < Epsilon * Epsilon)
			{
				return false;
			}
			bendDirection.Normalize();

			Vector3 upperDirection = direction * Mathf.Cos(rootAngle) + bendDirection * Mathf.Sin(rootAngle);
			jointPosition = rootPosition + upperDirection.normalized * upperLength;
			endPosition = solvedTarget;
			return true;
		}
	}
}