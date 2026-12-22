using UnityEditor.EditorTools;
using UnityEditor.SettingsManagement;
using UnityEngine;
using UnityEngine.ProBuilder;

namespace UnityEditor.ProBuilder
{
    enum SnapAxis
    {
        /// <summary>
        /// When an <see cref="EditorTool"/> is modifying vertices, snap vertex positions only to the axis that is currently moving.
        /// </summary>
        ActiveAxis,
        /// <summary>
        /// When an <see cref="EditorTool"/> is modifying vertices, snap vertex positions in all axis directions.
        /// </summary>
        AllAxes
    }

    enum SnapMode
    {
        None,
        Relative,
        World
    }

    // Snapping for ProBuilder tools. If ProGrids is active, ProGrids settings will take priority. Otherwise the Unity
    // EditorSnap state is used.
    static class EditorSnapping
    {
        [UserSetting("Snap Settings", "Snap as Group", "When enabled, selected mesh elements will keep their relative offsets when snapping to the grid. When disabled, every element in the selection is snapped to grid independently.")]
        static Pref<bool> s_SnapAsGroup = new Pref<bool>("ProBuilder.SnapSettings.s_SnapAsGroup", true, SettingsScope.User);


        [UserSetting("Snap Settings", "Snap Axis", "When an Editor Tool is modifying vertices, this setting determines in which directions the affected vertices will snap.")]
        static Pref<SnapAxis> s_SnapAxis = new Pref<SnapAxis>("ProBuilder.SnapSettings.s_SnapAxis", SnapAxis.ActiveAxis, SettingsScope.User);

        public static SnapMode snapMode
        {
            get
            {
                if (EditorSnapSettings.incrementalSnapActive)
                    return SnapMode.Relative;
                if (ProGridsInterface.SnapEnabled() || EditorSnapSettings.gridSnapActive && IsWorldAlignedPivotRotation(Tools.pivotRotation))
                    return SnapMode.World;
                return SnapMode.None;
            }
        }

        // Grid snapping rounds to absolute grid positions, which only makes sense when handles are aligned to the grid.
        // Unity 6000.4 added the Grid handle rotation, which aligns handles to the grid like Global does to the world.
        internal static bool IsWorldAlignedPivotRotation(PivotRotation pivotRotation)
        {
#if PROBUILDER_GRID_HANDLE_ROTATION
            return pivotRotation == PivotRotation.Global || pivotRotation == PivotRotation.Grid;
#else
            return pivotRotation == PivotRotation.Global;
#endif
        }

        // The vertex, edge and face tools snap in world space with world aligned handles, so with the Grid handle
        // rotation they can only grid snap when the grid is the default World grid.
        internal static bool CanVertexToolsGridSnap(PivotRotation pivotRotation)
        {
#if PROBUILDER_GRID_HANDLE_ROTATION
            if (pivotRotation == PivotRotation.Grid)
                return EditorSnapSettings.gridRotation == Quaternion.identity && EditorSnapSettings.gridPosition == Vector3.zero;
#endif
            return pivotRotation == PivotRotation.Global;
        }

        // Grid snapping happens in grid space. With the Grid handle rotation, grid space follows the position and
        // rotation of the Custom grid, like Unity's own grid snapping does. Otherwise grid space is world space.
        internal static bool useGridSpace
        {
            get
            {
#if PROBUILDER_GRID_HANDLE_ROTATION
                return Tools.pivotRotation == PivotRotation.Grid && !ProGridsInterface.IsActive();
#else
                return false;
#endif
            }
        }

        internal static Vector3 gridOrigin
        {
            get
            {
#if PROBUILDER_GRID_HANDLE_ROTATION
                if (useGridSpace)
                    return EditorSnapSettings.gridPosition;
#endif
                return Vector3.zero;
            }
        }

        internal static Quaternion gridRotation
        {
            get
            {
#if PROBUILDER_GRID_HANDLE_ROTATION
                if (useGridSpace)
                    return EditorSnapSettings.gridRotation;
#endif
                return Quaternion.identity;
            }
        }

        internal static Vector3 WorldToGridPoint(Vector3 point) => Quaternion.Inverse(gridRotation) * (point - gridOrigin);

        internal static Vector3 GridToWorldPoint(Vector3 point) => gridRotation * point + gridOrigin;

