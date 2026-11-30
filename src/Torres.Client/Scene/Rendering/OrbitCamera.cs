using System;

using Microsoft.Xna.Framework;

namespace Torres.Client.Scene
{
    internal sealed class OrbitCamera
    {
        private const float FieldOfViewDegrees = 35f;
        private const float NearPlaneDistance = 0.1f;
        private const float FarPlaneDistance = 100f;
        private const float InitialYawDegrees = 0f;
        private const float InitialPitchDegrees = 41.6f;
        private const float InitialDistanceToCenter = 17.5f;
        private const float MinimumPitchDegrees = 15f;
        private const float MaximumPitchDegrees = 85f;
        private const float MinimumDistanceToCenter = 6f;
        private const float MaximumDistanceToCenter = 24f;
        private const float YawDegreesPerPixel = 0.46f;
        private const float PitchDegreesPerPixel = 0.34f;
        private const float ZoomPerWheelUnit = 0.001f;
        private const float UnchangedDistanceFactor = 1f;
        private const float OrbitCenterHeight = 0f;
        private const float OrbitCenterForward = 1.15f;
        private const float HalfAngleDivisor = 2f;
        private const float NarrowestUnwidenedAspectRatio = 1.78f;
        private const float NoWidening = 1f;

        private static readonly Vector3 _orbitCenter = new Vector3(0f, OrbitCenterHeight, OrbitCenterForward);

        private float _yawDegrees = InitialYawDegrees;
        private float _pitchDegrees = InitialPitchDegrees;
        private float _distanceToCenter = InitialDistanceToCenter;

        internal void Rotate(Vector2 dragStepPixels)
        {
            _yawDegrees -= dragStepPixels.X * YawDegreesPerPixel;
            _pitchDegrees = MathHelper.Clamp(
                _pitchDegrees + (dragStepPixels.Y * PitchDegreesPerPixel),
                MinimumPitchDegrees,
                MaximumPitchDegrees);
        }

        internal void Zoom(float wheelDelta)
        {
            float zoomFactor = UnchangedDistanceFactor - (wheelDelta * ZoomPerWheelUnit);
            _distanceToCenter = MathHelper.Clamp(_distanceToCenter * zoomFactor, MinimumDistanceToCenter, MaximumDistanceToCenter);
        }

        internal Matrix CreateViewMatrix()
        {
            float yawRadians = MathHelper.ToRadians(_yawDegrees);
            float pitchRadians = MathHelper.ToRadians(_pitchDegrees);
            float horizontalReach = MathF.Cos(pitchRadians) * _distanceToCenter;
            var cameraOffset = new Vector3(
                MathF.Sin(yawRadians) * horizontalReach,
                MathF.Sin(pitchRadians) * _distanceToCenter,
                MathF.Cos(yawRadians) * horizontalReach);
            Matrix viewMatrix = Matrix.CreateLookAt(_orbitCenter + cameraOffset, _orbitCenter, Vector3.Up);

            return viewMatrix;
        }

        internal static Matrix CreateProjectionMatrix(float aspectRatio)
        {
            float baseHalfTangent = MathF.Tan(MathHelper.ToRadians(FieldOfViewDegrees) / HalfAngleDivisor);
            float wideningFactor = MathF.Max(NoWidening, NarrowestUnwidenedAspectRatio / aspectRatio);
            float fieldOfViewRadians = HalfAngleDivisor * MathF.Atan(baseHalfTangent * wideningFactor);
            Matrix projectionMatrix = Matrix.CreatePerspectiveFieldOfView(
                fieldOfViewRadians, aspectRatio, NearPlaneDistance, FarPlaneDistance);

            return projectionMatrix;
        }
    }
}
