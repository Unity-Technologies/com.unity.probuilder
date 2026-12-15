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

            var normal = Quaternion.Inverse(gridRotation) * planeNormal.normalized;
            for (int i = 0; i < 3; i++)
                if (1f - Mathf.Abs(normal[i]) < k_GridAxisEpsilon)
                    return true;
            return false;
        }

        // Snapping mask for a grid aligned plane: 0 on the grid axis along the plane normal, 1 on the two other axes,
        // so that snapping keeps the point on the plane.
        internal static Vector3 GetGridSnapMask(Vector3 planeNormal)
        {
            if (!useGridSpace)
                return ProBuilderSnapping.GetSnappingMaskBasedOnNormalVector(planeNormal);

            var normal = Quaternion.Inverse(gridRotation) * planeNormal.normalized;
            var mask = Vector3.one;
            for (int i = 0; i < 3; i++)
                if (1f - Mathf.Abs(normal[i]) < k_GridAxisEpsilon)
                    mask[i] = 0f;
            return mask;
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