        // Snaps a world space point to the grid. Each component of snap is the step along that grid axis; 0 leaves
        // the axis unchanged.
        internal static Vector3 SnapToGrid(Vector3 point, Vector3 snap)
        {
            if (!useGridSpace)
                return ProBuilderSnapping.Snap(point, snap);

            return GridToWorldPoint(ProBuilderSnapping.Snap(WorldToGridPoint(point), snap));
        }

        const float k_GridAxisEpsilon = .0001f;

        // Whether a plane is parallel to one of the grid planes, which lets the points on it snap to the grid.
        internal static bool IsGridAlignedPlane(Vector3 planeNormal)
        {
            if (!useGridSpace)
                return Math.IsCardinalAxis(planeNormal);

            return GetGridAxisAlongNormal(planeNormal) >= 0;
        }

        // Snapping mask for a grid aligned plane: 0 on the grid axis along the plane normal, 1 on the two other axes,
        // so that snapping keeps the point on the plane.
        internal static Vector3 GetGridSnapMask(Vector3 planeNormal)
        {
            if (!useGridSpace)
                return ProBuilderSnapping.GetSnappingMaskBasedOnNormalVector(planeNormal);

            var mask = Vector3.one;
            var axis = GetGridAxisAlongNormal(planeNormal);
            if (axis >= 0)
                mask[axis] = 0f;
            return mask;
        }

        // Index of the grid axis that the plane normal follows, or -1 when the plane is not parallel to a grid plane.
        // The tolerance applies to the two other components, so a face tilted by a fraction of a degree is rejected.
        static int GetGridAxisAlongNormal(Vector3 planeNormal)
        {
            var normal = Quaternion.Inverse(gridRotation) * planeNormal.normalized;
            for (int i = 0; i < 3; i++)
            {
                if (Mathf.Abs(normal[(i + 1) % 3]) < k_GridAxisEpsilon && Mathf.Abs(normal[(i + 2) % 3]) < k_GridAxisEpsilon)
                    return i;
            }
            return -1;
        }

        // SceneViewGrid.GetPivot returns the grid position plus an offset that is in grid space. Rotate the offset
        // with the grid to get the world space point of the drawn grid plane.
        internal static Vector3 SceneGridPivotToWorld(Vector3 pivot)
        {
            if (!useGridSpace)
                return pivot;

            return GridToWorldPoint(pivot - gridOrigin);
        }

        public static bool snapAsGroup
        {
            get { return ProGridsInterface.IsActive() ? ProGridsInterface.GetSnapAsGroup() : s_SnapAsGroup.value; }
        }

        internal static SnapAxis snapMethod
        {
            get { return ProGridsInterface.IsActive() ? ProGridsInterface.GetSnapMethod() : s_SnapAxis.value; }
        }

        internal static Vector3 activeMoveSnapValue
        {
            get
            {
                switch (snapMode)
                {
                    case SnapMode.Relative:
                        return incrementalSnapMoveValue;
                    case SnapMode.World:
                        return worldSnapMoveValue;
                    default:
                        return Vector3.zero;
                }
            }
        }

        internal static Vector3 activeScaleSnapValue
        {
            get
            {
                switch (snapMode)
                {
                    case SnapMode.Relative:
                    case SnapMode.World:
                        return Vector3.one * incrementalSnapScaleValue;
                    default:
                        return Vector3.zero;
                }
            }
        }

        public static float MoveSnap(float value)
        {
            return ProBuilderSnapping.Snap(value, activeMoveSnapValue.x);
        }

        public static Vector3 MoveSnap(Vector3 value)
        {
            return ProBuilderSnapping.Snap(value, activeMoveSnapValue);
        }

        public static float RotateSnap(float value)
        {
            return ProBuilderSnapping.Snap(value, activeRotateSnapValue);
        }

        public static Vector3 ScaleSnap(Vector3 value)
        {
            return ProBuilderSnapping.Snap(value, Vector3.one * activeRotateSnapValue);
        }

        internal static float activeRotateSnapValue
        {
            get
            {
                switch (snapMode)
                {
                    case SnapMode.Relative:
                    case SnapMode.World:
                        return incrementalSnapRotateValue;
                    default:
                        return 0f;
                }
            }
        }

        public static Vector3 incrementalSnapMoveValue => EditorSnapSettings.move;

        public static Vector3 worldSnapMoveValue
            => ProGridsInterface.IsActive() ? ProGridsInterface.SnapValue() * Vector3.one : GridSettings.size;

        public static float incrementalSnapRotateValue => EditorSnapSettings.rotate;

        public static float incrementalSnapScaleValue => EditorSnapSettings.scale;
    }
}
