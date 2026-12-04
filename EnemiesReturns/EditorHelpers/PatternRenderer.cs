using RoR2;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using UnityEngine;

namespace EnemiesReturns.EditorHelpers
{
    public class PatternRenderer : MonoBehaviour
    {
        public enum Type
        {
            Circle,
            Cross,
            Triangle
        }

        public Type type;

        public int count = 8;

        public float radius = 8f;

        public float prefabRadius = 3.5f;

        public float rotation = 45f;

        public float distanceBetweenRows = 0;

        public class Pattern
        {
            public Vector3 center { get; set; }

            public Vector3 direction { get; set; } = Vector3.forward;


            protected Quaternion GetPlaneRotation()
            {
                var directionNormalized = direction.normalized;

                var normal = Vector3.up - Vector3.Dot(Vector3.up, directionNormalized) * directionNormalized;
                normal.Normalize();

                return Util.QuaternionSafeLookRotation(directionNormalized, normal);
            }

            protected Vector3 AllignWithDirection(Vector3 position, Quaternion plane)
            {
                return center + plane * position;
            }

            public virtual Vector3[] Generate()
            {
                return new Vector3[] { center };
            }
        }

        public class Circle : Pattern
        {
            public int count = 8;

            public float radius = 11.5f;

            public override Vector3[] Generate()
            {
                if (count <= 0) return new Vector3[0];

                Vector3[] points = new Vector3[count];
                float angleStep = 360f / count;

                var direction = GetPlaneRotation();

                for (int i = 0; i < count; i++)
                {
                    float angle = (i * angleStep) * Mathf.Deg2Rad;
                    Vector3 offset = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                    points[i] = AllignWithDirection(offset, direction);
                }

                return points;
            }
        }

        public class Cross : Pattern
        {
            public int pointsPerArm = 2;

            public float distance = 8.5f;

            public float rotationInternal = 45f;

            public override Vector3[] Generate()
            {
                if (pointsPerArm < 0) pointsPerArm = 0;

                Vector3[] points = new Vector3[1 + pointsPerArm * 4];

                int index = 0;
                points[index++] = center;

                Quaternion rot = Quaternion.AngleAxis(rotationInternal, Vector3.up);
                var axisA = rot * Vector3.right;
                var axisB = rot * Vector3.forward;

                var direction = GetPlaneRotation();

                for (int i = 1; i <= pointsPerArm; i++)
                {
                    float d = distance * i;

                    points[index++] = AllignWithDirection(axisA * d, direction); // right
                    points[index++] = AllignWithDirection(-axisA * d, direction); // left
                    points[index++] = AllignWithDirection(axisB * d, direction); // forward / up
                    points[index++] = AllignWithDirection(-axisB * d, direction); // back  / down
                }

                return points;
            }
        }

        public class Triangle : Pattern
        {
            public int rowCount = 3;

            public float distanceBetweenRows = 6.5f;

            public float distanceBetweenPoints = 8f;

            public override Vector3[] Generate()
            {
                if (rowCount <= 0) return new Vector3[0];

                int total = rowCount * (rowCount + 1) / 2;
                Vector3[] points = new Vector3[total];

                float rowCenterOffset = (rowCount - 1) * 0.5f;

                int index = 0;

                var direction = GetPlaneRotation();

                for (int r = 0; r < rowCount; r++)
                {
                    int pointsInRow = r + 1;
                    float v = (r - rowCenterOffset) * distanceBetweenRows;
                    float halfSpan = r * 0.5f;

                    for (int i = 0; i < pointsInRow; i++)
                    {
                        float u = (i - halfSpan) * distanceBetweenPoints;
                        points[index++] = AllignWithDirection(new Vector3(u, 0f, v), direction);
                    }
                }

                return points;
            }
        }

        private void OnDrawGizmos()
        {
            Pattern pattern = null;
            if (type == Type.Circle)
            {
                pattern = new Circle()
                {
                    center = transform.position,
                    count = count,
                    radius = radius,
                    direction = transform.forward
                };
            }
            else if (type == Type.Cross)
            {
                pattern = new Cross()
                {
                    center = transform.position,
                    distance = radius,
                    pointsPerArm = count,
                    rotationInternal = rotation,
                    direction = transform.forward
                };
            }
            else if (type == Type.Triangle)
            {
                pattern = new Triangle()
                {
                    center = transform.position,
                    distanceBetweenPoints = radius,
                    distanceBetweenRows = distanceBetweenRows,
                    direction = transform.forward,
                    rowCount = count
                };
            }

            if (pattern != null)
            {
                var points = pattern.Generate();
                foreach (var point in points)
                {
                    Gizmos.color = Color.yellow;
                    Gizmos.DrawSphere(point, prefabRadius);
                }
            }
        }

    }
}
